
#!/bin/bash

TOKEN=$(curl -s -X POST http://localhost:5052/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"admin123"}' \
  | python3 -c "import sys,json; print(json.load(sys.stdin)['token'])")

curl -i -X PUT http://localhost:5052/api/Bookings/2 \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "customerName": "WebSocket Test Updated",
    "resourceId": "4238-R1",
