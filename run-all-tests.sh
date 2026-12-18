#!/bin/bash
# Runs the API test scripts and stores labelled results in evidence/.
# Prerequisites: services running, JWT_SECRET exported, port-forward active for Kubernetes
#   kubectl port-forward svc/servicea 5052:80 -n scm-4238
cd "$(dirname "$0")"
mkdir -p evidence
./test-rules.sh    | tee evidence/rest-tests.txt
./test-security.sh | tee evidence/security-tests.txt
./test-soap.sh     | tee evidence/soap-tests.txt
echo "Optional (slow, ~1 minute): ./test-capacity.sh | tee evidence/capacity-tests.txt   (then ./reset.sh)"
