#!/bin/bash

set -e

echo "===== SCM-4238 CI/CD Pipeline ====="

echo "Step 1: Building solution..."
dotnet build SCM-4238.slnx

echo "Step 2: Running tests..."
dotnet test SCM-4238.slnx

echo "Step 3: Building Docker images..."
docker build -t scm-4238-servicea:4238 -f ServiceA/Dockerfile ServiceA
docker build -t scm-4238-serviceb:4238 -f ServiceB/Dockerfile ServiceB

echo "Step 4: Deploying to Kubernetes..."
kubectl apply -f k8s/

echo "Step 5: Checking deployments..."
kubectl rollout status deployment/servicea -n scm-4238
kubectl rollout status deployment/serviceb -n scm-4238

echo "===== Pipeline completed successfully! ====="