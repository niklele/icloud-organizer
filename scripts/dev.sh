#!/usr/bin/env bash
# Builds, tests, and runs the app from WSL. Run it from anywhere in the checkout.
#
#   scripts/dev.sh build          build everything with the Windows .NET SDK
#   scripts/dev.sh test           unit, integration, and view model tests on Windows
#   scripts/dev.sh test-linux     the same tests on Linux, in a Docker container
#   scripts/dev.sh uitest         UI tests on Windows; needs an unlocked desktop
#   scripts/dev.sh run [args]     build and start the app in the desktop session
#   scripts/dev.sh format         check the code style
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$repo"

# WSL interop does not translate path arguments, so every path passed to a Windows
# program below is relative to the repo root.
dotnet_exe() {
    if command -v dotnet.exe >/dev/null 2>&1; then
        dotnet.exe "$@"
    else
        "/mnt/c/Program Files/dotnet/dotnet.exe" "$@"
    fi
}

fetch_windows_exiftool() {
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File 'tools\fetch-exiftool.ps1' | tr -d '\r'
}

linux_image=icloud-organizer-linux-test

case "${1:-}" in
    build)
        fetch_windows_exiftool
        dotnet_exe build IcloudOrganizer.slnx
        ;;
    test)
        fetch_windows_exiftool
        dotnet_exe test --solution IcloudOrganizer.Tests.slnf
        ;;
    test-linux)
        tools/fetch-exiftool.sh
        sdk_version="$(python3 -c 'import json; print(json.load(open("global.json"))["sdk"]["version"])')"
        docker build -q -t "$linux_image:$sdk_version" \
            --build-arg "DOTNET_SDK_VERSION=$sdk_version" \
            -f tools/linux-test.Dockerfile tools >/dev/null
        docker run --rm \
            -v "$repo:/repo" \
            -v icloud-organizer-nuget:/root/.nuget/packages \
            "$linux_image:$sdk_version" \
            dotnet test --solution IcloudOrganizer.Tests.slnf
        ;;
    uitest)
        fetch_windows_exiftool
        dotnet_exe test --project tests/IcloudOrganizer.App.UiTests
        echo "Screenshots: artifacts/windows/bin/IcloudOrganizer.App.UiTests/debug/TestResults/screenshots/"
        ;;
    run)
        shift
        fetch_windows_exiftool
        dotnet_exe build src/IcloudOrganizer.App
        # WSL interop quotes each argument for Windows, so paths with spaces, quotes,
        # or a trailing backslash reach the app unchanged.
        setsid artifacts/windows/bin/IcloudOrganizer.App/debug/IcloudOrganizer.exe "$@" \
            </dev/null >/dev/null 2>&1 &
        ;;
    format)
        dotnet_exe format IcloudOrganizer.slnx --verify-no-changes
        ;;
    *)
        sed -n '2,9p' "$0" | sed 's/^# \{0,1\}//'
        exit 2
        ;;
esac
