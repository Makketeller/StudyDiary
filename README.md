<img src="src/StudyDiary.App/logo.png" alt="Inse's logo: a small blue bird that is also a notebook" width="112">

# Inse

**Write down what you learn. Still know it in five years.**

Inse is a free diary for the things you learn, for Windows and Linux. You write a question and its
answer, and it comes back now and then, until you know it by heart. Everything stays on your own
computer: no account, no cloud, and nobody watching.

**[Download Inse](#download)**

![The diary: a list of questions, and one of them open with its answer, a formula and a graph](docs/images/diary.png)

## How it works

**1. Write.** A question and its answer, or just a note. It takes a minute, and it can be about
anything: Spanish, baking, history, quantum mechanics.

**2. Remember.** The next day Inse asks you the question. You try to recall the answer before you see
it, because that is what makes it stay. If you knew it, it comes back a week later, then after a month,
half a year and a year. If you didn't, it comes back tomorrow.

![A review: a diagram with its labels covered, and a button to reveal them](docs/images/review.png)

**3. Look back.** Write a line about your day too, if you like. Months later you see what you learned
that day, and what else was going on.

![Look back, at night in a dark theme: Puff the bird on a path with a stone for each day, and a snowy day a year ago on a card](docs/images/look-back.png)

## No backlog, no guilt

Most apps of this kind count what you owe them. Miss a week and a number turns red, a streak breaks,
and the backlog becomes the reason you stop.

Inse never counts what you haven't done. An entry is *ready*, never *overdue*. You review a few at a
time, *Done for now* is always one click away, and stopping is never held against you. Puff, the small
blue bird, keeps you company and never says a word about the days you missed.

## When an entry comes back

A new entry is asked the next day. Each time you know it, the wait grows: a week, a month, half a year, a
year. When you don't, it starts again at one day. This is the Leitner system, which people have used with
paper cards since the 1970s.

A review is ten entries, or as many as you choose. Half of them are the ones that have waited longest, the
rest are picked at random, and all are shuffled. After a longer break the first round is only two, because
starting is the hard part.

## What you can put in it

- **Pictures,** with parts of them covered when you are asked, such as the labels on a diagram.
- **Formulas, graphs and molecules.** You don't have to know any codes: pick a symbol from a panel, draw
  it with the mouse, or type a molecule's name.
- **Physical constants,** with their units, and **code** in colour.
- **Papers, books and slides** as PDFs. Read them in Inse, click a paragraph or draw a box around a
  figure, and it becomes an entry that remembers its page.
- **A daily log,** for the rest of the day.
- **A thought from anywhere.** Press Ctrl + Alt + N in any program, and a small window takes it down.

One search goes through all of it, the text inside your PDFs included. There are sixteen colour themes, and
nearly everything works from the keyboard.

![Reading a PDF: a paragraph is marked, and beside the page it is becoming an entry](docs/images/reader.png)

![Writing: the text on the left, and how it will look on the right, with a drawn caffeine molecule](docs/images/write.png)

## Download

Inse is one file. There is nothing to install, and you don't need to be an administrator. It works from any
folder. The first time you open it, it welcomes you and offers to move itself out of your downloads to a folder where it can stay.
*Settings* can move it to another one at any time.

### Windows

1. Download **[Inse.exe](https://github.com/Makketeller/StudyDiary/releases/latest/download/Inse.exe)**
   and double-click it.
2. The first time, Windows shows "Windows protected your PC", because the file isn't signed: a signature
   costs a few hundred dollars a year. Choose *More info*, then *Run anyway*.

A computer managed by an employer or a school may not offer *Run anyway*. That is its owner's choice, and
only they can allow it.

### Linux

1. Download **[Inse-linux.tar.gz](https://github.com/Makketeller/StudyDiary/releases/latest/download/Inse-linux.tar.gz)**
   and double-click it. A file called `Inse` appears beside it.
2. Double-click that. If your file manager doesn't start programs, run `./Inse` in a terminal.

It needs a 64-bit Intel or AMD computer and a distribution from about 2022 on, such as Ubuntu 22.04,
Debian 12 or Fedora 35.

### After that

A quick start of about a minute shows you around, and *Help* has the rest in short chapters. The
question at the top also adds Inse to your Start menu or app menu.

**To update,** download the new file and open it. It asks once whether to take the old one's place. Your diary stays where it is. What is new in each
version is on the [Releases page](https://github.com/Makketeller/StudyDiary/releases).

**Quick capture's keys** work on Windows and on GNOME. On other Linux desktops, Inse gives you a command to add
in the keyboard settings.

**Inse was called StudyDiary until 0.21.0.** It is the same app, and it finds your diary where it is. The new
name is Swedish for realizing something, and is said "in-seh".

## Your diary is yours

Your diary is a folder on your computer, with ordinary files in it: your words as text, your pictures as
pictures and your papers as PDFs. *Your data*, in the menu, shows you where it is.

- **Backups.** Choose a second place, such as a USB stick or another disk, and Inse keeps backups there by
  itself. Do this: without it, a broken disk takes the diary with it.
- **Nothing half-written.** Every save is checked before it replaces the old one, so a crash or a power cut
  can't leave you with half a diary. If a file is ever damaged, Inse says so and offers the newest copy that
  opens. It never quietly starts you over with an empty diary.
- **Easy to leave.** Export everything as plain text files whenever you want. Every key in the files is
  described in [FORMAT.md](docs/FORMAT.md), so your diary can be read without Inse.
- **Made to last.** From 1.0 on it is a [promise](docs/FORMAT.md#the-promise): every new version opens the diaries of
  all versions before it. A diary written by every version, from 0.1.0 on, is kept in this repository, and the tests
  check that each of them still opens.

The folder is `%LOCALAPPDATA%\studydiary` on Windows and `~/.local/share/studydiary` on Linux. Copy
the whole folder and you have copied everything.

## Why this exists

I'm a physics PhD student, and before that I was an optical engineer. I built Inse because
I needed it: one place to keep what I learn, and to still know it five years from now. That's
why it's designed for a five-year horizon rather than a demo. I intend to be the user with the
oldest data in it.

This is free-time work, and my PhD comes first.

## How it's built

I started in July 2026 and worked on it quite a lot. Up to and including 0.1.0, in October, I typed
almost all of the code myself, in small pieces, with Claude as a design partner, because I was also
learning C#. That took [about a hundred hours](docs/hours.tsv), for an app that could save an entry and ask
about it, and not much more. Beside a PhD, it became too much work for too little result.

So since December 2026, Claude writes the code. I wish I still did, and this page used to say I would
never use a coding agent. I wish I could say that I didn't change my mind. Unfortunately my PhD has to come
first, and I would rather have a study diary I can use than one I never have time to finish.

This is how a version is made now:

1. **I decide what it should do.** The plan goes into the [roadmap](docs/ROADMAP.md), and the decisions into the
   [design document](docs/DESIGN.md) with their reasons, so that none is forgotten or made twice.
2. **New screens are usually drawn first.** I say what feels wrong while it is still only a picture.
3. **Claude writes the code, and tests for it.** There are more than 5,000 tests, and all of them run on Linux and
   Windows before anything goes in.
4. **I try it, and say what to change.** When I'm happy with it, I approve it and publish it. I haven't
   read every line.

The app is written in C# and comes in three parts: the rules for when something comes back, the files on
your disk, and what you see on the screen. The first part knows nothing about the other two, so the
screens can be rebuilt without touching when you are asked something. [ARCHITECTURE.md](docs/ARCHITECTURE.md) has the details.

What the app promises hasn't changed: no telemetry, no cloud, no login. I used to back the
telemetry promise by saying I had read every line. Now it rests on something you can check for
yourself: the source is public, and nothing in Inse's own code connects to a network. A
link in an entry opens in your own browser, and only when you click it.

## Does it keep its promises?

Before 1.0, I asked Claude to find out: read the code, run the app, and try to break it. That was in
December 2026, on Linux, with version 0.27.0 and the changes made just after it.

- **It doesn't connect to the internet.** Everything the app asked of the network was recorded while it was
  used, from writing and reviewing to PDFs, backups and quick capture. It never made a connection, or tried
  to. A picture in an entry that points to a website isn't fetched either.
- **A crash doesn't cost you the diary.** The code that saves and restores was stopped 360 times at random
  moments. The diary opened every time, and nothing that had finished saving was missing.
- **A damaged diary is noticed.** 2,100 diaries were damaged on purpose. Each one either still opened as a
  diary or was refused, with the damaged file kept.
- **A file from a stranger stays a file.** Hundreds of broken or harmful PDFs, pictures and backups couldn't
  start a program, or write anywhere outside the diary's folder.

It also found mistakes, and 0.27.1 fixes these. Links with an `&` or a bracket opened the wrong page on
Linux, where a link made for it could also have passed on a setting of your computer when clicked. A backup
with damaged text was restored without a warning. An entry written to do harm could close the app.
Technical warnings went to the Linux system log. And an entry that couldn't be saved, as on a full disk, was
lost: now its words stay on the screen until it can.

Some things to know:

- **The diary isn't encrypted.** Anyone who can use your account on the computer can read it.
- **Windows hasn't been checked this way yet.** The tests run there, but the network and the crashes were
  only tried on Linux.
- **This wasn't an outside audit.** Claude writes the code, and it also did the checking. The source is
  public, so you can check it too.

[STATUS.md](docs/STATUS.md) lists the limits that are known today.

## For developers

Inse is written in C# with .NET 10 and Avalonia. Its other dependencies are few and open source: Markdig
reads the Markdown, RaTeX draws the formulas, PDFium reads and draws the pages of papers, and Indigo works
out how a molecule is drawn. `StudyDiary` is the code's name for the app, and stays.

With the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) installed:

```
dotnet run --project src/StudyDiary.App
dotnet test
```

Run like this, the app keeps a diary of its own in `studydiary-dev`, so it can't touch a real one. The app
you download sends nothing, but the .NET and Avalonia build tools send their makers anonymous usage
data. [ARCHITECTURE.md](docs/ARCHITECTURE.md) says how to turn that off.

| Document | What is in it |
|---|---|
| [DESIGN.md](docs/DESIGN.md) | What the app does and why, with every decision and its reasons |
| [ARCHITECTURE.md](docs/ARCHITECTURE.md) | How the code is put together, and its rules |
| [ROADMAP.md](docs/ROADMAP.md) | What each version brought, and what may come |
| [FORMAT.md](docs/FORMAT.md) | Every file the app writes, key by key |
| [STATUS.md](docs/STATUS.md) | Known limits, and what has not been tried yet |
| [FIELD-NOTES.md](docs/FIELD-NOTES.md) | Notes from using it, not decided yet |
| [hours.tsv](docs/hours.tsv) | The hours that went into 0.1.0, back when I typed it myself |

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
