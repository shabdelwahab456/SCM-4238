# SCM-4238 — Events Booking System

## Assignment Information

- **Assignment Number:** 4238
- **Project:** Events
- **Service A:** Booking
- **Service B:** Ticket Capacity
- **Namespace:** `scm-4238`

## Project Description

A distributed booking system consisting of two microservices:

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
- `ServiceA/openapi/` — REST API OpenAPI specification.
- `ServiceA/soap/` — SOAP service WSDL documentation.
- `ServiceB/` — Ticket capacity gRPC service.
- `WebSocketClient/` — WebSocket demonstration client.
- `SCM4238.Tests/` — Automated unit tests.
- `k8s/` — Kubernetes manifests.
- `docker-compose.yml` — Docker Compose configuration.
- `evidence/` — Test evidence and execution results.
- `deploy.sh` — Local CI/CD deployment pipeline.

## API Documentation

The project includes API documentation:

- **REST API:** OpenAPI 3.0.1 specification at `ServiceA/openapi/openapi.json`.
- **SOAP API:** WSDL documentation at `ServiceA/soap/AvailabilityService.wsdl`.

Swagger is configured for the Development environment.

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

The automated xUnit test suite currently contains **16 test cases** covering:

- Booking seat-count validation (1–3 seats).
- Required booking fields.
- Customer name length validation.
- Initial resource availability.
- Successful seat reservation and release.
- Insufficient capacity handling without changing availability.
- Duplicate release rejection.
- Unknown resource handling.
- Invalid reservation request handling.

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

### Automated Tests

Automated xUnit tests are available in `SCM4238.Tests/`.

The current automated test suite includes **16 test cases**, covering booking validation and gRPC availability, reservation, release, insufficient capacity, duplicate release, and invalid request handling.

The latest recorded test execution completed successfully:

- **Total:** 16
- **Passed:** 16
- **Failed:** 0
- **Skipped:** 0

### WebSocket Integration Evidence

WebSocket integration results are available in `evidence/websocket-tests.txt`.

The recorded tests confirm:

- JWT authentication successful.
- WebSocket connection successful.
- Subscription to resource `4238-R1` successful.
- Create notification received successfully.
- Update notification received successfully.
- Cancel notification received successfully.

**Note:** The Update notification appeared twice during the recorded test.

### CI/CD and Kubernetes Evidence

- `evidence/pipeline.log` contains CI/CD pipeline execution output.
- The deployment pipeline completed successfully.
- Both Service A and Service B Kubernetes deployments passed their rollout checks.

## Repository

GitHub Repository: https://github.com/shabdelwahab456/SCM-4238

GitHub Profile: https://github.com/shabdelwahab456