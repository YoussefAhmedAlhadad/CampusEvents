# Contributing to CampusEvents

Thank you for contributing to the **Campus Events & Activities Platform**! Please follow the branching, commit, and review guidelines below to keep collaboration clean and reliable across the team.

---

## 1. Branching Strategy

| Branch | Purpose |
| :--- | :--- |
| `main` | Production-ready, stable release branch. Direct pushes are prohibited; updates arrive via reviewed merges from `develop`. |
| `develop` | Integration branch for the next release. All completed work is merged here first and verified before promoting to `main`. |
| `feature/*` | Short-lived branches for new features or enhancements (e.g., `feature/registration-deadline`, `feature/admin-reset`). |
| `fix/*` | Short-lived branches for bug fixes (e.g., `fix/egypt-timezone`). |
| `docs/*` | Short-lived branches for documentation and diagrams (e.g., `docs/readme-update`, `docs/system-diagrams`). |
| `test/*` | Short-lived branches dedicated to unit or regression tests (e.g., `test/registration-edge-cases`). |

Always branch off the latest `develop` and delete short-lived branches after they are merged.

---

## 2. Conventional Commits

Write clear, concise commit messages using the **Conventional Commits** prefix format:

- `feat:` — A new feature or functional enhancement (e.g., `feat: add registration deadline validation`)
- `fix:` — A bug fix (e.g., `fix: use Egypt Standard Time via AppClock`)
- `docs:` — Documentation, README, diagrams, or templates (e.g., `docs: add Mermaid system diagrams`)
- `test:` — Adding or updating unit tests (e.g., `test: add RegistrationsController unit tests`)

Keep commits focused on a single logical change whenever possible.

---

## 3. Pull Request & Peer Review Policy

1. **Open PR into `develop`:** Target `develop` (never push directly to `main` or `develop`).
2. **Complete the PR Template:** Fill in the summary, select the type of change, and verify every checklist item in [`.github/pull_request_template.md`](.github/pull_request_template.md).
3. **Verify Locally Before Requesting Review:**
   ```powershell
   dotnet build
   dotnet test
   ```
4. **No Secrets:** Never commit real passwords, API keys, or production `appsettings.json` connection strings. Use `appsettings.Example.json` and `dotnet user-secrets` locally.
5. **Peer Review Required:** At least **one peer review approval** (from another team member or the Team Leader) is required before merging any PR into `develop`.
