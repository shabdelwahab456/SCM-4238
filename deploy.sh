#!/bin/bash
# Local CI/CD pipeline: build -> test -> docker images -> deploy -> verify.
# Stops at the first failing step (set -e).
# Usage:  export JWT_SECRET='<at least 32 characters, dev only>'  &&  ./deploy.sh | tee evidence/pipeline.log
set -euo pipefail

NAMESPACE="scm-4238"
VERSION="1.0.0"
: "${JWT_SECRET:?Set JWT_SECRET first, e.g. export JWT_SECRET='at-least-32-characters-long-dev-secret'}"

echo "===== SCM-4238 CI/CD Pipeline ====="
echo "Commit: $(git rev-parse --short HEAD)"
echo "Image version: $VERSION"

echo "Step 1: Building solution..."
dotnet build SCM-4238.slnx

echo "Step 2: Running tests..."
dotnet test SCM-4238.slnx

echo "Step 3: Building Docker images..."
docker build -t scm-4238-servicea:$VERSION -f ServiceA/Dockerfile ServiceA
docker build -t scm-4238-serviceb:$VERSION -f ServiceB/Dockerfile ServiceB
# Docker Desktop Kubernetes uses the local image store directly, so no separate load step is needed.
# With kind, load the images instead:
#   kind load docker-image scm-4238-servicea:$VERSION scm-4238-serviceb:$VERSION

echo "Step 4: Deploying to Kubernetes..."
kubectl apply -f k8s/namespace.yaml
kubectl create secret generic scm-4238-jwt \
  --from-literal=JWT_SECRET="$JWT_SECRET" \
  -n "$NAMESPACE" --dry-run=client -o yaml | kubectl apply -f -
kubectl apply -f k8s/
kubectl rollout restart deployment/servicea deployment/serviceb -n "$NAMESPACE"

echo "Step 5: Checking deployments..."
kubectl rollout status deployment/servicea -n "$NAMESPACE"
kubectl rollout status deployment/serviceb -n "$NAMESPACE"
kubectl get pods -n "$NAMESPACE"

echo "===== Pipeline completed successfully! ====="
