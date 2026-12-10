# Product Spec

iCloud Organizer is a Windows desktop app for fixing the metadata of photos before they are uploaded to iCloud Photos. Most of these photos are film scans. The app writes the metadata into the image files themselves, so the data stays correct on every platform and in every app that reads the file.

## Problem

Film scans arrive with no useful metadata. The scanner sets the date taken to the scan date, and the file has no camera, lens, exposure, or location data. A companion iPhone app can tag new scans before upload, but older scans have no metadata.

The Photos app can edit the location and the date of many photos at once, but it falls short in two ways:

- Its date edit changes only the date in the Photos library. The original file keeps its old capture time, so other apps and platforms still see the wrong date.
- It cannot edit the camera, the lens, the exposure, or the film details.

## Users

The only user is the owner of the library. It is a personal project with public source code.

## Scope

### MVP

- Edit film scans before they are uploaded to iCloud, in a folder that the user chooses.
- Edit one photo or a batch of selected photos.
- Back up every file before the app changes it, and undo any batch.
- Run only on Windows.

### After the MVP

The order below is the order of priority.

1. Fix photos that are already in iCloud. iCloud for Windows ignores edits to existing files, so the app would save a fixed copy under a new file name in the iCloud Photos folder, and iCloud would upload it as a new photo. The user would then delete the original in the Photos app.
2. Other photos, such as phone photos.
3. Videos.
4. Find duplicate photos, which are files with identical image data, even when their metadata differs. Deleting a file in the iCloud Photos folder does not delete the photo from iCloud, so the app would list the extra copies for the user to delete in the Photos app. It would leave out shared albums.
5. A map for picking a precise location.
6. A setting for the 35mm-equivalent focal length, for formats other than full frame.
7. An installer, a Start menu entry, and full keyboard navigation.

### Out of Scope

- iCloud operations, such as deleting photos, moving photos to albums, or managing shared albums.
- macOS and other platforms.
- Code signing, and publishing to the Microsoft Store or winget.

## Workflows

### Fix a Roll

A typical batch is one film roll.

1. The user opens the folder that holds the roll's scans, and finds the photos either by browsing or with a filter.
2. The user selects the whole roll and sets the fields that the frames share. These are usually the camera, the film stock, the ISO, and the roll number.
3. The user selects a subset and sets the fields that only the subset shares, such as the lens.
4. The user steps through the frames one by one and sets the fields that are different for every frame. These are the date and time, the location, and the shutter speed and aperture when they are known.
5. The user reviews the pending changes and applies them. The app backs up the files and then writes the metadata.
6. The user uploads the fixed files to iCloud. One way is to copy them into the iCloud Photos folder, because iCloud for Windows uploads new files and keeps their metadata.

### Find Photos to Fix

The app has a filter for each of these heuristics:

- The photo has no date taken.
- The photo has no location.
- The photo has no camera data.
- The file date and the EXIF date disagree.

The user can also pick any photo in the folder without a filter.

### Undo and Clear Backups

- The app keeps a change log. Each entry records a batch, the files in the batch, and the old and new values.
- The user can undo a batch, which restores the files from the backup.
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
| Film stock | Yes | No standard EXIF field exists. The app stores it in an XMP property and also adds it as a keyword, so Photos can search by it. [decisions/film-details.md](decisions/film-details.md) explains the choice. |
| Roll and frame number | Yes | Stored the same way as the film stock. The roll number is also added as a keyword. |
| Lab | Yes | Stored the same way as the film stock |
| Caption | Yes | |
| Keywords | Yes | |

### Precision

- The date and time only need to be accurate to about 8 hours. For example, 5 PM on Nov 28 stands in for "the evening of Nov 28." The UI should make an approximate time fast to enter.
- The location is often the whole city. In the MVP the user picks a location with a place search, and the app writes the coordinates of the result.

### Tags Written

The app writes the actual capture time: `DateTimeOriginal`, `CreateDate`, and their `OffsetTime*` fields, plus the matching XMP tags. It does not write only an adjusted time.

The companion iPhone app, Lightme - Logbook, already writes metadata in a format that works with iCloud, so this app follows the same format. Then scans that the iPhone app tagged and scans that this app tagged look the same. A sample file has these tags:

- EXIF `Make`, `Model`, `LensMake`, `LensModel`, `LensSpecification`
- EXIF `DateTimeOriginal`, `DateTimeDigitized`, `DateTime`, and `OffsetTime`, `OffsetTimeOriginal`, `OffsetTimeDigitized`
- EXIF `ExposureTime`, `FNumber`, `ShutterSpeedValue`, `ApertureValue`, `ISOSpeedRatings`
- EXIF GPS latitude and longitude
- XMP `photoshop:DateCreated`, `xmp:CreateDate`, `aux:Lens`, `aux:LensInfo`
- XMP `Iptc4xmpExt:DigitalSourceType` set to `negativeFilm`

The sample has no film stock, roll, or lab, because Lightme - Logbook does not write them. It also has tags in the `aura` namespace from the lab's scanner software, and the app keeps those unchanged.

The app writes the film details to the AnalogExif XMP namespace, and the caption and keywords to both XMP and IPTC. [decisions/film-details.md](decisions/film-details.md) has the details.

## Data Safety

- The app never changes or deletes a file that is already in the iCloud Photos folder. iCloud for Windows does not upload such a change, and it can later discard the change when it frees up space. Then the file would show values that the iCloud library does not have. `docs/icloud-sync-experiment.md` has the details.
- Before the app changes a file, it copies the original into a backup folder under the user's AppData folder on C:.
- The app checks that the backup copy matches the original before it writes to the original.
- The app writes each file safely, so a crash or a full disk never leaves a half-written photo.
- The change log and the backups stay until the user clears them in the app.
- The app warns the user before a batch if the disk does not have enough free space for the backups.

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
- The repo holds no personal data. That means no real photos, no locations, no hard-coded user paths, and no keys or secrets. Paths such as the photo folder come from settings, and the docs use placeholders.
- The place search uses a service that needs no secret key in the repo, or it reads the key from local settings.

## Decisions

The architecture doc and the decision records hold the choices that this spec left open:

- The GUI framework is WPF on .NET 10. [decisions/gui-framework.md](decisions/gui-framework.md) explains the choice. HEIC display comes after the MVP, and [architecture.md](architecture.md#heic-display) lists the options for it.
- ExifTool reads and writes the metadata. [architecture.md](architecture.md#runtime) gives the reasons.
- The film details go into the AnalogExif XMP properties, and the film stock and the roll also become keywords. [decisions/film-details.md](decisions/film-details.md) explains the choice.
- The place search uses Photon, with Google as the fallback. [decisions/place-search.md](decisions/place-search.md) explains the choice.
