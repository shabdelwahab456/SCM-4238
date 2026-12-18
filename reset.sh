#!/bin/bash
# Resets the initial data. Both services keep their data in memory,
# so restarting both pods restores the original capacities and clears all bookings.
set -e

NAMESPACE="scm-4238"

echo "Resetting initial data (restarting Service A and Service B)..."

for d in servicea serviceb; do
  kubectl rollout restart deployment/"$d" -n "$NAMESPACE"
done
for d in servicea serviceb; do
  kubectl rollout status deployment/"$d" -n "$NAMESPACE"
done

echo "Reset completed. Initial capacities restored:"
echo "4238-R1: 4258"
echo "4238-R2: 4263"
echo "4238-R3: 4268"
