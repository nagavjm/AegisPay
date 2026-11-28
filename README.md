# AegisPay – Enterprise Payment & Order Management Platform

AegisPay is a production-oriented, enterprise-grade microservices platform built with **.NET 9**, **Angular 18**, **Ocelot API Gateway**, **Azure Service Bus**, **Azure SQL Database**, and **Azure Kubernetes Service (AKS)**.

## Architecture Highlights

- **100% AKS Hosted:** Angular frontend, Ocelot API Gateway, and all microservices (`Order`, `Payment`, `Inventory`, `Notification`) run inside AKS.
- **Clean Architecture + CQRS:** Each microservice owns its Domain, Application, Infrastructure, API, and independent database.
- **Event-Driven & Resilient:** Azure Service Bus (Topics/Subscriptions/DLQ), Transactional Outbox & Inbox patterns, Saga orchestration/choreography, and Idempotent payments.
- **Security:** Microsoft Entra ID (OIDC/OAuth 2.0), JWT Bearer validation, AKS Workload Identity + Azure Key Vault, Kubernetes Network Policies, non-root containers.
- **Observability:** OpenTelemetry, structured logging, Correlation IDs, and `/health/live` & `/health/ready` probes.

## Repository Structure

```text
AegisPay/
├── src/
│   ├── ApiGateway/AegisPay.API.Gateway/
│   ├── Services/
│   │   ├── Order/
│   │   ├── Payment/
│   │   ├── Inventory/
│   │   └── Notification/
│   ├── BuildingBlocks/
│   └── Frontend/aegispay-web/
├── tests/
├── infrastructure/
│   ├── docker/
│   ├── kubernetes/
│   ├── helm/
│   ├── azure/
│   └── pipelines/
├── docs/
└── scripts/
```

## Quick Start (Local Build & Verification)

### Prerequisites
- .NET 9 SDK (`9.0.x`)
- Node.js 20+ & Angular CLI 18
- Docker Desktop
- `kubectl` & `helm`

### Build .NET Solution
```bash
dotnet restore
dotnet build
dotnet test
```

### Build Angular Frontend
```bash
cd src/Frontend/aegispay-web
npm ci
npm run build
```

### Run Local Infrastructure (Docker Compose)
```bash
docker compose -f infrastructure/docker/docker-compose.yml up --build
```

## Documentation
- [Architecture Overview](docs/architecture/overview.md)
- [Architecture Decision Records](docs/adr/README.md)
- [AKS Deployment Guide](docs/deployment/aks-deployment.md)
- [Contributing Guidelines](CONTRIBUTING.md)
