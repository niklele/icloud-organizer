# Architecture

This document describes how the app is built: its frameworks, its components and the contracts between them, how it is tested, and how agents work in the repo. [product-spec.md](product-spec.md) describes what the app does. [icloud-sync-experiment.md](icloud-sync-experiment.md) explains why the app edits files before upload and never changes the iCloud Photos folder.

This document describes the design for the MVP. The code implements only part of it so far, and [Implementation Status](#implementation-status) lists that part.

## Implementation Status

The repo has the project structure, the build and test tooling, and CI. The editing features are not built yet. Today the code does the following:

- Core resolves the data folder, parses the command line, and runs ExifTool once to read its version. The long-lived ExifTool process, the metadata model, the library, edits, backups, undo, and place search are not built yet.
- ViewModels has a main view model with the open folder and the status line.
- App starts with the Fluent theme, builds the dependency injection container, writes a log file into the data folder, and shows the main window with a status bar.
- The tests cover those parts: the data folder, the command line, the ExifTool version and cancellation, the main view model, and the app's startup.

The rest of this document describes the full design. Each part becomes true when the feature that it describes is built.

## Overview

The app is a .NET 10 WPF desktop app. It has three layers:

- **Core** holds the domain logic: reading and writing metadata, finding photos, planning and applying batches, backups, undo, and place search. It has no GUI and no Windows-only APIs.
- **ViewModels** holds the presentation logic: what each screen shows and what each command does. It has no GUI either, so its tests need no window.
- **App** holds the WPF windows, image display, and the Windows services, such as the folder picker. It is a thin layer, because the other two layers hold the logic.

ExifTool reads and writes all metadata. Core runs one long-lived ExifTool process and talks to it over standard input and output.

```mermaid
flowchart TB
    App["App (net10.0-windows, WPF)<br/>views, image display, Windows services, startup"]
    VM["ViewModels (net10.0)<br/>screens, editing state for several photos, review, history"]
    subgraph Core["Core (net10.0)"]
        Library
        Metadata
        Editing
        Safety
        Places
        Settings
    end
    ExifTool[["ExifTool process"]]
    Files[("photo folder and data folder")]
    Geo(["place search service"])

    App -- "data binding, commands" --> VM
    VM -- "Core interfaces" --> Core
    Metadata -- "stdin and stdout" --> ExifTool
    Library --> Files
    Safety --> Files
    Settings --> Files
    Places -- "HTTPS" --> Geo
```

## Frameworks and Dependencies

### Runtime

| Dependency | Used for | Reason |
|---|---|---|
| .NET 10 | everything | Decided in the product spec. .NET 10 is a long-term support release. |
| WPF | the GUI | It supports UI Automation well, its Fluent theme follows the Windows light or dark setting, and it decodes JPEG and TIFF without extra libraries. [decisions/gui-framework.md](decisions/gui-framework.md) has the details. |
| CommunityToolkit.Mvvm | view models | Source-generated observable properties and commands. It targets plain .NET, so the ViewModels project stays free of WPF. |
| Microsoft.Extensions.DependencyInjection | wiring | The App project builds the object graph at startup. Tests build their own graph with fakes. |
| Microsoft.Extensions.Logging, with Serilog for the file sink | logs | Each component logs through `ILogger<T>`. The App writes a rolling log file in the data folder. |
| ExifTool | metadata | It is the standard tool for photo metadata. It writes metadata without re-encoding the image, it supports every tag that the spec lists, and it handles HEIC for later. |
| Photon | place search | It searches as the user types, it is free with no account, and its OpenStreetMap data may be stored in files with attribution. [decisions/place-search.md](decisions/place-search.md) has the details. |

WPF's Fluent theme is marked as experimental in .NET 10. The app turns it on in `App.xaml` with `ThemeMode="System"` and does not set the theme from code, so a change to that API can only affect one line.

### Development and Test

| Dependency | Used for |
|---|---|
| xUnit v3 | all test projects |
| FlaUI (UIA3) | UI tests that drive the real app through UI Automation |
| Microsoft.Testing.Platform | the test runner, which `global.json` selects for `dotnet test` |
| Pillow, run through `uv run --with pillow` | the script that generates the synthetic test images |
| Docker, with the official .NET 10 SDK image | the Linux test container |

## Dependency Management

### Pinning

- `global.json` pins the .NET SDK version, with `rollForward` set to `latestPatch`.
- `Directory.Packages.props` holds every NuGet version in one place, through central package management. No project file names a version.
- Each project commits a `packages.lock.json`. CI restores with `--locked-mode`, so a build fails when a package changes without a lock file update.
- `tools/exiftool.json` pins one ExifTool version and the SHA-256 hashes of two downloads of it: the Windows zip file, and the Perl distribution for Linux. `tools/fetch-exiftool.ps1` and `tools/fetch-exiftool.sh` download the right one from SourceForge, which keeps every ExifTool release, into `.tools/exiftool/`. They check the hash and extract it. The `.tools/` folder is not committed. The App build copies the Windows ExifTool next to the app.

### Updates

Dependabot opens pull requests for three ecosystems, each once a week:

- `nuget`, with minor and patch updates grouped into one pull request
- `dotnet-sdk`, for `global.json`
- `github-actions`, for the workflow actions

Dependabot skips major updates of the `Microsoft.Extensions.*` packages, because their major version follows the .NET release and the app stays on .NET 10, which is a long-term support release.

A `dotnet-sdk` update raises the version in `global.json`, so the development PC needs that SDK version too. Update it with `winget upgrade Microsoft.DotNet.SDK.10`.

A Dependabot pull request merges when CI passes, because CI runs every test level, the UI tests included.

Dependabot cannot track ExifTool. A weekly GitHub Actions workflow reads `https://exiftool.org/ver.txt` and opens an issue when a newer version exists. To update, run `tools/fetch-exiftool.ps1 -Update`, which rewrites `tools/exiftool.json`, and then run the integration tests.

## Repository Layout

```
AGENTS.md                         rules for agents, always loaded
Directory.Build.props             shared build settings
Directory.Packages.props          NuGet versions
global.json                       SDK version
IcloudOrganizer.slnx
docs/                             spec, architecture, and detail docs
scripts/dev.sh                    build, test, and run from WSL
IcloudOrganizer.Tests.slnf        the test projects that run on both Windows and Linux
tools/                            ExifTool pin and fetch script, fixture generator
src/
  IcloudOrganizer.Core/           AGENTS.md inside
  IcloudOrganizer.ViewModels/     AGENTS.md inside
  IcloudOrganizer.App/            AGENTS.md inside
tests/
  IcloudOrganizer.Core.Tests/
  IcloudOrganizer.Core.IntegrationTests/
  IcloudOrganizer.ViewModels.Tests/
  IcloudOrganizer.App.UiTests/    AGENTS.md inside
  fixtures/                       synthetic images, committed
```

## Components

### Core

Core targets plain `net10.0`. It has six areas, each in its own namespace.

| Area | Responsibility |
|---|---|
| `Library` | Lists the photos in the folder that the user opens, reads their metadata in bulk, and runs the filters from the spec, such as "no date taken". |
| `Metadata` | Owns the ExifTool process and maps between ExifTool tags and the app's metadata model. It is the only area that knows tag names. |
| `Editing` | Turns the user's edits into a batch plan, which lists each file with its old and new values. It also computes local times and UTC offsets from a time zone. |
| `Safety` | Applies a batch plan with backups and verification, keeps the change log, undoes batches, clears backups, and refuses to write to protected paths. |
| `Places` | Searches for places, caches the results, and limits how often it calls the service. |
| `Settings` | Loads and saves the settings file, and resolves the data folder. |

### ViewModels

ViewModels targets plain `net10.0` and depends on Core and CommunityToolkit.Mvvm.

| View model | Responsibility |
|---|---|
| `MainViewModel` | Opens a folder, holds the current selection, and switches between screens. |
| `PhotoListViewModel` | The photo grid, sorting, and the filters. |
| `MetadataPanelViewModel` | The side panel. For several selected photos, each field shows the shared value or "mixed". Editing a field stages a change for every selected photo. |
| `ReviewViewModel` | Shows the batch plan as a table of old and new values, and applies it. |
| `HistoryViewModel` | Lists past batches, undoes a batch, and clears backups. |

ViewModels never touches files or WPF types. It reaches Windows features, such as the folder picker and confirmation dialogs, through interfaces like `IFolderPicker` and `IDialogService`, which the App implements.

### App

The App targets `net10.0-windows` and is the composition root. It:

- parses the command line and builds the dependency injection container
- defines the XAML views and binds them to the view models
- decodes images and thumbnails with WPF's `BitmapImage` and `DecodePixelWidth`, on a background thread, with a cache of thumbnails in memory
- implements `IFolderPicker`, `IDialogService`, and the other UI services
- writes the log file

The App gives every control that a test uses an `AutomationProperties.AutomationId`. UI tests find controls by that ID only.

#### Command Line

| Option | Effect |
|---|---|
| `--folder <path>` | Opens the folder at startup. |
| `--data-dir <path>` | Uses another data folder for settings, backups, the change log, and logs. UI tests point it at a temporary folder, so they never touch the real data. |
| `--place-search fake` | Uses a fake place search that returns fixed results with no network access. Core accepts the option, but no place search exists yet, so it has no effect. |

Core's `CommandLineOptions` parses the options. An unknown option, a repeated option, or a missing value stops the app before it creates any folder. The app shows the error and the usage in a dialog, because a WPF app has no console, and it exits with code 2.

## Contracts

### Metadata Model

The model is a set of immutable records in `Core.Metadata`. Every field is nullable, because any field can be missing from a file.

```csharp
public sealed record PhotoMetadata(
    CaptureTime? Taken,          // local date and time, plus a UTC offset
    string? CameraMake, string? CameraModel,
    string? LensMake, string? LensModel,
    decimal? FocalLengthMm,
    ExposureTime? Shutter,       // a fraction, such as 1/500
    decimal? FNumber,
    int? Iso,
    GeoPoint? Location,
    FilmDetails? Film,           // stock, roll, frame, lab
    string? Caption,
    IReadOnlyList<string> Keywords);

public sealed record PhotoFile(string Path, long Length, string Sha256, string ImageDataHash, PhotoMetadata Metadata);
```

`ImageDataHash` is ExifTool's hash of the image data alone. It does not change when metadata changes, so Core uses it to prove that a write left the image untouched.

### Film Details

`FilmDetails` holds the film stock, the roll number, the frame number, and the lab. Core writes them to the AnalogExif XMP properties `Film`, `RollId`, `ExposureNumber`, and `Lab`. [decisions/film-details.md](decisions/film-details.md) explains the choice.

Core also adds two keywords that it builds from the film details: the film stock, such as `Kodak Portra 400`, and the roll, such as `Roll 12`. Photos can search by them, and they stay in the file after an edit in Photos, which drops the AnalogExif properties. `PhotoMetadata.Keywords` holds only the user's own keywords, so a read leaves out the keywords that match the film details. When the film stock or the roll changes, Core removes the keyword that it built from the old value and adds the new one, so the user's keywords stay unchanged.

When a file has no `ExposureNumber`, Core reads the frame number from `aura:FrameNumber`, which the lab's Aura scanner software writes. Core never changes the scanner's `aura` tags.

### Edits

An edit says what to do with each field, so one edit can apply to many photos with different values.

```csharp
public abstract record FieldEdit<T>
{
    public sealed record Keep : FieldEdit<T>;
    public sealed record Set(T Value) : FieldEdit<T>;
    public sealed record Clear : FieldEdit<T>;
}

public sealed record MetadataEdit(FieldEdit<CaptureTime> Taken, FieldEdit<string> CameraModel, ...);

public sealed record BatchPlan(Guid BatchId, IReadOnlyList<PlannedChange> Changes);
public sealed record PlannedChange(PhotoFile Before, PhotoMetadata After);
```

The date and time field takes a local time and a time zone ID, such as `Asia/Tokyo`. `Editing` computes the UTC offset for that date, so daylight saving time is handled. The file stores the offset, which is what the `OffsetTime*` tags hold.

### Core Interfaces

ViewModels uses Core only through these interfaces, so its tests replace each one with a fake.

```csharp
public interface IPhotoLibrary
{
    IAsyncEnumerable<PhotoFile> ScanAsync(string folder, CancellationToken ct);
}

public interface IBatchPlanner
{
    BatchPlan Plan(IReadOnlyList<PhotoFile> photos, MetadataEdit edit);
}

public interface IBatchRunner
{
    Task<BatchResult> ApplyAsync(BatchPlan plan, IProgress<BatchProgress> progress, CancellationToken ct);
    Task<BatchResult> UndoAsync(Guid batchId, CancellationToken ct);
}

public interface IChangeLog
{
    IReadOnlyList<BatchRecord> List();
    Task ClearBackupsAsync(Guid batchId, CancellationToken ct);
}

public interface IPlaceSearch
{
    Task<IReadOnlyList<Place>> SearchAsync(string query, CancellationToken ct);
}
```

`BatchResult` lists each file with its outcome: changed, skipped, or failed with a reason. A batch never stops halfway without a record of what it did.

### ExifTool Protocol

Core starts ExifTool once, with `-stay_open True -@ -`, and sends one command at a time over standard input. Each command ends with `-execute<N>`, and Core reads standard output until it sees `{ready<N>}`. Commands always include `-charset filename=utf8` and use argument files, so paths with spaces or non-ASCII characters work.

- Reads use `-json -n -G1 -struct`. They produce machine-readable values, such as `0.002` for a shutter speed of 1/500, with each tag in its group, such as `ExifIFD:DateTimeOriginal`.
- Writes pass only the tags that change. They also pass `-overwrite_original`, because ExifTool writes to a temporary file and replaces the original only when the write succeeds. Backups come from Core, not from ExifTool's `_original` files.
- ExifTool can write the AnalogExif properties only with a config file that defines the namespace. The file ships with Core, and Core passes it with `-config` when it starts ExifTool, because ExifTool reads `-config` only as the first argument.
- Core writes the caption and the keywords to both XMP (`dc:description`, `dc:subject`) and IPTC (`Caption-Abstract`, `Keywords`). Photos reads either one, and other photo tools differ in which one they read.
- `docs/metadata-tags.md` lists each model field and the EXIF and XMP tags that it maps to. The tags follow the format of the Lightme - Logbook iPhone app, as the spec requires. The mapping code and that doc change together.

A test fake for the ExifTool process does not exist. Tests that need ExifTool run the real one, in the integration test project.

### Data Folder

The data folder is `%LOCALAPPDATA%\IcloudOrganizer\` unless `--data-dir` names another one. LocalAppData suits the backups, because they can be large and should not roam to other PCs.

```
settings.json               user settings, with a schemaVersion field
changelog/<batch-id>.json   one record per batch
backups/<batch-id>/         original files from that batch
place-cache.json            cached place search results
logs/                       rolling log files
```

A batch record holds the batch ID, the time, the status, and one entry for each file. Each entry holds the path, the SHA-256 hash and the metadata before the change, and the SHA-256 hash after it. Each JSON file has a `schemaVersion` field. Core reads older versions and writes the current one.

## Safety Design

`Safety.BatchRunner` applies a batch in this order:

1. It checks every path against the path guard. The guard refuses any file under the iCloud Photos folder that the settings name, and any file with the cloud placeholder attributes `Offline` or `RecallOnDataAccess`.
2. It checks free space for the backups, and stops before any change if there is not enough.
3. It writes the batch record with the status `applying`.
4. For each file, it copies the original into the batch's backup folder and checks the copy's SHA-256 hash. Then it writes the new metadata with ExifTool. Then it reads the file back and checks two things: the metadata matches the plan, and the image data hash is unchanged. If a check fails, it restores the original from the backup and marks the file as failed.
5. It sets the batch status to `applied`, with the result of each file.

If the app stops during step 4, the next start finds the batch with the status `applying`. It offers to undo the files that changed, so no batch stays half applied without the user knowing.

Undo restores each file from its backup, but only if the file's current hash matches the hash after the change. If the user changed the file in another app, undo skips it and reports a conflict.

Only the user clears backups, from the history screen. Clearing a batch's backups keeps its record in the change log, so the history stays complete, but that batch can no longer be undone.

## Places

### Service

The app uses Photon's public instance, and Google is the fallback if Photon's results prove too weak. [decisions/place-search.md](decisions/place-search.md) explains the choice and compares the other services.

Core reaches every service through `IPlaceSearch`, so a switch changes one class and the settings.

### Usage Rules

`PhotonPlaceSearch` treats the public instance with care:

- It waits until the user pauses typing for 300 ms, and it cancels a request when a newer one starts.
- It sends at most two requests per second.
- It sends a User-Agent that names the app and links to the repo.
- It caches results in `place-cache.json` and checks the cache before it sends a request.
- The place search box shows the OpenStreetMap attribution.

A place result has a display name and coordinates. The app writes the coordinates of the result into the file, which suits the city-level locations that the spec describes.

## Quality Assurance

### Static Checks

- `Directory.Build.props` turns on nullable reference types, `TreatWarningsAsErrors`, and the .NET analyzers at `latest-recommended`.
- `.editorconfig` defines the code style. `dotnet format --verify-no-changes` checks it.

### Test Levels

The scope column lists the planned coverage of each project. [Implementation Status](#implementation-status) lists the tests that exist today.

| Project | Scope | Runs where |
|---|---|---|
| `Core.Tests` | Unit tests of pure logic: edit merging, time zones and offsets, shutter and aperture conversions, the tag mapping against recorded ExifTool JSON, change log serialization, and the path guard. No ExifTool process and no network. | Windows and Linux |
| `Core.IntegrationTests` | The real ExifTool on copies of the synthetic fixtures, in a temporary folder: metadata round trips, an unchanged image data hash after a write, backup and apply and undo end to end, recovery after a stop in the middle of a batch, and the match with the iPhone app's tag format. | Windows and Linux |
| `ViewModels.Tests` | Screen logic with fake Core services: "mixed" values across several photos, staged edits, the review table, and undo from history. | Windows and Linux |
| `App.UiTests` | The real app, driven through UI Automation with FlaUI. It starts the exe with a temporary `--data-dir`, a copy of the fixtures as `--folder`, and `--place-search fake`. Scenarios cover the main workflows: open a folder, select a roll, set shared fields, set a field on one photo, review, apply, undo, and clear backups. Each test checks the files with ExifTool afterward, and saves a screenshot of each step. | Windows, unlocked desktop |

### Test Data

All test images are synthetic. `tools/make-fixtures.py` generates small JPEG files with plain colors and text labels, and they are committed under `tests/fixtures/`. The `.gitignore` file ignores images everywhere else, so a real photo cannot be committed by mistake. Tests copy fixtures into a temporary folder before they change them.

Test data never uses real locations of the owner. It uses well-known public places in other cities.

### Running Tests from WSL

Agents work from WSL2, and the repo lives on the Windows drive. `scripts/dev.sh` runs the tests in two ways:

- On Windows, through the Windows .NET SDK's `dotnet.exe`. This runs every test level, including the UI tests. It uses relative paths, because WSL interop does not translate path arguments.
- On Linux, in a Docker container built from `tools/linux-test.Dockerfile`. The image is the official .NET SDK image for the version that `global.json` pins, plus Perl, which runs the Perl distribution of ExifTool. This runs the Core and ViewModels tests with no Windows involved, and it proves that those projects stay free of Windows APIs. Nothing is installed in WSL itself.

```bash
scripts/dev.sh build          # dotnet build, on Windows
scripts/dev.sh test           # unit, integration, and view model tests, on Windows
scripts/dev.sh test-linux     # the same tests minus the App, on Linux in the container
scripts/dev.sh uitest         # UI tests on Windows; needs an unlocked desktop
scripts/dev.sh run [args]     # starts the app in the desktop session
scripts/dev.sh format         # checks the code style
```

Windows and Linux builds write to separate output folders, through the .NET artifacts output layout with one folder per operating system, so the two builds never overwrite each other's files.

The UI tests save screenshots under `artifacts/windows/bin/IcloudOrganizer.App.UiTests/debug/TestResults/screenshots/`. An agent can open them to check a change visually. On a locked desktop, each UI test fails at once with a message that says to unlock it. [testing.md](testing.md) has the details.

### Continuous Integration

GitHub Actions runs one workflow on each pull request and each push to `main`. Standard GitHub-hosted runners, Windows included, are free and unlimited for public repositories, so CI costs nothing while the repo stays public.

The `linux` job runs on `ubuntu-latest`. It fetches the Perl ExifTool, restores in locked mode, and runs the Core and ViewModels tests, so CI fails if those projects start to depend on Windows.

The `windows` job runs on `windows-latest`, with these steps:

1. fetch ExifTool, because the App build copies it next to the exe
2. restore in locked mode
3. `dotnet format --verify-no-changes`
4. build
5. run the unit, integration, and view model tests
6. run the UI tests, and upload the screenshots as an artifact

GitHub-hosted Windows runners have a desktop session, so the UI tests run there. If the UI tests turn out to be unreliable in CI, step 6 becomes advisory, and a local UI test run on the development PC is required before each merge.

If the repo ever becomes private, Windows minutes would count against the free monthly allowance. Then the workflow would keep only the `linux` job, and the Windows tests would run locally before each merge.

## Working with Agents

### Instruction Files

- `AGENTS.md` at the root is always loaded. It holds the rules that apply everywhere, the commands from `scripts/dev.sh`, and links to the docs.
- Each component folder has its own `AGENTS.md`, with the rules for that component and links to its detail docs. For example, `src/IcloudOrganizer.Core/AGENTS.md` says that only `Metadata` may name ExifTool tags, and links to `docs/metadata-tags.md`.
- Detail docs live under `docs/`. An `AGENTS.md` file stays short and links to them, rather than repeating them.

### Rules for the Root AGENTS.md

- Docs and code comments describe the code as it is now. Each one must make sense to a reader who has never seen an earlier version. Never write comments like "this used to do X, but that failed, so now it does Y". Git history is the record of past versions.
- Never change, delete, or create files in the real iCloud Photos folder, and never use real photos in tests. Tests use the synthetic fixtures only.
- Keep personal data out of the repo: no real photos, no real locations, no user paths, and no secrets.
- Keep Core and ViewModels free of WPF and other Windows-only APIs.
- Run `scripts/dev.sh test` before you report a change as done. Also run `scripts/dev.sh test-linux` for any change to Core or the ViewModels, and `scripts/dev.sh uitest` for any change to the App or the ViewModels.
- When a change affects a contract in this document, update this document in the same change.

### Docs

| Doc | Content | Status |
|---|---|---|
| `docs/product-spec.md` | what the app does, and its scope | exists |
| `docs/architecture.md` | this document | exists |
| `docs/icloud-sync-experiment.md` | how iCloud for Windows handles changes to its folder | exists |
| `docs/decisions/` | one file for each major choice, with its reasons and the alternatives considered | exists |
| `docs/testing.md` | how to run each test level, and how to write a UI test | exists |
| `docs/metadata-tags.md` | the mapping from each model field to EXIF and XMP tags | planned, with the metadata code |

## Open Questions

### HEIC Display

HEIC support comes after the MVP. WPF decodes HEIC only when the HEIF and HEVC extensions from the Microsoft Store are installed. The other option is to bundle Magick.NET for decoding. The choice can wait until other photos are in scope.
