# Shared helpers for the test scripts (source this file).
BASE=${BASE:-http://localhost:5052}
FAILED=0

get_token() {  # username password
  curl -s -X POST "$BASE/api/auth/token" -H 'Content-Type: application/json' \
    -d "{\"username\":\"$1\",\"password\":\"$2\"}" \
    | python3 -c 'import sys,json; print(json.load(sys.stdin)["token"])'
}
code() { curl -s -o /dev/null -w "%{http_code}" "$@"; }
check() {  # name expected actual
  if [ "$2" = "$3" ]; then echo "PASS  $1 (HTTP $3)"; else echo "FAIL  $1 (expected $2, got $3)"; FAILED=1; fi
}
check_eq() {  # name expected actual   (non-HTTP values)
  if [ "$2" = "$3" ]; then echo "PASS  $1 ($3)"; else echo "FAIL  $1 (expected $2, got $3)"; FAILED=1; fi
}
post_booking() {  # token resource seats  -> prints HTTP code
  code -X POST "$BASE/api/Bookings" -H "Authorization: Bearer $1" -H 'Content-Type: application/json' \
    -d "{\"customerName\":\"Test\",\"resourceId\":\"$2\",\"seats\":$3}"
}
create_booking_id() {  # token resource seats -> prints new booking id
  curl -s -X POST "$BASE/api/Bookings" -H "Authorization: Bearer $1" -H 'Content-Type: application/json' \
    -d "{\"customerName\":\"Test\",\"resourceId\":\"$2\",\"seats\":$3}" \
    | python3 -c 'import sys,json; print(json.load(sys.stdin)["id"])'
}
avail() {  # token resource -> prints available seats
  curl -fsS "$BASE/api/Bookings/availability/$2" -H "Authorization: Bearer $1" \
    | python3 -c 'import sys,json; d=json.load(sys.stdin); print({k.lower():v for k,v in d.items()}["availableseats"])'
}
