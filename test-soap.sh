#!/bin/bash
# SOAP 1.1: valid response that reflects a REST transaction + SOAP Fault for an invalid resource ID.
# Saves the raw XML responses into evidence/.  Usage: ./test-soap.sh | tee evidence/soap-tests.txt
source "$(dirname "$0")/lib.sh"
HERE="$(dirname "$0")"
EP="$BASE/AvailabilityService.asmx"
ACTION='SOAPAction: "http://tempuri.org/IAvailabilitySoapService/GetAvailability"'
mkdir -p "$HERE/evidence"
echo "== SOAP tests ($EP) =="
USER_T=$(get_token user user123)

soap() { curl -s -X POST "$EP" -H 'Content-Type: text/xml; charset=utf-8' -H "$ACTION" --data @"$1"; }
soap_seats() { python3 -c 'import sys,re; m=re.search(r"AvailableSeats>(\d+)<", sys.stdin.read()); print(m.group(1) if m else "none")'; }

soap "$HERE/soap-request-valid.xml" > "$HERE/evidence/soap-valid-response-before.xml"
BEFORE=$(soap_seats < "$HERE/evidence/soap-valid-response-before.xml")
echo "SOAP AvailableSeats before REST booking: $BEFORE"
check "REST booking of 2 seats on 4238-R1" 201 "$(post_booking "$USER_T" 4238-R1 2)"
soap "$HERE/soap-request-valid.xml" > "$HERE/evidence/soap-valid-response.xml"
AFTER=$(soap_seats < "$HERE/evidence/soap-valid-response.xml")
check_eq "SOAP reflects the REST transaction (seats reduced by 2)" $((BEFORE-2)) "$AFTER"
echo "--- valid SOAP response ---"; cat "$HERE/evidence/soap-valid-response.xml"; echo

soap "$HERE/soap-request.xml" > "$HERE/evidence/soap-fault-response.xml"
echo "--- SOAP response for invalid resource ID ---"; cat "$HERE/evidence/soap-fault-response.xml"; echo
if grep -q -i "Fault" "$HERE/evidence/soap-fault-response.xml"; then echo "PASS  SOAP Fault returned for invalid resource ID"; else echo "FAIL  no SOAP Fault"; FAILED=1; fi

[ $FAILED -eq 0 ] && echo "ALL SOAP TESTS PASSED" || { echo "SOME TESTS FAILED"; exit 1; }
