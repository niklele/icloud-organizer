# Testing

This doc explains how to run each test level and how to write a new test. [architecture.md](architecture.md#quality-assurance) describes what each level covers.

## Setup

The tests need the Windows .NET SDK that `global.json` pins, and Docker for the Linux tests. Install the SDK on Windows with `winget install Microsoft.DotNet.SDK.10`. WSL needs no .NET install.

`scripts/dev.sh` downloads ExifTool into `.tools/exiftool/` on first use. It downloads the Windows build for Windows runs and the Perl build for Linux runs. Both builds are the version that `tools/exiftool.json` pins, and the scripts check each download against its SHA-256 hash.

## Running Tests

| Command | Runs | Where |
|---|---|---|
| `scripts/dev.sh test` | `Core.Tests`, `Core.IntegrationTests`, `ViewModels.Tests` | Windows, through `dotnet.exe` |
| `scripts/dev.sh test-linux` | the same three projects | Linux, in the `icloud-organizer-linux-test` container, tagged with the SDK version from `global.json` |
| `scripts/dev.sh uitest` | `App.UiTests` | Windows, on an unlocked desktop |
| `scripts/dev.sh format` | the code style check | Windows |

`IcloudOrganizer.Tests.slnf` lists the projects that `test` and `test-linux` run. Add a new test project to it unless the project needs Windows.

The test projects use xUnit v3 on Microsoft.Testing.Platform, which `global.json` selects. To run one project or one test with the Windows SDK, run commands like these from the repo root:

```bash
dotnet.exe test --project tests/IcloudOrganizer.Core.Tests
dotnet.exe test --project tests/IcloudOrganizer.Core.Tests --filter-method "*DataFolder*"
```

Windows and Linux builds write to `artifacts/windows/` and `artifacts/linux/`, so the two can run one after the other on the same checkout. The Linux container keeps its NuGet packages in the Docker volume `icloud-organizer-nuget`.

## Unit Tests

Unit tests cover pure logic, with no ExifTool process, no network, and no files outside a temporary folder. Name each test as a sentence, such as `Resolve_without_override_uses_app_folder_under_local_app_data`, with the arrange, act, and assert steps separated by blank lines.

## Integration Tests

Integration tests run the real ExifTool. `RepoPaths.ExifTool` finds the build for the current OS in `.tools/exiftool/`. A test that changes a file first copies a fixture from `tests/fixtures/` into a temporary folder.

## UI Tests

UI tests start the app's exe and drive it through UI Automation with FlaUI. A test looks like this:

```csharp
[Fact]
public void Starts_with_no_folder_open()
{
    using var session = AppSession.Start();

    var status = session.Find("StatusText").Name;
    session.Screenshot("main-window-empty");

    Assert.Equal("No folder open", status);
}
```

- `AppSession.Start(args)` starts the app with a temporary data folder, `--place-search fake`, and any extra arguments. Disposing the session closes the app and deletes the data folder.
- `session.Find(id)` finds a control by its AutomationId. Give each control that a test needs an `AutomationProperties.AutomationId` in XAML.
- `session.Screenshot(name)` saves a PNG of the main window to `artifacts/windows/bin/IcloudOrganizer.App.UiTests/debug/TestResults/screenshots/`. The window renders itself into the image, so windows on top of it do not appear.

The UI tests need an unlocked desktop, because UI Automation cannot reach a window on a locked one. On a locked desktop, each test fails at once with a message that says to unlock it.

## Test Data

All images are synthetic, and they are committed under `tests/fixtures/`. To change them, edit `tools/make-fixtures.py` and run it:

```bash
uv run --no-project --with pillow tools/make-fixtures.py
```

The script's output is deterministic, so running it again leaves the files unchanged. Test data never uses real photos or real locations of the owner.
