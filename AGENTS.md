# AGENTS.md

iCloud Organizer is a Windows desktop app that fixes the metadata of film scans before they are uploaded to iCloud Photos. It is a .NET 10 WPF app.

## Docs

Read these before you plan a change:

- [docs/product-spec.md](docs/product-spec.md): what the app does, and its scope
- [docs/architecture.md](docs/architecture.md): the components, the contracts between them, and the test levels
- [docs/testing.md](docs/testing.md): how to run and write tests
- [docs/icloud-sync-experiment.md](docs/icloud-sync-experiment.md): why the app never changes the iCloud Photos folder
- [docs/decisions/](docs/decisions/): the reasons for major choices, and the alternatives considered

Each project folder under `src/` and some under `tests/` have their own `AGENTS.md` with rules for that project.

## Commands

Run these from WSL, from anywhere in the checkout:

```bash
scripts/dev.sh build          # build everything with the Windows .NET SDK
scripts/dev.sh test           # unit, integration, and view model tests on Windows
scripts/dev.sh test-linux     # the same tests on Linux, in a Docker container
scripts/dev.sh uitest         # UI tests on Windows; needs an unlocked desktop
scripts/dev.sh run [args]     # build and start the app in the desktop session
scripts/dev.sh format         # check the code style
```

## Rules

- Docs and code comments describe the code as it is now. Each one must make sense to a reader who has never seen an earlier version. Never write comments like "this used to do X, but that failed, so now it does Y". Git history is the record of past versions.
- Never change, delete, or create files in the real iCloud Photos folder, and never use real photos in tests. Tests use the synthetic fixtures in `tests/fixtures/` only.
- Keep personal data out of the repo: no real photos, no real locations, no user paths, and no secrets.
- Keep Core and ViewModels free of WPF and other Windows-only APIs.
- Run `scripts/dev.sh test` before you report a change as done. Also run `scripts/dev.sh test-linux` for any change to Core or the ViewModels, and `scripts/dev.sh uitest` for any change to the App or the ViewModels.
- When a change affects a contract in `docs/architecture.md`, update that doc in the same change.
- Record a major choice in a new file under `docs/decisions/`, with the decision, its reasons, and the alternatives considered.
- NuGet versions live only in `Directory.Packages.props`. After you change one, commit the updated `packages.lock.json` files.
