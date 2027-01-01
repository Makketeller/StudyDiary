# File format

> Every file Inse writes, and what each value means, so a diary can be read without the app.
> Describes `schemaVersion` 31. Why it is shaped this way is in DESIGN.md §7.
>
> A test fails when a key exists that this file does not name.

A diary is two UTF-8 text files in JSON, `profile.json` and `payload.json`, an `attachments/`
folder with its images and a `papers/` folder with its PDFs, all in one folder:

- **Linux:** `~/.local/share/studydiary/profiles/default/`
- **Windows:** `%LOCALAPPDATA%\studydiary\profiles\default\`

Keys are in camelCase. Dates are `2026-12-22`. Moments are a date, a time and the distance from UTC,
`2026-12-22T14:30:05.1234567+01:00`. Ids are GUIDs, such as `3f2a9c1e-5b7d-4e0a-9c1f-2d3e4f5a6b7c`.

## The promise

From 1.0.0 on, and for as long as there are new versions of Inse:

- **Every new version opens a diary written by any released version before it,** 0.1.0 included, with everything in it.
- **Before it changes an older diary, it keeps a copy of it** as it was, in `pre-upgrade/` in the diary's folder, and never
  deletes that copy.
- **This file describes every key,** so the diary can be read without Inse.

The other way round is not promised: an older version refuses a diary that a newer one has saved, and leaves it as
it is. The tests open a diary written by each release that raised `schemaVersion`, and a release waits until they pass.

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
| `papers` | A list of papers, below, in no promised order. Missing before `schemaVersion` 13. |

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
| `source` | The paper it came from, below, or `null` for none. Missing before `schemaVersion` 13. |
| `reviewState` | Where it stands in the review schedule, below. |
| `reviewHistory` | A list of its reviews, below, oldest first. An answer that was undone is not in it. |

### An image in `title` or `body`

`![phase diagram.png](a3f2c9d1b07e.png)` is an image. In the round brackets is the name of its file in
`attachments/`: twelve random hexadecimal digits, then `.png`, `.jpg`, `.gif`, `.webp` or `.bmp`. In
the square brackets is what the user knows it by, which is only shown. Any other name or address
there is not looked up, and appears as typed. Before `schemaVersion` 11 every image did.

`![phase diagram.png](a3f2c9d1b07e.png "hidden: 12.5 30 20 8, 40 50 10 5")` is an image with two parts
that review covers until the answer shows. Each is left, top, width and height, in percent of the
image's width and height, counted from its top left corner. From `schemaVersion` 18 on; before that,
and with any other words there, the quotes held a caption the app does not show.

### A drawn molecule in `title` or `body`

`![Toluene](smiles:Cc1ccccc1)` is a molecule, drawn from its SMILES code. The code is what follows
`smiles:` up to the round bracket that closes, and each backslash in it is written twice, as markdown
needs it. In the square brackets is its name, or its formula when the app knows none, which review
never shows. SMILES is an open standard (opensmiles.org), so any chemistry program can draw the code
again. From `schemaVersion` 23 on; before that, it appeared as typed.

### A graph in `title` or `body`

`![Graph of sin(x)/x](<graph:y=sin(x)/x;from=-15;to=15;across=x (rad)>)` is a graph, drawn from its
formula. The pointed brackets are markdown's own, for an address with spaces in it. After `graph:` come
parts with a semicolon between them:

| Part | Value |
|---|---|
| `kind` | `polar`, `path`, `map`, `surface` or `vectors`. Left out for a curve. |
| the formulas | Which ones there are depends on the kind, in the table below. |
| `from`, `to` | The part of x that is shown, or of θ or t. Numbers, which may be written as `2π`. |
| `yfrom`, `yto` | The part of y that is shown, for a map, a surface and vectors. |
| `with` | The number a letter in the formulas stands for, as in `with=a=2.5`. One part for each letter. A letter without one is 1. |
| `across`, `up` | The names on the axes, x and y. Left out when there is none. |
| `third` | The name of the height of a surface, or of what the colours of a map or of vectors mean. |
| `log` | `across` or `up`: that axis of a curve is logarithmic. Two parts when both are. |
| `contours` | `no` for a map without contour lines. |
| `turn`, `tilt` | How far a surface is turned, and how far it is seen from above, in whole degrees. 36 and 32 when left out. |

| `kind` | Formulas | Shown when nothing says it |
|---|---|---|
| left out | `y` of x. Up to three, each a curve. | x from −10 to 10 |
| `polar` | `r` of θ, which may also be written t. Up to three. | θ from 0 to 2π |
| `path` | `x` and `y` of t, one of each. | t from 0 to 2π |
| `map`, `surface` | `z` of x and y. | both from −5 to 5 |
| `vectors` | `u` and `v` of x and y: how far each vector goes across and up. | both from −2 to 2 |

In a part, `%` and what would end it or mean something in markdown, such as `;`, `<` and `\`, is written as
in a web address: `%3B` is a semicolon. In the square brackets is what it is a graph of, which review never
shows. From `schemaVersion` 24 on; before that, it appeared as typed. Only `y`, `from`, `to`, `across` and `up`
existed then, and the rest is from `schemaVersion` 25 on.

A physical constant has no form of its own. It is a formula, such as
`$c = 2.998\times 10^{8}\,\mathrm{m\,s^{-1}}$`.

### `source`

| Key | Value |
|---|---|
| `paperId` | The id of the paper in `papers`, or `null` once that paper is deleted. |
| `paperName` | What the deleted paper was called, or `null` while it is in `papers`. |
| `page` | The page, counted from 1 as a PDF viewer does, or `null` for the whole paper. |
| `isAnswer` | `true` for the entry that answers what the paper showed, and whether you believe it. |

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

### A paper in `papers`

| Key | Value |
|---|---|
| `id` | The paper's id. No two papers share one. |
| `title` | Its title. It may hold formulas, as an entry's does. Never empty. |
| `bibtex` | Its BibTeX as it was pasted, or `null` for none. Authors, year and journal are only in here. |
| `pdf` | Its PDF, below, or `null` for none. |
| `addedAt` | The moment it was added. |

### `pdf`

| Key | Value |
|---|---|
| `file` | The name of its file in `papers/`: twelve random hexadecimal digits, then `.pdf`. |
| `label` | What the file was called when it was added, which is only shown. |

## The rest of the folder

| Name | Holds |
|---|---|
| `attachments/` | The images, one file each. A file that no entry or post names is left from one that was deleted or never saved. |
| `papers/` | The PDFs, one file each. One that no paper names is left from one that was deleted or given another PDF. |
| `recovery/` | The app's own copies of the two files, one folder per copy. Older ones are deleted. |
| `damaged/` | The two files as they were each time the app could not open them. |
| `pre-upgrade/` | The two files as an older version of the app left them. |
| `captured/` | What quick capture has written and the diary has not taken in yet, below. |
| `lock` | Nothing. The app holds it while the diary is open. |

Each folder inside `recovery/`, `damaged/` and `pre-upgrade/` is named for when it was made: `2026-12-22_14-30-05+0100` is the
local time, then the distance from UTC. `_2` at the end is the second one in that second. Folders
from before 0.4.0 lack the distance.

Beside the profile's folder, `pre-restore/default/` holds a backup of every diary that a restore
replaced.

### A thought in `captured/`

Each is a file named for its `id`, ending in `.json`. The app makes an entry of it, in box 1, or a post in
the daily log, and deletes the file. New in `schemaVersion` 17.

| Key | Value |
|---|---|
| `id` | The id its entry or its post gets. |
| `isLogPost` | `true` for a post in the daily log, which has no title and no tags. |
| `title` | The question or title. Empty for none. |
| `tags` | The tags, as an entry has them. |
| `body` | Its text, in the same markdown as an entry's. An entry has a title or a body, and a post a body. |
| `createdOn` | The day it was written. |
| `createdAt` | The moment it was written. |

`unfinished.json` beside them holds the words a capture window was closed on without saving, for the next
one to begin with.

| Key | Value |
|---|---|
| `title` | The question or title. |
| `tagsTyped` | The tags as they were typed, on one line. |
| `body` | The text of the entry. |
| `logBody` | The text of the post in the daily log. |

## A backup

An ordinary zip file holding the profile's folder as `profiles/default/`, without `recovery/`,
`captured/` and `lock`. To restore one by hand, close the app, copy `profile.json` and `payload.json` from it
over the two in the diary's folder, and add the files in its `attachments/` and `papers/` to the diary's.

Automatic backups are in `Inse backups/default-3f2a9c1e/` in the folder you chose, where the
last part is the start of the diary's `id`. The folder is called `StudyDiary backups` if they began
before 0.21.0, when the app had that name. Each is named for when it was made, like the folders
above. They hold no papers. Those are in the `papers/` folder beside them, each once, so copy that
one too. `a3f2c9d1b07e_2.pdf` there is the same paper after another program changed it: use the
highest number, and leave the number out of the name in the diary's folder. The backups in
`pre-restore/` hold no papers either, since a restore leaves them where they are.

## `settings.json`

In `studydiary/`, above `profiles/`. It belongs to the computer and is in no backup.

| Key | Value |
|---|---|
| `automaticBackupFolder` | The folder chosen for automatic backups, or `null` for none. |
| `theme` | The name of the theme picked, or `null` for none. |
| `showsPuff` | `false` when the bird is turned off. Without the key it shows. |
| `puffsClothes` | What the bird wears, below, or `null`. |
| `puffDances` | `false` when the bird does not dance at the end of a review. Without the key it does. |
| `throwsConfetti` | `false` when it dances without confetti. Without the key there is some. |
| `sessionSize` | How many entries a review has at a time: 5, 10, 20 or 30. Without the key, or with another number, 10. |
| `recoveryCopiesKept` | How many of the newest copies in `recovery/` are kept. Never fewer than 25, whatever it says. |
| `hasSetCaptureKeys` | `true` once the app has given quick capture its keys, so that it does not do it again. |
| `hasAnsweredAppMenuOffer` | `true` once you said yes or no to having Inse in the app menu, so that it does not ask again. |
| `programFolder` | The folder chosen for Inse's own file, or `null` for the standard one. |
| `versionLastPlaced` | The newest version of Inse that was in its folder or has asked to go there, such as `"1.1.0"`, since each asks once. Or `null`. |
| `hasBeenWelcomed` | `true` once the first start's question has had an answer, so that it is not asked again. |
| `showsTips` | `false` when tips are turned off. Without the key they show. |
| `seenTips` | The names of the tips that have shown, such as `"symbols"`, since each shows once. Or `null`. |
| `guideSteps` | The chapters of the full guide that were begun and left, each with the step it was left at, from 0: `"science": 3`. Or `null`. |
| `finishedChapters` | The names of the chapters read to the end. Or `null`. |
| `window` | Where the app's window was last, below, or `null`. |
| `readingPlaces` | Where each paper was left in the reader, by the paper's `id`, below, or `null`. |
| `zooms` | How large each text is shown, in percent, from 50 to 300: `"page"` where an entry is read, and `"question"`, `"answer"` and `"preview"` where one is written. A text that is not there is at 100. Or `null`. |
| `shownDays` | The old days "Look back" has shown, each with the day it was last shown on: `"2025-12-22": "2026-12-23"`. Or `null`. |

### `puffsClothes`

| Key | Value |
|---|---|
| `outfit` | The name of the outfit picked, such as `"wizard"`. `"none"`, `null` or a name the app doesn't know is the bird as it is. |
| `pickedOn` | The day it was picked, `"2026-12-31"`, or `null`. One picked during a holiday is worn through it. |
| `birthday` | The bird's birthday, month and day: `"03-14"`. Or `null` for none. |
| `dressesForTheDay` | `false` when it wears only what is picked. Otherwise it dresses for holidays and its birthday by itself. |

### `window`

| Key | Value |
|---|---|
| `x` | How far the left edge is from the left of the main screen, in pixels. |
| `y` | How far the top edge is from its top. |
| `width` | The width, before the system's scaling. |
| `height` | The height, likewise. |
| `isMaximized` | `true` when it filled the screen. The rest is then where it goes back to. |

### One of `readingPlaces`

| Key | Value |
|---|---|
| `page` | The page being read, from 1. |
| `down` | Where on it the window began, as a part of the page's height. Less than 0 when it began above the page. |
| `zoom` | 1 for the size on paper, or `null` to fill the width. |

## The text of papers

`studydiary/paper-text/default/` holds the words inside the PDFs, for the search. It is not part of the
diary and in no backup: the app makes it again when it is gone, so it can be deleted. Each PDF has one
file, named after it: `a3f2c9d1b07e.pdf.json`.

| Key | Value |
|---|---|
| `version` | Which way of reading a page made it. |
| `pdfBytes` | The size of the PDF then. Another size now means that the PDF changed. |
| `pages` | The text of each page, from the first. |

## Reading a diary with Python

```python
import json

with open("payload.json", encoding="utf-8") as file:
    diary = json.load(file)

for entry in diary["entries"]:
    print(entry["createdOn"], entry["title"])
```
