# Decision: GUI Framework

## Decision

The app uses WPF on .NET 10.

## Reasons

- WPF is mature, and its UI Automation support is good, so FlaUI can drive the real app in UI tests.
- WPF's Fluent theme gives the app a native Windows 11 look, with light and dark modes that follow the Windows setting.
- WPF decodes images through Windows Imaging Component, so it shows JPEG and TIFF files without extra libraries.
- WPF data binding suits a metadata form with many fields and several selected photos.

WPF's Fluent theme is marked as experimental in .NET 10. The app turns it on in `App.xaml` with `ThemeMode="System"` and does not set the theme from code, so a change to that API can only affect one line.

## Alternatives Considered

- **WinUI 3** needs the Windows App SDK runtime and has weaker tooling for unpackaged apps. It offers little that WPF with the Fluent theme does not.
- **Avalonia** runs on Linux and macOS, which the spec does not need. It draws its own controls, so it looks less native on Windows, and its image decoding has no HEIC support.
- **WinForms** has weaker data binding than WPF, and the metadata form depends on data binding.
