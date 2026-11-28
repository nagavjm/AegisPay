# Production Readiness, Disaster Recovery & .NET 10 Upgrade Guide

## 1. Production Readiness Checklist
- [x] **AKS Hosting Only:** All workloads (Angular, Ocelot Gateway, 4 Microservices, Workers) run inside AKS.
- [x] **Security:** Non-root containers, Kubernetes `NetworkPolicy` default-deny, JWT Bearer + RBAC, Azure Key Vault + AKS Workload Identity.
- [x] **Resilience:** `EnableRetryOnFailure` on SQL Server, `AddStandardResilienceHandler` (Retry + Circuit Breaker), Transactional Outbox + Inbox, Idempotent Payments, `RowVersion` Optimistic Concurrency.
- [x] **Availability:** `/health/live`, `/health/ready`, `PodDisruptionBudget`, HPA & KEDA `ScaledObject`.
- [x] **CI/CD:** SonarQube static analysis, Trivy container CVE scan (`CRITICAL,HIGH` gate), Helm atomic upgrades.

## 2. Disaster Recovery (DR) & Backup Strategy
- **Azure SQL Database:** Automated Point-in-Time Restore (PITR, 7–35 days) and Geo-Redundant Backups (RA-GRS); Target RPO < 5 minutes, RTO < 30 minutes.
- **Azure Service Bus:** Dead-Letter Queue (DLQ) monitoring and replay; Premium tier recommended for Geo-Disaster Recovery in strict enterprise production.
- **AKS Cluster:** Infrastructure-as-Code + Helm charts allow full cluster recreation in a secondary Azure region from Git + ACR.

## 3. Future Upgrade Path: .NET 9 -> .NET 10
When you are ready to practice upgrading this solution to **.NET 10**:
1. Update `Directory.Build.props`: change `<TargetFramework>net9.0</TargetFramework>` to `<TargetFramework>net10.0</TargetFramework>`.
2. Update `Directory.Packages.props`: bump `Microsoft.EntityFrameworkCore.*`, `Microsoft.AspNetCore.Authentication.JwtBearer`, and `Microsoft.Extensions.Http.Resilience` to `10.0.x`.
3. Update all 5 .NET `Dockerfile` base images from `9.0` to `10.0`.
4. Update `infrastructure/pipelines/azure-pipelines.yml`: `UseDotNet@2` `version: '10.0.x'`.
5. Run `dotnet build --no-incremental && dotnet test --no-build`.
