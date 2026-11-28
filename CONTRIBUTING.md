# Contributing to AegisPay

## Branching Strategy

- `main`: Production-ready releases only. Protected branch (require PR + CI pass + 1 approval).
- `develop`: Integration branch for completed features.
- `feature/<topic>`: Short-lived feature branches (e.g., `feature/dotnet-fundamentals`, `feature/order-service`).

## Conventional Commits

All commits must follow [Conventional Commits](https://www.conventionalcommits.org/):

- `feat: ...` — New feature
- `fix: ...` — Bug fix
- `chore: ...` — Build, infrastructure, tooling, dependencies
- `docs: ...` — Documentation updates
- `refactor: ...` — Code refactoring without behavior change
- `test: ...` — Adding or updating tests
- `ci: ...` — CI/CD pipeline changes

## Pull Request Checklist

- [ ] `dotnet build` and `dotnet test` pass with zero warnings/errors
- [ ] Angular production build and lint pass
- [ ] Helm charts pass `helm lint`
- [ ] No secrets, connection strings, or PATs committed
