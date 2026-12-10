# Decision: Where to Store Film Details

## Status

Decided: option 3. The app writes the film details to the AnalogExif XMP properties, and it adds keywords that it builds from them, such as `Kodak Portra 400` and `Roll 12`.

## Fields

EXIF has no standard tags for these film details from the product spec:

- the film stock, such as "Kodak Portra 400"
- the roll number
- the frame number
- the lab

## What the Sample File Holds

A film scan from the owner's library holds these film tags. A lab scanned it, and the owner tagged it with the Lightme - Logbook iPhone app.

| Tag | Value | Where it comes from |
|---|---|---|
| `IFD0:Software`, `XMP-xmp:CreatorTool` | `AuraEditor 1.4.1.7` | the lab's scanner software |
| `XMP-aura:FilmType` | `ColorNegative` | the lab's scanner software |
| `XMP-aura:FrameNumber` | `1` | the lab's scanner software |
| `XMP-aura:FrameFormat` | `FullFrame` | the lab's scanner software |
| `XMP-aura:ScanNumber` | a UUID | the lab's scanner software |
| `XMP-iptcExt:DigitalSourceType` | `negativeFilm` | not known |

AuraEditor is the software for the Aura 35 film scanner that labs use, made by Aura Lab. AuraEditor writes the `aura` namespace, `http://ns.auralab.com/aura35/1.0/`, and no public document describes it. The sample has no film stock, roll, or lab in any tag.

Lightme - Logbook records each shot on the phone while the owner shoots the roll: the time, the location, the camera, the lens, and the exposure. The app keeps the shots as a roll. After the lab scans the roll, the app opens the scans from the Files app and writes the shot data into them. It writes only standard EXIF and XMP fields, and it keeps the scanner's `aura` tags. It knows the film stock of each roll, but neither of the two scans that it tagged has a film stock tag.

A second scan from the same roll was rotated in the Photos app on iPhone. Photos saved a new copy of the image for that edit, and iCloud for Windows downloaded the edited copy. That copy keeps the standard EXIF and XMP fields, but it has none of the `aura` tags. So an edit in Photos drops XMP namespaces that Photos does not know, at least from the copy that it saves.

The camera, lens, exposure, and date tags in the sample follow the standard EXIF and XMP tags, which `docs/metadata-tags.md` will list. This decision covers only the film details.

## Options

1. **AnalogExif namespace.** Write the structured XMP properties that the AnalogExif tool defined, in the namespace `http://analogexif.sourceforge.net/ns`. They are `Film`, `RollId`, `ExposureNumber` for the frame number, and `Lab`.
2. **Caption and keywords.** Write the film details as text into the standard caption and keyword fields, `dc:description` and `dc:subject`, and their IPTC copies. Negative Lab Pro uses this approach when it exports film scans.
3. **AnalogExif, plus keywords that the app derives from it.** Write the AnalogExif properties as the record of the film details. Also add keywords that the app builds from them, such as `Kodak Portra 400` and `Roll 12`, so that Photos can search by them. The app leaves the caption to the user.

## Criteria Matrix

| Criterion | 1. AnalogExif | 2. Caption and keywords | 3. AnalogExif plus keywords |
|---|---|---|---|
| Holds each field in its own tag, so the app reads it back exactly | Yes. Each field has its own property. | No. The app has to parse its own text back out of the caption and keywords. | Yes. The AnalogExif properties hold the values, and the keywords are only a copy. |
| Photos shows the film stock | No. Photos ignores custom XMP namespaces. | Yes, in the caption. | Yes, as a keyword. The iPhone and the Mac show the keywords of each photo. |
| Photos can search by the film stock and the roll | No. | Yes. | Yes, through the keywords. |
| Keeps the user's own caption and keywords separate | Yes. | No. The film text and the user's text share the same fields. | Mostly. The caption stays the user's. The app updates only the keywords that it derived from the old AnalogExif values. |
| Other film tools read it | A few: AnalogExif, Exiv2 tools such as filmtagger, and a third-party digiKam plugin. Lightroom and darktable do not show it. | Every photo tool reads the caption and keywords, but they see only text. | The same as options 1 and 2 together. |
| ExifTool support | ExifTool needs a config file in the repo to write it. A test of the same kind of config file for the `aura` namespace worked. | ExifTool writes these tags without a config file. | ExifTool needs the config file. |
| Status of the format | AnalogExif is unmaintained, with no update since 2013. Its schema is frozen, so nothing in it changes. | These are the standard XMP and IPTC fields. | The same as option 1. |
| Risk that another app drops the data on save | High. An edit in Photos drops custom namespaces from the copy that it saves, as the rotated scan shows. Other apps that rewrite XMP can drop it too. | Low. Photos keeps the caption and keywords in its own library. | Low for the keywords. High for the AnalogExif properties, the same as option 1. |
| Work in the app | One config file, and one model field for each property. | Text formatting and parsing, and merging with the user's caption and keywords. | Option 1, plus the code that adds and removes the derived keywords. |
| Matches the sample file | Partly. The sample has no film stock, roll, or lab to match. The app can read `aura:FrameNumber` when `ExposureNumber` is missing. | The same as option 1. | The same as option 1. |

## Decision

Option 3: AnalogExif, plus keywords that the app derives from it.

The app needs to read the film details back exactly, so that editing a roll shows each field and "mixed" values work. Only the AnalogExif options do that. Option 3 also lets the owner search Photos by film stock and roll, which is the main way to use these details in the library. The caption stays the user's text in all cases.

An edit in Photos drops the AnalogExif properties from the copy that it saves, but the keywords stay, both in the Photos library and in the file. So with option 3, the film stock and the roll stay searchable after an edit in Photos.

AnalogExif's lack of maintenance matters little, because the app needs only four properties and their schema is fixed. Defining a namespace for this app alone would give the same data with no other tool able to read it.

The app should also keep the scanner's `aura` tags unchanged, because it does not own them.

## Keyword Experiment

Three synthetic test photos were copied into the iCloud Photos folder on Windows. One had its title, caption, and keywords only in XMP (`dc:title`, `dc:description`, `dc:subject`). One had them only in IPTC (`ObjectName`, `Caption-Abstract`, `Keywords`). The third had them in both, plus the AnalogExif properties.

Photos kept all of them, from each of the three photos:

- A search on iPhone found each photo by each of its keywords.
- The iPhone showed the caption and the keywords of each photo.
- Photos on the Mac showed the title of each photo. The iPhone shows no titles.

So Photos reads either format. The app writes both, because other photo tools differ in which one they read.

## Edit Experiment

The three test photos were then rotated in the Photos app on iPhone. iCloud for Windows did not download the edited copies by itself within 25 minutes. After the local files were freed with `attrib +U -P` and read again, Windows downloaded the edited copies. Photos had saved each one again as a new JPEG, with the rotated image and the Display P3 color profile.

Each edited copy kept these:

- the camera, the date taken, the time zone offset, and `DigitalSourceType`
- the title, the caption, and the keywords, which Photos wrote as XMP `dc:title`, `dc:description`, and `dc:subject`, and the caption also as EXIF `ImageDescription`

Each edited copy lost these:

- every IPTC field. Photos moved their values into the XMP fields.
- the AnalogExif properties

So the keywords that option 3 derives from the film details stay in the file after an edit in Photos, and the AnalogExif properties do not.
