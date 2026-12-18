#!/bin/bash
set -u
set -o pipefail
source "$(dirname "$0")/lib.sh"

NAMESPACE=scm-4238
mkdir -p evidence

echo "== gRPC failure test =="

USER_T=$(get_token user user123) || exit 1
BEFORE=$(avail "$USER_T" 4238-R1) || {
  echo "FAIL: Cannot read initial availability."
  exit 1
}

if ! [[ "$BEFORE" =~ ^[0-9]+$ ]]; then
  echo "FAIL: Invalid initial availability: $BEFORE"
  exit 1
fi

echo "Initial availability: $BEFORE"

restore_service_b() {
  echo "Restoring Service B..."
  kubectl scale deployment/serviceb -n "$NAMESPACE" --replicas=1
  kubectl rollout status deployment/serviceb -n "$NAMESPACE" --timeout=120s
}

trap restore_service_b EXIT

echo "Stopping Service B..."
kubectl scale deployment/serviceb -n "$NAMESPACE" --replicas=0
sleep 8

HTTP=$(curl --max-time 30 -s -o /tmp/grpc-failure-response.txt \
  -w "%{http_code}" -X POST "$BASE/api/Bookings" \
  -H "Authorization: Bearer $USER_T" \
  -H 'Content-Type: application/json' \
  -d '{"customerName":"gRPC Failure Test","resourceId":"4238-R1","seats":1}')

echo "Booking response: HTTP $HTTP"

if [ "$HTTP" != "503" ]; then
  echo "FAIL: Expected HTTP 503 while Service B is unavailable; got $HTTP."
  exit 1
fi

echo "PASS: Booking rejected with HTTP 503."

restore_service_b
trap - EXIT

echo "Waiting for Service A to reconnect to Service B..."
AFTER=""

for i in {1..20}; do
  if AFTER=$(avail "$USER_T" 4238-R1 2>/dev/null) && [[ "$AFTER" =~ ^[0-9]+$ ]]; then
    echo "Service connection recovered on attempt $i."
    break
  fi
  AFTER=""
  echo "Attempt $i: Service not ready yet."
  sleep 3
done

if [ -z "$AFTER" ]; then
  echo "FAIL: Service A could not read availability after Service B recovery."
  exit 1
fi

if [ "$BEFORE" != "$AFTER" ]; then
  echo "FAIL: Capacity changed from $BEFORE to $AFTER."
  exit 1
fi

echo "PASS: Capacity unchanged ($AFTER)."

{
  echo "gRPC failure test"
  echo "Booking response: HTTP $HTTP"
  echo "Capacity before: $BEFORE"
  echo "Capacity after: $AFTER"
  echo "Service B recovery: successful"
  echo "Result: PASSED"
} | tee evidence/grpc-failure-tests.txt

echo "ALL gRPC FAILURE TESTS PASSED"
