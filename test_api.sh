TOKEN=$(curl -s -X POST http://localhost:5050/api/auth/login \
-H 'Content-Type: application/json' \
-d '{"username":"CitrineTech","password":"123"}' | jq -r .token)

echo -e "\n--- /api/employee ---"
curl -s -w "\nHTTP %{http_code}" -H "Authorization: Bearer $TOKEN" http://localhost:5050/api/employee | head -c 200

echo -e "\n\n--- /api/attendance/today ---"
curl -s -w "\nHTTP %{http_code}" -H "Authorization: Bearer $TOKEN" http://localhost:5050/api/attendance/today | head -c 200

echo -e "\n\n--- /api/leave/pending ---"
curl -s -w "\nHTTP %{http_code}" -H "Authorization: Bearer $TOKEN" http://localhost:5050/api/leave/pending | head -c 200

