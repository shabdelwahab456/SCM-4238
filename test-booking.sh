#!/bin/bash

TOKEN=$(curl -s -X POST http://localhost:5052/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"username":"user","password":"user123"}' \
  | python3 -c "import sys,json; print(json.load(sys.stdin)['token'])")

curl -i -X POST http://localhost:5052/api/Bookings \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "customerName": "WebSocket Test",
    "resourceId": "4238-R1",
    "seats": 1
  }'