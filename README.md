# SCM-4238 — Events Booking System

## Assignment Information

- **Assignment Number:** 4238
- **Project:** Events
- **Service A:** Booking
- **Service B:** Ticket Capacity
- **Namespace:** `scm-4238`

## Project Description

A distributed booking system consisting of two services:

- **Service A (Booking):** Manages booking transactions and provides REST, SOAP, and WebSocket endpoints.
- **Service B (Ticket Capacity):** Manages resource availability and provides a gRPC service.

Service A communicates with Service B through gRPC to reserve and release seats.

## Business Rules

- Each booking must reserve between 1 and 3 seats.
- A booking cannot exceed the available capacity.
- Failed operations must not modify the system state.
- Duplicate seat releases are rejected.

## Initial Resource Capacities

| Resource ID | Initial Capacity |
|---|---:|
| `4238-R1` | 4258 |
| `4238-R2` | 4263 |
| `4238-R3` | 4268 |

## Technologies

- .NET 10
- ASP.NET Core Web API
- gRPC and Protocol Buffers
- SOAP 1.1 / SoapCore
- WebSockets
- JWT Authentication and Authorization
- Docker and Docker Compose
- Kubernetes
- xUnit

## Project Structure

- `ServiceA/` — Booking REST API, SOAP endpoint, WebSocket endpoint, and JWT authentication.
- `ServiceB/` — Ticket capacity gRPC service.
- `WebSocketClient/` — WebSocket demonstration client.
- `SCM4238.Tests/` — Automated tests.
- `k8s/` — Kubernetes manifests.
- `docker-compose.yml` — Docker Compose configuration.
- `evidence/` — Test evidence and execution results.
- `deploy.sh` — Local CI/CD deployment pipeline.

## Configuration and Security

Set the `JWT_SECRET` environment variable before running the application.

For Docker Compose, configure it in the `.env` file in the project root.

**Important:** The secret must remain outside Git and must never be committed to the repository.

## Running the Project

### 1. Run with Docker Compose

Make sure Docker Desktop is running and `JWT_SECRET` is configured in the `.env` file.

```bash
docker compose up --build
```

Service endpoints:

- **Service A:** `http://localhost:5052`
- **Service B:** `http://localhost:5021`

To stop the services:

```bash
docker compose down
```

### 2. Build and Test

Restore dependencies:

```bash
dotnet restore
```

Build the solution:

```bash
dotnet build
```

Run automated tests:

```bash
dotnet test
```

### 3. Run with Kubernetes

Make sure Docker Desktop Kubernetes is enabled and the required Kubernetes Secret is configured.

Apply the Kubernetes manifests:

```bash
kubectl apply -f k8s/
```

Check the pods:

```bash
kubectl get pods -n scm-4238
```

Check the services:

```bash
kubectl get services -n scm-4238
```

Check deployment rollout status:

```bash
kubectl rollout status deployment/servicea -n scm-4238
kubectl rollout status deployment/serviceb -n scm-4238
```

### 4. Run the CI/CD Pipeline

Run the local deployment pipeline:

```bash
./deploy.sh
```

The pipeline performs the following steps:

1. Builds the solution.
2. Runs automated tests.
3. Builds Docker images.
4. Deploys the services to Kubernetes.
5. Checks deployment rollout status.

The pipeline stops if a required step fails.

## Testing and Evidence

The project includes automated tests and integration test evidence.

The following functionality was tested:

- REST API booking operations and validation.
- Booking seat limits and capacity handling.
- gRPC reservation and release operations.
- SOAP availability responses and invalid-resource faults.
- WebSocket subscription and create, update, and cancel notifications.
- JWT authentication and role-based authorization.
- Docker and Kubernetes deployment.
- CI/CD pipeline execution.

WebSocket integration test results are available in:

`evidence/websocket-tests.txt`

Automated tests are available in:

`SCM4238.Tests/`

## Repository

GitHub Repository: `https://github.com/shabdelwahab456/SCM-4238`
