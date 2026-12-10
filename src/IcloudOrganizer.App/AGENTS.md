# App

The WPF app: views, image display, Windows services, and startup. [docs/architecture.md](../../docs/architecture.md#app) describes it.

- Keep logic out of code-behind. Put it in a view model, where tests can reach it.
- Give every control that a UI test uses an `AutomationProperties.AutomationId`.
- The Fluent theme is set only in `App.xaml`, with `ThemeMode="System"`, because its API is experimental in .NET 10.
- The build copies ExifTool from `.tools/exiftool/windows/` next to the exe, and fails with a message if it is missing.
- Core's `Settings/CommandLineOptions.cs` parses the command line, so its tests run on Linux. Keep the table in `docs/architecture.md` in step with it.
- UI tests go in `tests/IcloudOrganizer.App.UiTests`.
