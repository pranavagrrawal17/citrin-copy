import os
import re

IGNORE_DIRS = {'.git', 'scratch_env', 'bin', 'obj', '.idea', 'node_modules'}
IGNORE_EXTS = {'.dll', '.exe', '.pdb', '.png', '.jpg', '.jpeg', '.gif', '.ico', '.apk', '.aab', '.keystore'}

def replace_text_in_file(filepath):
    try:
        with open(filepath, 'r', encoding='utf-8') as f:
            content = f.read()
            
        original_content = content
        
        # Replace Citrine -> Citrine
        content = content.replace('Citrine', 'Citrine')
        content = content.replace('citrine', 'citrine')
        
        # Replace Citrine(not e/E) -> Citrine
        content = re.sub(r'Citrine(?![eE])', 'Citrine', content)
        content = re.sub(r'citrine(?![eE])', 'citrine', content)
        
        if content != original_content:
            with open(filepath, 'w', encoding='utf-8') as f:
                f.write(content)
            print(f"Updated content in: {filepath}")
    except UnicodeDecodeError:
        pass # Skip binary files that slipped through
    except Exception as e:
        print(f"Error processing {filepath}: {e}")

def rename_path(path):
    dirname, basename = os.path.split(path)
    new_basename = basename
    
    new_basename = new_basename.replace('Citrine', 'Citrine')
    new_basename = new_basename.replace('citrine', 'citrine')
    new_basename = re.sub(r'Citrine(?![eE])', 'Citrine', new_basename)
    new_basename = re.sub(r'citrine(?![eE])', 'citrine', new_basename)
    
    if new_basename != basename:
        new_path = os.path.join(dirname, new_basename)
        os.rename(path, new_path)
        print(f"Renamed: {path} -> {new_path}")
        return new_path
    return path

# 1. Text Replacements
for root, dirs, files in os.walk('.'):
    # Skip ignored dirs
    dirs[:] = [d for d in dirs if d not in IGNORE_DIRS]
    
    for file in files:
        ext = os.path.splitext(file)[1].lower()
        if ext not in IGNORE_EXTS:
            filepath = os.path.join(root, file)
            replace_text_in_file(filepath)

# 2. Rename Files
for root, dirs, files in os.walk('.'):
    dirs[:] = [d for d in dirs if d not in IGNORE_DIRS]
    for file in files:
        filepath = os.path.join(root, file)
        rename_path(filepath)

# 3. Rename Directories (Bottom-Up to avoid path breaking)
for root, dirs, files in os.walk('.', topdown=False):
    # Only keep track of what's not ignored, though topdown=False makes modifying dirs[:] ineffective for traversal.
    # We'll just check if it's in the ignored list before renaming.
    for d in dirs:
        if d not in IGNORE_DIRS:
            dirpath = os.path.join(root, d)
            # Make sure we don't try to rename inside an ignored directory.
            # This is a bit tricky with topdown=False, but checking if any ignored dir is in the path helps.
            if not any(ignored in dirpath.split(os.sep) for ignored in IGNORE_DIRS):
                rename_path(dirpath)

print("Bulk rename and text replacement completed.")
