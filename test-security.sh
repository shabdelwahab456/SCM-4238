#!/bin/bash
# JWT validation (missing / garbage / expired / wrong issuer / wrong audience / bad signature),
# role restrictions (403 for a valid non-admin token) and the WebSocket handshake.
# Requires the same JWT_SECRET that the services use:  export JWT_SECRET='...'
# Usage: ./test-security.sh | tee evidence/security-tests.txt
source "$(dirname "$0")/lib.sh"
: "${JWT_SECRET:?export JWT_SECRET first (same value as the services)}"
HERE="$(dirname "$0")"
echo "== JWT security tests ($BASE) =="

auth() { echo "Authorization: Bearer $1"; }
USER_T=$(python3 "$HERE/make_token.py" --role User)
ADMIN_T=$(python3 "$HERE/make_token.py" --role Admin)

check "REST: missing token"          401 "$(code $BASE/api/Bookings)"
check "REST: garbage token"          401 "$(code -H "$(auth abc.def.ghi)" $BASE/api/Bookings)"
check "REST: expired token"          401 "$(code -H "$(auth "$(python3 "$HERE/make_token.py" --expired)")" $BASE/api/Bookings)"
check "REST: wrong issuer"           401 "$(code -H "$(auth "$(python3 "$HERE/make_token.py" --issuer WRONG)")" $BASE/api/Bookings)"
check "REST: wrong audience"         401 "$(code -H "$(auth "$(python3 "$HERE/make_token.py" --audience WRONG)")" $BASE/api/Bookings)"
check "REST: invalid signature"      401 "$(code -H "$(auth "$(python3 "$HERE/make_token.py" --bad-signature)")" $BASE/api/Bookings)"
check "REST: valid user token (GET)" 200 "$(code -H "$(auth "$USER_T")" $BASE/api/Bookings)"
check "REST: token from /api/auth/token works" 200 "$(code -H "$(auth "$(get_token user user123)")" $BASE/api/Bookings)"
check "REST: wrong password rejected" 401 "$(code -X POST $BASE/api/auth/token -H 'Content-Type: application/json' -d '{"username":"user","password":"nope"}')"

check "Roles: valid non-admin token, PUT"    403 "$(code -X PUT -H "$(auth "$USER_T")" -H 'Content-Type: application/json' -d '{"customerName":"x","resourceId":"4238-R1","seats":1}' $BASE/api/Bookings/1)"
check "Roles: valid non-admin token, DELETE" 403 "$(code -X DELETE -H "$(auth "$USER_T")" $BASE/api/Bookings/1)"
check "Roles: admin token, DELETE unknown id (passes auth)" 404 "$(code -X DELETE -H "$(auth "$ADMIN_T")" $BASE/api/Bookings/999999)"

WS="-H Connection:Upgrade -H Upgrade:websocket -H Sec-WebSocket-Version:13 -H Sec-WebSocket-Key:x3JJHMbDL1EzLkh9GBhXDw== --max-time 3"
check "WebSocket handshake: missing token"  401 "$(code $WS $BASE/ws)"
check "WebSocket handshake: invalid token"  401 "$(code $WS "$BASE/ws?access_token=abc.def.ghi")"
check "WebSocket handshake: expired token"  401 "$(code $WS "$BASE/ws?access_token=$(python3 "$HERE/make_token.py" --expired)")"
check "WebSocket handshake: valid token"    101 "$(code $WS "$BASE/ws?access_token=$USER_T")"

[ $FAILED -eq 0 ] && echo "ALL SECURITY TESTS PASSED" || { echo "SOME TESTS FAILED"; exit 1; }
