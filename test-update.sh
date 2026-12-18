#!/bin/bash
# Usage: ./test-update.sh [booking-id] [seats]   (admin only; defaults: id 1, 2 seats)
ID=${1:-1}
SEATS=${2:-2}
BASE=${BASE:-http://localhost:5052}

TOKEN=$(curl -s -X POST $BASE/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"admin123"}' \
  | python3 -c "import sys,json; print(json.load(sys.stdin)['token'])")

curl -i -X PUT $BASE/api/Bookings/$ID \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d "{
    \"customerName\": \"WebSocket Test Updated\",
    \"resourceId\": \"4238-R1\",
    \"seats\": $SEATS
  }"
