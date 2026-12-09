# iCloud Sync Experiment

## Question

Does iCloud for Windows upload changes that the app makes to files in the iCloud Photos folder? The product spec needs the answer for two MVP features: editing the metadata of photos that are already in iCloud, and removing duplicates.

## Result

iCloud for Windows uploads new files and ignores every other change. It does not upload an edit, a deletion, or a file that replaces another file with the same name. The test waited overnight, so the result does not depend on timing.

So the app cannot edit or remove photos that are already in iCloud by changing the files in the iCloud Photos folder. The app can still fix files before they are uploaded, because iCloud keeps the metadata of a new file.

## Setup

- Windows 10 Pro 22H2, iCloud for Windows 15.11.50.0 from the Microsoft Store.
- The iCloud Photos folder is on a local NTFS drive. iCloud for Windows uses the Windows Cloud Files API, so most files in the folder are online-only placeholders. A placeholder has the `Offline` and `RecallOnDataAccess` attributes, and reading it makes iCloud download it.
- Three synthetic test photos, each a solid color with a text label. ExifTool wrote their metadata.

| File | Date taken | Camera | Location | Image data |
|---|---|---|---|---|
| `ICO_TEST_A.JPG` | Dec 1 2026 12:00 PM, UTC-08:00 | TestCam Original | City 1 | A |
| `ICO_TEST_B.JPG` | Dec 1 2026 12:00 PM, UTC-08:00 | TestCam Original | City 1 | B |
| `ICO_TEST_B_COPY.JPG` | Dec 1 2026 12:05 PM, UTC-08:00 | TestCam Copy | City 1 | B |

The Photos app on iPhone was the reference for what iCloud holds.

## Tests

### New Files

PowerShell copied the three files into the `Photos` subfolder. Within 20 seconds, Windows listed each file as "Available on this device", which means that iCloud was tracking it.

All three photos appeared on the iPhone. Each one showed the date, the camera, and the location from its file. iCloud kept `ICO_TEST_B.JPG` and `ICO_TEST_B_COPY.JPG` as two separate photos, even though their image data is identical.

### Edit in Place

PowerShell overwrote `ICO_TEST_A.JPG` with an edited copy. The edited copy had the same image data and new metadata: Dec 3 2026 9:00 AM UTC-05:00, the camera "EditedCam Edited", and a location in City 2.

- No new file appeared, and Windows still listed the file as "Available on this device".
- After 2 minutes, `attrib +U -P` asked iCloud to free up space for the file. iCloud turned the file back into a placeholder within 15 seconds. The Cloud Files API frees up space only for a file that is in sync, so iCloud still had the file marked as in sync after the edit.
- Reading the file again downloaded the original bytes, with the original metadata. Freeing up space had discarded the edit with no warning.
- The iPhone showed the original metadata.

### Replace with a New File

This test wrote the edited copy under a temporary name, deleted `ICO_TEST_A.JPG`, and renamed the new file to `ICO_TEST_A.JPG`. ExifTool writes an edit the same way by default.

The next day the iPhone still showed one TEST A photo, with the original metadata. iCloud did not upload the new file, and it did not delete the old photo. The local file still had the edited bytes, so a later request to free up space would discard them too.

### Delete

PowerShell deleted `ICO_TEST_B_COPY.JPG`. The photo stayed on the iPhone and did not appear in Recently Deleted. The file disappeared from the folder, so the folder and the library no longer matched.

### Restore a Deleted File

PowerShell copied the original `ICO_TEST_B_COPY.JPG` back into the folder. iCloud did not upload it as a second photo, and the iPhone still showed two TEST B photos.

After iCloud for Windows restarted, the folder held both `ICO_TEST_B_COPY.JPG`, which was the local file, and `ICO_TEST_B_COPY(1).JPG`, which was an online-only placeholder for the photo in iCloud. The two files were byte-for-byte identical.

## Implications

- The app must not write to files in the iCloud Photos folder. iCloud ignores the change, and it can later discard the change when it frees up space, so the folder would show values that the library does not have.
- Fixing metadata works before upload. iCloud keeps the date, the camera, and the location of a new file.
- To fix a photo that is already in iCloud, the user would have to upload a fixed copy under a new name and delete the original in the Photos app.
- Deleting a file in the folder does not remove a duplicate from iCloud. The app can find duplicates, but the user has to delete them in the Photos app.
- A file named like `IMG_1234(1).JPG` can appear when a local file has the same name as a photo in iCloud. Such a file may show a single iCloud photo twice, so the app cannot treat each file in the folder as a separate photo in iCloud.
- Reading a placeholder downloads it. The app should read metadata without downloading every photo where it can, and it should expect each read to be slow.

## Limits

- The test photos were uploaded from Windows. Photos that were uploaded from an iPhone may behave differently, but nothing in the results suggests that.
- Only JPEG files were tested.
- Each test used one way of writing the file. Other ways, such as writing through the Cloud Files API, were not tested.
