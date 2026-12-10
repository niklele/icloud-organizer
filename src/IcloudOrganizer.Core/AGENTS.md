# Core

The domain logic: metadata, the photo library, editing, safety, place search, and settings. [docs/architecture.md](../../docs/architecture.md#core) describes each area.

- Target plain `net10.0`. Use no WPF, WinForms, or other Windows-only APIs, because `scripts/dev.sh test-linux` runs these tests on Linux.
- Only the `Metadata` namespace runs ExifTool or names ExifTool tags.
- Every async API takes a `CancellationToken`.
- Unit tests go in `tests/IcloudOrganizer.Core.Tests`. Tests that run the real ExifTool go in `tests/IcloudOrganizer.Core.IntegrationTests`.
