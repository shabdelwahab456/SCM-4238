#!/bin/bash
# Insufficient capacity: fills 4238-R3 (capacity 4268) with 3-seat bookings, leaving 2 seats,
# then checks that a 3-seat booking is rejected (409) and availability is unchanged.
# Takes ~1 minute. Run ./reset.sh afterwards (or restart the containers).
# Usage: ./test-capacity.sh | tee evidence/capacity-tests.txt
source "$(dirname "$0")/lib.sh"
echo "== Insufficient capacity test ($BASE) =="
USER_T=$(get_token user user123)

START=$(avail "$USER_T" 4238-R3)
check_eq "R3 starts at initial capacity (run ./reset.sh first if not)" 4268 "$START"

for i in $(seq 1 1422); do
  c=$(post_booking "$USER_T" 4238-R3 3)
  [ "$c" = "201" ] || { echo "FAIL  filling booking $i returned $c"; exit 1; }
done
check_eq "2 seats left after 1422 bookings of 3 seats" 2 "$(avail "$USER_T" 4238-R3)"

check "POST 3 seats with only 2 left -> insufficient capacity" 409 "$(post_booking "$USER_T" 4238-R3 3)"
check_eq "Availability unchanged after the rejected booking" 2 "$(avail "$USER_T" 4238-R3)"
check "POST 2 seats (exactly the remaining capacity)" 201 "$(post_booking "$USER_T" 4238-R3 2)"
check_eq "Availability is 0" 0 "$(avail "$USER_T" 4238-R3)"
check "POST 1 seat when sold out" 409 "$(post_booking "$USER_T" 4238-R3 1)"
check_eq "Availability still 0" 0 "$(avail "$USER_T" 4238-R3)"

[ $FAILED -eq 0 ] && echo "ALL CAPACITY TESTS PASSED" || { echo "SOME TESTS FAILED"; exit 1; }
