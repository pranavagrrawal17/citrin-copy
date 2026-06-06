import os
import glob

def replace_in_file(filepath):
    try:
        with open(filepath, 'r', encoding='utf-8') as f:
            content = f.read()
    except Exception as e:
        print(f"Error reading {filepath}: {e}")
        return

    if 'Citrine' in content:
        new_content = content.replace('Citrine', 'Citrine')
        with open(filepath, 'w', encoding='utf-8') as f:
            f.write(new_content)
        print(f"Updated {filepath}")

# Process slnx
replace_in_file('Citrine.slnx')

# Process files in src
for root, dirs, files in os.walk('src'):
    for file in files:
        if file.endswith(('.cs', '.csproj', '.json', '.xaml', '.html', '.css', '.js')):
            filepath = os.path.join(root, file)
            replace_in_file(filepath)

print("Bulk rename completed.")
