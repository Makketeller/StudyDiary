<img src="src/StudyDiary.App/logo.png" alt="Inse's logo: a small blue bird that is also a notebook" width="112">

# Inse

A free, local-first desktop study diary with spaced-repetition review.
No cloud, no telemetry, no login. Your data is a file on your machine.

Status: early development. Version 0.27.0 is out for Linux and Windows.

## Write what you learn. Still know it in five years.

Inse is a diary for the things you learn. Write an entry, a question with its answer or
just a note, and it comes back for review when it is ready: the next day, then a week later,
then a month, then half a year, the gaps growing each time you remember it. Each review asks you
to recall before it shows you the answer, because recalling is what makes knowledge stay.

It is built for the long haul: years of entries from a degree, a job or a hobby, still there
and still reviewable long after the course has ended.

## No backlog, no guilt

Most spaced-repetition apps count what you owe them. Miss a week and a number turns red, a
streak breaks, and the backlog becomes the reason you stop.

Inse never counts what you haven't done. An entry is *ready*, never *due* or *overdue*.
You review in short sessions of up to ten, *done for now* is always one click away, and
stopping is never held against you. Half of each session goes to what has waited longest, so
nothing is lost in a pile, and nothing is thrown in your face either.

## Your data, for years

Your diary is a folder on your computer: a pair of plain JSON files, readable in any text editor,
with your images and papers beside them as ordinary image files and PDFs. There is no account, nothing to sign into, and nothing in the app's own code connects to a
network.

Every save is written to the side, read back and checked, and only then swapped in, so a crash
or a power cut cannot leave you with a half-written diary. After every save the app keeps a
recovery copy of its own. If a file is ever damaged, by a disk, a sync tool or a hand edit gone
wrong, Inse keeps the damaged files as it found them, tells you plainly what happened, and
offers the newest copy that opens. It never quietly starts you over with an empty diary.

Those copies sit on the same disk as the diary, so choose a second place too, such as a USB stick
or another disk. Inse then keeps backups there by itself, and restoring one brings your
diary back after a lost disk. You can also back up by hand, bring back entries you deleted, and
export everything as plain text files. [FORMAT.md](docs/FORMAT.md) describes every key in the files, so
your diary can be read without the app.

A diary written by every release, from 0.1.0 on, is kept in this repository. From 0.2.0 the
tests check that every one of them still opens.

## Where it's going

The app covers the basics: write, tag, search, edit, delete, review, back up and restore, in any
of sixteen colour themes, and all of it can be used from the keyboard if you like. Free practice goes
through any part of the diary without touching the schedule. Questions and answers are Markdown,
with buttons for headings, lists, links and code, and LaTeX and chemistry notation are drawn as you
type. A panel of symbols writes the formulas for anyone who does not know LaTeX, code is coloured for
its language, and images can be pasted into questions and answers. An optional daily log keeps the
rest of a day, and shows it again beside what you learned that day. Papers are kept with their PDF
and BibTeX, and an entry can say which one it came from. Papers, books and slides open inside the
app, where a click on a paragraph or an equation, or a box around a figure, begins an entry. One
search goes through the entries, the daily log and the text inside the papers. A page
called Look back shows an old day again, from about a year ago or from the last months. A small window opens
from any program, to write something down or keep part of the screen. Parts of a
figure can be hidden, to recall what is under them. A symbol for a
formula can be found by drawing it or asking in words. Molecules are drawn as chemists draw them,
found by name or put together by clicking. Graphs are drawn from a formula, as curves,
maps, vector fields or surfaces that can be turned, and physical constants can be looked up and
written with their units. The daily log can be read back as one text, day after day. Puff, a small bird, keeps you company, and never says
a word about the days you missed. One calm page says whether your diary is backed up, and brings
back what you lost. A quick start of a minute shows a newcomer around in a diary of their own, and Help has the
rest in short chapters. Next comes 1.0, with the promise that what exists is stable.
[ROADMAP.md](docs/ROADMAP.md) has the order and the reasoning.

## Download

Version 0.27.0 is on the [Releases page](https://github.com/Makketeller/StudyDiary/releases): one
file per platform, with nothing to install and no admin rights needed.

**Windows:** download `Inse.exe` and double-click it. The file isn't signed, so Windows
shows "Windows protected your PC" the first time: choose *More info*, then *Run anyway*. A
computer managed by an employer or school may not offer *Run anyway* at all; that is its
owner's policy, and only they can allow it.

**Linux:** any distribution from about 2022 on (Ubuntu 22.04, Debian 12 or Fedora 35), on a 64-bit Intel or
AMD computer. Download `Inse-linux.tar.gz` and double-click it, which puts a file called `Inse` beside it.
Double-click that. If your file manager doesn't start programs, run `./Inse` in a terminal.

The first time, Inse offers to add itself to your app menu, or to the Start menu on Windows. One click does it,
and *Settings* takes it out again. A newer version is a new download: open it once, and the menu follows.

**Inse was called StudyDiary until 0.21.0.** It is the same app, and it finds your diary where it is. The
new name is Swedish for realizing something, and is said "in-seh".

**Quick capture** opens a small window from anywhere, for an entry, a line in the daily log or a
screenshot. Press Ctrl + Alt + N in any program, or click *Quick capture* in the menu. *Change* in that
window takes other keys. The keys work on Windows and on GNOME. Other Linux desktops get a command to add in their
keyboard settings.

Your diary is kept in `%LOCALAPPDATA%\studydiary` on Windows and `~/.local/share/studydiary` on
Linux. Copy that whole folder and you have copied everything. The JSON files alone leave your images
behind.

## Why this exists

I'm a physics PhD student, and before that I was an optical engineer. I built Inse because
I needed it: one place to keep what I learn, and to still know it five years from now. That's
why it's designed for a five-year horizon rather than a demo. I intend to be the user with the
oldest data in it.

This is free-time work, and my PhD comes first. The design documents in this repository,
[DESIGN.md](docs/DESIGN.md), [ARCHITECTURE.md](docs/ARCHITECTURE.md) and [ROADMAP.md](docs/ROADMAP.md), record
every decision and the reasoning behind it, if you want to see how it's thought through.

## How it's built

Since December 2026, Claude writes the code. I decide what gets built, try each version before the
next one starts, and approve what goes in. I haven't read every line.

It didn't start that way. Up to and including 0.1.0 I typed almost all of the code myself, in small
pieces, with Claude as a design partner, because I was also learning C#. I wish this was still the
case, and this page used to say I would never use a coding agent. I wish I could say that I didn't
change my mind, but the time this project took was becoming too much. Unfortunately my PhD has to
come first, and I would rather have a study diary I can use than one I never have time to finish.

What the app promises hasn't changed: no telemetry, no cloud, no login. I used to back the
telemetry promise by saying I had read every line. Now it rests on something you can check for
yourself: the source is public, and nothing in Inse's own code connects to a network. A
link in an entry opens in your own browser, and only when you click it. The dependencies are few
and open source: .NET, Avalonia, Markdig, which reads the Markdown, RaTeX, which draws the formulas,
PDFium, which reads and draws the pages of papers, and Indigo, which works out how a molecule is drawn.
The app you download sends nothing. If you build it from source, the .NET and Avalonia build tools
send their makers anonymous usage data; [ARCHITECTURE.md](docs/ARCHITECTURE.md) says how to turn that
off.

## License

Copyright (C) 2026 Markus Wallin

This program is free software: you can redistribute it and/or modify it
under the terms of the GNU General Public License as published by the
Free Software Foundation, either version 3 of the License, or (at your
option) any later version. See [LICENSE](LICENSE) for the full text.

GPLv3 was chosen deliberately. Anyone may use, study, modify and sell
this software — but anyone who distributes a modified version must
publish their source under the same terms. That makes it impossible to
quietly fork this into something with telemetry, dark patterns or
adware, which is the specific outcome this project exists to avoid.

The files you download also contain the work of others.
[THIRD-PARTY-NOTICES.txt](packaging/THIRD-PARTY-NOTICES.txt) lists it, with the licences.

The example drawings of symbols, [symbol-drawings.txt](src/StudyDiary.App/symbol-drawings.txt) and the
smaller file its tests use, are not under the GPL. They come from
[Detexify](https://github.com/kirel/detexify-data) and
[Hand TeX](https://github.com/VoxelCubes/Hand-TeX) and are under the
[Open Database License](https://opendatacommons.org/licenses/odbl/1-0/).
