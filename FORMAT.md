# File format

> Every file StudyDiary writes, and what each value means, so a diary can be read without the app.
> Describes `schemaVersion` 12. Why it is shaped this way is in DESIGN.md §7.
>
> A test fails when a key exists that this file does not name.

A diary is two UTF-8 text files in JSON, `profile.json` and `payload.json`, and an `attachments/`
folder with its images, all in one folder:

- **Linux:** `~/.local/share/studydiary/profiles/default/`
- **Windows:** `%LOCALAPPDATA%\studydiary\profiles\default\`

Keys are in camelCase. Dates are `2026-12-22`. Moments are a date, a time and the distance from UTC,
`2026-12-22T14:30:05.1234567+01:00`. Ids are GUIDs, such as `3f2a9c1e-5b7d-4e0a-9c1f-2d3e4f5a6b7c`.

## `profile.json`, the header

| Key | Value |
|---|---|
| `schemaVersion` | A whole number, 1 or more: the format both files are in. It goes up with every release that is not only a bug fix. An app refuses a number higher than its own. |
| `id` | The diary's id. It stays when the diary is restored on another computer. |
| `name` | The diary's name, `"Default"` unless changed. |
| `encryption` | Always `"none"`. |

## `payload.json`, everything else

| Key | Value |
|---|---|
| `entries` | A list of entries, below, in no promised order. |
| `dayLogs` | The daily log: a list of posts, below, in no promised order. Always empty before `schemaVersion` 12. |

### An entry

| Key | Value |
|---|---|
| `id` | The entry's id. No two entries share one. |
| `title` | Text, often a question, in markdown like `body`. It may hold line breaks, and may be empty if `body` is not. |
| `body` | Text, often the answer, in markdown (CommonMark), where a single line break is kept as one. Plain text before `schemaVersion` 7. From 8 on, `$…$` within a line and `$$…$$` on lines of its own hold a formula in LaTeX, chemistry as `\ce{…}` (mhchem). Images in it are described below. It may be empty if `title` is not. |
| `createdOn` | The day it was written, by the clock on the wall where it was written. |
| `createdAt` | The moment it was written. |
| `modifiedAt` | The moment its words were last changed, or `null` for never. Missing before `schemaVersion` 2. |
| `tags` | A list of words without `#`. Two that differ only in capitals are the same tag. Missing before `schemaVersion` 3. |
| `reviewState` | Where it stands in the review schedule, below. |
| `reviewHistory` | A list of its reviews, below, oldest first. An answer that was undone is not in it. |

### An image in `title` or `body`

`![phase diagram.png](a3f2c9d1b07e.png)` is an image. In the round brackets is the name of its file in
`attachments/`: twelve random hexadecimal digits, then `.png`, `.jpg`, `.gif`, `.webp` or `.bmp`. In
the square brackets is what the user knows it by, which is only shown. Any other name or address
there is not looked up, and appears as typed. Before `schemaVersion` 11 every image did.

### `reviewState`

| Key | Value |
|---|---|
| `box` | The entry's box, from 1. A pass moves it up one box, to 5 at most, and a fail moves it back to 1. |
| `enteredOn` | The day it entered that box. |

An entry is ready for review once it has been in its box for that box's interval: 1 day, 7 days,
1 month, 6 months and 1 year for boxes 1 to 5. A pass in box 5 leaves it there. The intervals
belong to the app and are not in the file.

### A review in `reviewHistory`

| Key | Value |
|---|---|
| `reviewedOn` | The day of the review. |
| `outcome` | `"Pass"` or `"Fail"`. |
| `boxBefore` | The box the entry was in. |
| `boxAfter` | The box it went to. |
| `isPractice` | `true` for practice outside the schedule, which moves no box. Always `false` before `schemaVersion` 6. |

### A post in `dayLogs`

| Key | Value |
|---|---|
| `id` | The post's id. No two posts share one. |
| `body` | Text, in the same markdown as an entry's, images too. Never empty. |
| `createdOn` | The day the post belongs to. A day can have any number of them. |
| `createdAt` | The moment it was saved, which orders the posts of one day. It can be past midnight, and so on the day after `createdOn`. |
| `modifiedAt` | The moment its words were last changed, or `null` for never. |

## The rest of the folder

| Name | Holds |
|---|---|
| `attachments/` | The images, one file each. A file that no entry or post names is left from one that was deleted or never saved. |
| `recovery/` | The app's own copies of the two files, one folder per copy. Older ones are deleted. |
| `damaged/` | The two files as they were each time the app could not open them. |
| `pre-upgrade/` | The two files as an older version of the app left them. |
| `lock` | Nothing. The app holds it while the diary is open. |

Each folder inside the last three is named for when it was made: `2026-12-22_14-30-05+0100` is the
local time, then the distance from UTC. `_2` at the end is the second one in that second. Folders
from before 0.4.0 lack the distance.

Beside the profile's folder, `pre-restore/default/` holds a backup of every diary that a restore
replaced.

## A backup

An ordinary zip file holding the profile's folder as `profiles/default/`, without `recovery/` and
`lock`. To restore one by hand, close the app, copy `profile.json` and `payload.json` from it
over the two in the diary's folder, and add the files in its `attachments/` to the diary's.

Automatic backups are in `StudyDiary backups/default-3f2a9c1e/` in the folder you chose, where the
last part is the start of the diary's `id`. Each is named for when it was made, like the folders
above.

## `settings.json`

In `studydiary/`, above `profiles/`. It belongs to the computer and is in no backup.

| Key | Value |
|---|---|
| `automaticBackupFolder` | The folder chosen for automatic backups, or `null` for none. |
| `theme` | The name of the theme picked, or `null` for none. |
| `window` | Where the app's window was last, below, or `null`. |

### `window`

| Key | Value |
|---|---|
| `x` | How far the left edge is from the left of the main screen, in pixels. |
| `y` | How far the top edge is from its top. |
| `width` | The width, before the system's scaling. |
| `height` | The height, likewise. |
| `isMaximized` | `true` when it filled the screen. The rest is then where it goes back to. |

## Reading a diary with Python

```python
import json

with open("payload.json", encoding="utf-8") as file:
    diary = json.load(file)

for entry in diary["entries"]:
    print(entry["createdOn"], entry["title"])
```
