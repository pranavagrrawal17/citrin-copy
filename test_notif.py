import requests
import time

# Give API time to start
time.sleep(10)

login_data = {
    "email": "admin@citrin.com",
    "password": "Password123!"  # Wait, what's the admin password? Let me try 'Password123!' or 'admin123'
}

# Wait, in the user's DB the passwords are hashed. I don't know the admin password!
