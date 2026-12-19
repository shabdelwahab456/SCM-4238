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

The automated xUnit test suite currently contains **17 test cases** covering:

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

The current automated test suite includes **17 test cases**, covering booking validation and gRPC availability, reservation, release, insufficient capacity, duplicate release, and invalid request handling.

The latest recorded test execution completed successfully:

- **Total:** 17
- **Passed:** 17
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

- Each Create, Update and Cancel notification was received exactly once.

### CI/CD and Kubernetes Evidence

- `evidence/pipeline.log` contains CI/CD pipeline execution output.
- `evidence/grpc-failure-tests.txt` contains gRPC failure test results.
- Service A correctly rejects bookings with HTTP 503 when Service B is unavailable.
- The deployment pipeline completed successfully.
- Both Service A and Service B Kubernetes deployments passed their rollout checks.

## Evidence Files

| File in `evidence/` | Proves |
|---|---|
| `unit-tests.txt` | 17 xUnit tests passed (validation, gRPC, duplicate release) |
| `rest-tests.txt` | REST CRUD, 1-3 seat boundaries, 400/404, 403 for non-admin, state unchanged |
| `capacity-tests.txt` | Insufficient capacity (409), availability unchanged |
| `grpc-failure-tests.txt` | HTTP 503 when Service B is down, capacity unchanged |
| `soap-tests.txt`, `soap-valid-response.xml`, `soap-fault-response.xml` | SOAP response reflecting a REST booking, SOAP Fault |
| `websocket-tests.txt` | WebSocket subscription and create/update/cancel events |
| `security-tests.txt` | JWT rejection cases, roles, WebSocket handshake |
| `docker-tests.txt` | Version-tagged images, both containers running, A to B communication |
| `k8s-rolling-update.txt` | Deployments, Secret, pod replacement, rolling update |
| `pipeline.log`, `pipeline-failure.log`, `reset.txt` | Pipeline success log, stop-on-failure, data reset |

## Dependency Versions

| Component | Version |
|---|---|
| .NET / ASP.NET Core | 10.0 (`net10.0`) |
| Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.0 |
| Grpc.AspNetCore (Service B) | 2.64.0 |
| Grpc.Net.ClientFactory, Grpc.Tools (Service A) | 2.64.0 |
| Google.Protobuf | 3.27.2 |
| SoapCore | 1.2.1.18 |
| Swashbuckle.AspNetCore | 6.6.2 |
| xUnit / Microsoft.NET.Test.Sdk | 2.9.3 / 17.14.1 |
| Docker images | `scm-4238-servicea:1.0.0`, `scm-4238-serviceb:1.0.0` |

## Dummy Accounts and Token Generation

Dummy accounts only (local development):

| Username | Password | Role |
|---|---|---|
| `admin` | `admin123` | Admin |
| `user` | `user123` | User |

Get a token from the running service (JWT, 1 hour lifetime):

```bash
curl -s -X POST http://localhost:5052/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"admin123"}'
```

Generate test tokens locally (valid, expired, wrong issuer/audience, bad signature) with the same secret the services use:

```bash
export JWT_SECRET='at-least-32-characters-long-dev-secret'
python3 make_token.py --role Admin
python3 make_token.py --role User --expired
python3 make_token.py --issuer WRONG
python3 make_token.py --audience WRONG
python3 make_token.py --bad-signature
```

## Kubernetes Secret and Reset

The JWT secret is never committed. `deploy.sh` creates the Secret `scm-4238-jwt` from the `JWT_SECRET` environment variable. To create it manually:

```bash
kubectl create secret generic scm-4238-jwt \
  --from-literal=JWT_SECRET="$JWT_SECRET" -n scm-4238
```

Reset the initial data (both services keep data in memory, so both pods are restarted):

```bash
./reset.sh                       # Kubernetes
docker compose restart           # Docker Compose
```

Initial capacities after a reset: `4238-R1` = 4258, `4238-R2` = 4263, `4238-R3` = 4268.

SOAP and gRPC are internal (`ClusterIP` services). For local testing use port-forwarding:

```bash
kubectl port-forward svc/servicea 5052:80 -n scm-4238      # REST, SOAP, WebSocket
kubectl port-forward svc/serviceb 8081:8081 -n scm-4238    # gRPC (h2c)
```

## API Test Scripts

Services must be running, `JWT_SECRET` exported, and (for Kubernetes) the port-forward above active.

```bash
./run-all-tests.sh                                   # REST rules, security, SOAP -> evidence/
./test-capacity.sh | tee evidence/capacity-tests.txt # insufficient capacity (slow); run ./reset.sh afterwards
./test-grpc-failure.sh | tee evidence/grpc-failure-tests.txt
dotnet run --project WebSocketClient                 # WebSocket subscription and notifications
```

| Script | Covers |
|---|---|
| `test-rules.sh` | REST CRUD, 1-3 seat rule boundaries, 400/404, 403 for non-admin, state unchanged after rejection |
| `test-capacity.sh` | Insufficient capacity (409) and unchanged availability |
| `test-security.sh` | Missing/invalid/expired/wrong-issuer/wrong-audience/bad-signature tokens, roles, WebSocket handshake |
| `test-grpc-failure.sh` | Booking rejection (HTTP 503) when Service B is unavailable; capacity remains unchanged |
| `test-soap.sh` | Valid SOAP response reflecting a REST booking, SOAP Fault for an invalid resource ID |
| `test-booking.sh`, `test-update.sh`, `test-delete.sh` | Single requests used for the WebSocket demonstration |

SOAP requests: `soap-request-valid.xml` (valid) and `soap-request.xml` (invalid resource ID), endpoint `/AvailabilityService.asmx`.

## Sources of External Code

- Project scaffolding from the Microsoft .NET project templates (ASP.NET Core Web API, gRPC service, xUnit).
- Libraries: SoapCore, Swashbuckle.AspNetCore, Grpc.AspNetCore, Google.Protobuf, Microsoft.AspNetCore.Authentication.JwtBearer (see versions above).
- All application code, tests and scripts were written for this assignment.

## Repository

GitHub Repository: https://github.com/shabdelwahab456/SCM-4238

GitHub Profile: https://github.com/shabdelwahab456
## Jenkins CI/CD Pipeline

The Jenkins pipeline is defined in `Jenkinsfile` and configured as
`SCM-4238-pipeline`.

Successful execution evidence for Build #2:

- Build result: SUCCESS
- Build: 2
- Solution build: 0 warnings, 0 errors
- Automated tests: 17 passed, 0 failed
- Docker images built for ServiceA and ServiceB
- Kubernetes deployments and rollout verification successful

Evidence:
- `evidence/jenkins-build-2.log`
- `evidence/jenkins-stage-view.png`

