# Status

> What the code can't say: known defects and limits, what has not been tried, and what comes next.
> What each version brought is on the Releases page and in ROADMAP.md. The rules are in DESIGN.md, and
> how they are built is in ARCHITECTURE.md.

**Last updated:** 2027-01-01 · **Version:** 1.2.0 released, 1.3.0 and 1.4.0 in review.

## Known defects in committed code

None known.

## Known limits

**A shrinking ladder throws on entries above the new cap.** `IntervalForBox`
rejects the out-of-range box, so `IsReady` throws rather than returning false.
`Advance` does not: pass clamps to `MaxBox` and fail returns 1, so an out-of-range
state is quietly repaired by reviewing it and only trips on readiness. Nothing
handles this and nothing needs to yet — no ladder is user-editable and none has
shrunk. Related to DESIGN §12's open question on ladder changes; record the answer
there, not here.

**Two copies of the app on two computers do not see each other's lock.** The lock covers one
computer. A diary folder inside a synced folder is still two apps writing one file; only the
backup folder belongs there.

**A crash between a save and its recovery copy is reported as an outside change,** once, at the next
start. The diary is right; the message says how to check.

**A review answer, a tag or a deletion that can't be saved for an outside reason meets the last-resort
message** (DESIGN §7). Everything it says stays true, since the file is unchanged, but its details are
labelled for a bug report. Separate wording is deferred (DESIGN §11). Words being written stay on the
screen instead.

**A picture or PDF that was damaged inside a backup is restored as it is,** without a word. Damaged text is
noticed, and that backup is refused.

**Another program's change to the diary's files is written over** by the next save, if it was made while
Inse was open.

**A diary is not encrypted.** Whoever can use the computer's account can read it.

**A PDF can be made so that a page takes forever to draw.** That page stays white. The rest of the app goes on.

**A selection stays within one part of an entry.** It reaches across paragraphs, but not from a
paragraph into a list, a heading or a code block. *Edit* and Ctrl+A select everything.

**A formula on lines of its own cannot be selected.** Its LaTeX is reached with *Edit*.

**A formula within a line is never folded.** One wider than the page is drawn smaller; a long one
belongs on lines of its own, where it scrolls.

**A title cut short in the list does not always end in "…".** Avalonia 12.1.0 leaves it
out when the second line is clearly shorter than the first (`TextLayout`, its source).

**The symbol panel guesses at a lone `$`.** One that begins no formula yet, and is not an amount of money,
is taken for the start of one, so after `$HOME` a symbol comes without dollar signs of its own.

**Coloured code knows words and not grammar.** In an f-string, the code between the braces is coloured
as part of the string. In JavaScript, a `/regular expression/` with a quote in it colours the rest of
its line as a string.

**A copied image is a PNG called "Pasted image",** since the clipboard has no name for it. The words in
the square brackets can be changed by hand.

**An animated GIF shows its first picture only.**

**Three things need the mouse:** picking a part of a paragraph in a paper, opening a link inside a PDF, and
drawing a symbol to find it. The whole paragraph and a box around anything can be taken with the keys, and a symbol
has a name.

**An image whose name stands elsewhere in the text,** as `![label][1]`, has its parts hidden by hand too.

**A deleted log post comes back only with a whole copy.** "Your data" looks for deleted entries, not
for posts.

**A deleted paper comes back only with a whole copy,** or with a deleted entry that came from it.

**A paper's title shows its LaTeX where a source is named or chosen,** which takes plain words only.

**A passage chosen by dragging stays on one page.** Only a click follows a paragraph to the next.

**What is an equation is a guess from the letters,** since a PDF does not say. One with many words in it is
picked as text, and numbers in a table or a figure can be picked as an equation. A box works for all of them.

**A formula within a sentence is a guess too.** Powers, indices and roots are written with signs of their
own, but a fraction or an index in an index comes out flat, as "vF". *Picture* keeps it as it is set.

**A paper saved with Firefox's "Save to PDF" can miss an "ff" or "fi" here and there.** Such a file has
hidden signs in their place, and the letters are put back from the words around them, which are English. A
word that gives no hint keeps its sign. An entry made before this keeps the text it has.

**Counted rows in a table can lose their numbers,** when ten or more stand under each other like a
manuscript's line numbers.

**Old PDFs whose fonts have no names can give a wrong sign outside words,** such as a quotation mark or a
Greek letter. "ff" and "fi" within a word are put back.

**A paper locked with a password is not searched inside,** since the password is kept nowhere. The search
names it.

**A formula is searched as it was typed,** in LaTeX. The search draws it, unless the word was found in it.
Inside papers formulas are scattered signs.

**The address of a link is not searched,** only its words. The filter over the list finds it.

**A captured thought shows in an open diary once its window is used,** not while it only stands beside
another one.

**Quick capture's shortcut is set by hand on Linux desktops not built on GNOME,** such as KDE. Its
window gives the command.

**Choosing quick capture's keys in a second diary moves the shortcut there.** There is one for all the copies
of the app that a user has.

**The app menu follows the copy that was started last.** Trying another copy of the app once, with the same
diary, makes the menu open that one until the usual one is started again.

**The app can't be moved by itself with `XDG_DATA_HOME` set to an unusual folder.** It takes such a copy for one that
someone is trying out.

**A Linux download leaves its `.tar.gz` behind** when the app moves out of the downloads. It only deletes its own file.

**Zoom does not reach the daily log's page or its book.** Only the sheet that a post can be written on has it. The book grows
with the window.

**A picture on a page of the log's book is at most two thirds of the page high.** Its day on the log's page shows it whole.

## Not tried yet

- **The screenshot button in New entry on Windows.** Quick capture's was seen there, and it is the same code with
  the large window going out of the way. In GNOME it is tried.
- **An icon that someone pinned to the taskbar or the dock,** after the app has moved. It may have to be pinned again.
- **The log's book on Windows:** how smoothly its pages turn there, and whether a touchpad turns one at a time.
- **Memory lane with "Animation effects" turned off in Windows' settings,** where Puff should be on the next stone at
  once. The rest of memory lane was seen on Windows on 2026-12-26.
- **Backups to a USB stick on Windows,** and what happens when it is taken out. The rest of the published
  Windows file, 0.27.1, was gone through by hand on 2026-12-26. Backups to a folder on the desktop worked.
- **Formulas on a Windows without Visual C++ installed.** The release builds their library so that it needs
  nothing, and checks that, but no such computer has opened it.
- **1.3.0 on Windows:** Puff's outfits and birthday in the settings, and the dances at the end of a review, which should
  stand still when "Animation effects" is off. They were seen on Linux only.
- **The Linux download on KDE.** It is tried in GNOME 46.
- **How long the guides take someone who has never seen the app.** That is the *Done when* of 0.27.0 (ROADMAP).
- **A computer whose owner blocks unsigned downloads.** The .NET SDK and `dotnet run -c Release` may be a way
  around it. ARCHITECTURE §3 rejects code signing on cost, and such a computer is the case that would reopen it.

## Next

- 1.3.0 and 1.4.0, which ROADMAP describes. They came out of the first days of using 1.0.0.
- Using it every day. What turns out to be wrong or annoying is mended in between.
- Splitting `JsonEntryStoreShould`, about 1000 lines, by topic. Worth doing, and nothing waits for it.
