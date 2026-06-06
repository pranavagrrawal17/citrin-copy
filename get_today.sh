TOKEN=$(curl -s -X POST http://localhost:5050/api/auth/login \
-H 'Content-Type: application/json' \
-d '{"username":"CitrineTech","password":"123"}' | jq -r .token)

curl -s -H "Authorization: Bearer $TOKEN" http://localhost:5050/api/attendance/today | jq '.[0] | {checkInSelfieUrl}'
