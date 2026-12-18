#!/bin/bash
# REST CRUD, business-rule boundaries (1-3 seats), 404/400 handling, role restrictions,
# and "failed operations leave state unchanged".
# Usage: ./test-rules.sh | tee evidence/rest-tests.txt     (needs a running Service A; BASE overrides the URL)
source "$(dirname "$0")/lib.sh"
echo "== REST / business rule tests ($BASE) =="
USER_T=$(get_token user user123); ADMIN_T=$(get_token admin admin123)

BEFORE=$(avail "$USER_T" 4238-R2)
check "POST 3 seats (upper boundary)"    201 "$(post_booking "$USER_T" 4238-R2 3)"
check "POST 1 seat (lower boundary)"     201 "$(post_booking "$USER_T" 4238-R2 1)"
check "POST 4 seats (over the limit)"    400 "$(post_booking "$USER_T" 4238-R2 4)"
check "POST 0 seats"                     400 "$(post_booking "$USER_T" 4238-R2 0)"
check "POST unknown resource"            404 "$(post_booking "$USER_T" 9999-R1 1)"
check "POST missing customerName"        400 "$(code -X POST $BASE/api/Bookings -H "Authorization: Bearer $USER_T" -H 'Content-Type: application/json' -d '{"resourceId":"4238-R2","seats":1}')"
check_eq "Availability dropped only by accepted bookings (4 seats)" $((BEFORE-4)) "$(avail "$USER_T" 4238-R2)"

ID=$(create_booking_id "$USER_T" 4238-R2 2)
check "GET by id"                        200 "$(code $BASE/api/Bookings/$ID -H "Authorization: Bearer $USER_T")"
check "GET unknown id"                   404 "$(code $BASE/api/Bookings/999999 -H "Authorization: Bearer $USER_T")"

MID=$(avail "$USER_T" 4238-R2)
check "PUT 2 seats -> 3 seats (admin)"   200 "$(code -X PUT $BASE/api/Bookings/$ID -H "Authorization: Bearer $ADMIN_T" -H 'Content-Type: application/json' -d '{"customerName":"Test","resourceId":"4238-R2","seats":3}')"
check_eq "Availability after PUT"        $((MID-1)) "$(avail "$USER_T" 4238-R2)"
check "PUT 4 seats rejected (admin)"     400 "$(code -X PUT $BASE/api/Bookings/$ID -H "Authorization: Bearer $ADMIN_T" -H 'Content-Type: application/json' -d '{"customerName":"Test","resourceId":"4238-R2","seats":4}')"
check_eq "Availability unchanged after rejected PUT" $((MID-1)) "$(avail "$USER_T" 4238-R2)"
check "PUT as non-admin"                 403 "$(code -X PUT $BASE/api/Bookings/$ID -H "Authorization: Bearer $USER_T" -H 'Content-Type: application/json' -d '{"customerName":"Test","resourceId":"4238-R2","seats":1}')"
check "DELETE as non-admin"              403 "$(code -X DELETE $BASE/api/Bookings/$ID -H "Authorization: Bearer $USER_T")"
check "DELETE as admin"                  204 "$(code -X DELETE $BASE/api/Bookings/$ID -H "Authorization: Bearer $ADMIN_T")"
check "DELETE again (already cancelled)" 404 "$(code -X DELETE $BASE/api/Bookings/$ID -H "Authorization: Bearer $ADMIN_T")"
check_eq "Availability restored after DELETE" $((MID-1+3)) "$(avail "$USER_T" 4238-R2)"

[ $FAILED -eq 0 ] && echo "ALL REST TESTS PASSED" || { echo "SOME TESTS FAILED"; exit 1; }
