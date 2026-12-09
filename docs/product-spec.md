# Product Spec

iCloud Organizer is a Windows desktop app for fixing the metadata of photos in an iCloud Photos library. Most of these photos are film scans. The app writes the metadata into the image files themselves, so the data stays correct on every platform and in every app that reads the file.

## Problem

Film scans arrive with no useful metadata. The scanner sets the date taken to the scan date, and the file has no camera, lens, exposure, or location data. A companion iPhone app can tag new scans before upload, but older scans have no metadata.

The Photos app can edit the location and the date of many photos at once, but it falls short in two ways:

- Its date edit changes only the date in the Photos library. The original file keeps its old capture time, so other apps and platforms still see the wrong date.
- It cannot edit the camera, the lens, the exposure, or the film details.

## Users

The only user is the owner of the library. It is a personal project with public source code.

## Scope

### MVP

- Edit film scans that are already in the iCloud Photos folder on Windows, such as `G:\iCloud Photos`.
- Edit one photo or a batch of selected photos.
- Find duplicate photos and remove the extra copies.
- Back up every file before the app changes or removes it, and undo any batch.
- Run only on Windows.

### After the MVP

The order below is the order of priority.

1. Edit scans before they are uploaded to iCloud, in a folder that the user chooses. The app must not depend on the iCloud folder, so this workflow stays possible from the start. It is also the fallback if the sync experiment shows that iCloud does not pick up edits.
2. Other photos, such as phone photos.
3. Videos.
4. A map for picking a precise location.
5. A setting for the 35mm-equivalent focal length, for formats other than full frame.
6. An installer, a Start menu entry, and full keyboard navigation.

### Out of Scope

- iCloud operations other than removing duplicates, such as moving photos to albums or managing shared albums.
- macOS and other platforms.
- Code signing, and publishing to the Microsoft Store or winget.

## Workflows

### Fix a Roll

A typical batch is one film roll.

1. The user finds the roll's photos, either by browsing the library or with a filter.
2. The user selects the whole roll and sets the fields that the frames share. These are usually the camera, the film stock, the ISO, and the roll number.
3. The user selects a subset and sets the fields that only the subset shares, such as the lens.
4. The user steps through the frames one by one and sets the fields that are different for every frame. These are the date and time, the location, and the shutter speed and aperture when they are known.
5. The user reviews the pending changes and applies them. The app backs up the files and then writes the metadata.

### Find Photos to Fix

The app has a filter for each of these heuristics:

- The photo has no date taken.
- The photo has no location.
- The photo has no camera data.
- The file date and the EXIF date disagree.

The user can also pick any photo in the library without a filter.

### Remove Duplicates

1. The user opens a list of duplicate groups. A group is a set of files with identical image data, such as `IMG_1234.JPG` and `IMG_1234(1).JPG`. The app compares only the image data, so two copies of one scan are duplicates even when their metadata differs.
2. For each group, the user sees the copies side by side, with their paths and metadata, and the app highlights the fields that differ. The user picks the copy to keep. The app suggests one, such as the copy with the most metadata, or the copy without a `(1)` suffix.
3. The user reviews the batch and applies it. The app backs up each extra copy and then deletes it from the iCloud folder.

Files in the `Shared` folder belong to shared albums. Removing one would change a shared album, so the app never removes a file in `Shared`. A copy in `Shared` does not count as an extra copy of a photo in `Photos`.

### Undo and Clear Backups

- The app keeps a change log. Each entry records a batch, the files in the batch, and the old and new values.
- The user can undo a batch, which restores the files from the backup. Undoing a duplicate removal puts the deleted copies back in the folder.
- Backups are cleared only when the user clears them in the app. The app never clears them on its own.

## Metadata

### Fields

| Field | MVP | Notes |
|---|---|---|
| Date and time taken | Yes | The original capture time, plus a time zone that the user sets per photo, because photos are often taken while travelling |
| Camera make and model | Yes | |
| Lens | Yes | Can differ within one roll |
| Focal length | Yes | Real focal length; the 35mm equivalent comes later |
| Shutter speed | Yes | Optional, because it is not always recorded |
| Aperture | Yes | Optional, because it is not always recorded |
| ISO | Yes | The box speed or the rated speed of the film |
| Location | Yes | Often city-level only |
| Film stock | Yes | No standard EXIF field exists, so the implementation plan decides where to store it |
| Roll and frame number | Yes | No standard EXIF field exists |
| Lab | Yes | No standard EXIF field exists |
| Caption | Yes | |
| Keywords | Yes | |

### Precision

- The date and time only need to be accurate to about 8 hours. For example, 5 PM on Nov 28 stands in for "the evening of Nov 28." The UI should make an approximate time fast to enter.
- The location is often the whole city. In the MVP the user picks a location with a place search, and the app writes the coordinates of the result.

### Tags Written

The app writes the actual capture time: `DateTimeOriginal`, `CreateDate`, and their `OffsetTime*` fields, plus the matching XMP tags. It does not write only an adjusted time.

The companion iPhone app already writes metadata in a format that works with iCloud, so this app follows the same format. Then scans that the iPhone app tagged and scans that this app tagged look the same. A sample file has these tags:

- EXIF `Make`, `Model`, `LensMake`, `LensModel`, `LensSpecification`
- EXIF `DateTimeOriginal`, `DateTimeDigitized`, `DateTime`, and `OffsetTime`, `OffsetTimeOriginal`, `OffsetTimeDigitized`
- EXIF `ExposureTime`, `FNumber`, `ShutterSpeedValue`, `ApertureValue`, `ISOSpeedRatings`
- EXIF GPS latitude and longitude
- XMP `photoshop:DateCreated`, `xmp:CreateDate`, `aux:Lens`, `aux:LensInfo`
- XMP `Iptc4xmpExt:DigitalSourceType` set to `negativeFilm`

## Data Safety

- Before the app changes or removes a file, it copies the original into a backup folder under the user's AppData folder on C:.
- The app checks that the backup copy matches the original before it writes to the original or removes it.
- The app never removes the last copy of a photo. It checks again, just before each removal, that the copy it keeps still exists and still has the same image data.
- The app writes each file safely, so a crash or a full disk never leaves a half-written photo.
- The change log and the backups stay until the user clears them in the app.
- The app warns the user before a batch if the disk does not have enough free space for the backups.
- Files in the iCloud folder may be online-only, so reading one makes iCloud download it. The app must handle a file that is still downloading, or that iCloud changes while the app works on it.

## Quality Requirements

### Tech Stack

The app uses .NET 10. The core library targets plain `net10.0`, so its tests run on Linux in WSL2. The GUI project runs on Windows.

### Testing

- The logic for reading metadata, writing metadata, backups, and undo lives in a library that has no GUI. Its tests run in WSL2 without Windows.
- An end-to-end test drives the real Windows app from WSL2, so a coding agent can build, run, and check changes on its own. For example, a UI Automation script can run through `powershell.exe`, check the window, and save screenshots.
- Tests use synthetic images only. They never read or write the real photo library.

### Windows Behavior

- MVP: settings live under the user's AppData folder.
- After the MVP: an installer, a Start menu entry, and full keyboard navigation.

### Public Repo

- The license is MIT.
- `CONTRIBUTING.md` says that this is a personal project and that contributions are not wanted yet.
- The repo holds no personal data. That means no real photos, no locations, no hard-coded user paths, and no keys or secrets. Paths such as the library folder come from settings, and the docs use placeholders.
- The place search uses a service that needs no secret key in the repo, or it reads the key from local settings.

## Open Questions

### iCloud Sync Experiment

It is not known whether iCloud for Windows uploads edits to a file that is already in iCloud. It might ignore the edit, or it might upload the edited file as a new photo. Even when the edit uploads, the Photos app may keep showing the old values. Users in the Apple Support Community report that Photos copies a file's EXIF data into its library at import and does not read the file's EXIF data again.

The experiment edits one or two throwaway photos and checks the result in the Photos app on iPhone and on the web. Its results go in `docs/icloud-sync-experiment.md`. If edits do not sync, the MVP becomes the workflow that edits scans before upload.

The experiment also deletes a throwaway duplicate from the iCloud folder and checks three things:

- whether iCloud deletes the photo, and whether the photo goes to Recently Deleted
- whether iCloud deletes only that copy, and not the other copy with the same image data
- whether a deleted copy that the app restores comes back as the same photo or as a new upload

### Near Duplicates

The MVP finds only copies with identical image data. Should a later version also find copies whose image data differs, such as the same photo at a different size, or the same photo saved again with different compression?

### Decisions for the Implementation Plan

- The GUI framework. .NET 10 is decided, but the GUI framework is not. WinForms, WPF, and WinUI 3 run only on Windows, and Avalonia also runs on Linux and macOS. The framework has to display HEIC files.
- The tool for writing metadata. ExifTool is the standard choice and handles HEIC.
- Where to store the film stock, the roll and frame number, and the lab.
- Which place search service to use.
