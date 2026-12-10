# iCloud Organizer

A Windows desktop app for fixing the metadata of photos before they are uploaded to iCloud Photos, with a focus on film scans.

The app writes metadata into the image files themselves, so the data stays correct on every platform. It can edit the capture date and time with a time zone, the camera, the lens, the exposure settings, the location, and the film details. It edits a whole roll of film at once.

Every change is backed up first, and any batch of changes can be undone.

## Status

In development. The project structure, tests, and CI are in place, and the editing features are not built yet. [docs/product-spec.md](docs/product-spec.md) describes the scope, and [docs/architecture.md](docs/architecture.md) describes the design.

## Requirements

- Windows 10 or later
- iCloud for Windows, with iCloud Photos turned on, to upload the fixed files

## Building

The app is a .NET 10 WPF app. With the [.NET 10 SDK](https://dotnet.microsoft.com/download) on Windows, run these from WSL:

```bash
scripts/dev.sh build     # build, after it downloads the pinned ExifTool
scripts/dev.sh test      # run the tests
scripts/dev.sh run       # start the app
```

[docs/testing.md](docs/testing.md) covers every test level.

## Contributing

This is a personal project. See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

[MIT](LICENSE)
