(async () => {
    const authRes = await fetch('http://localhost:5050/api/auth/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email: 'Raj.k@citrine', password: '123' })
    });

    if (!authRes.ok) {
        console.error("Login failed:", await authRes.text());
        process.exit(1);
    }
    
    const token = (await authRes.json()).token;
    console.log("Got token.");
    
    const profileRes = await fetch('http://localhost:5050/api/employee/me', {
        headers: { 'Authorization': `Bearer ${token}` }
    });
    
    console.log("Profile Status:", profileRes.status);
    const text = await profileRes.text();
    console.log("Profile Response:", text);
})();
