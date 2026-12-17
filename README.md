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
| 4238-R1 | 4258 |
| 4238-R2 | 4263 |
| 4238-R3 | 4268 |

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

## Configuration and Security
Set the `JWT_SECRET` environment variable before running the application. The secret must remain outside Git.

The
