**Last updated:** 2026-12-25 · **Version:** 0.25.0 released, 0.26.0 and 0.27.0 built · **Tests:** 5358 green · **Repo:** 902 commits, public, GPLv3.

## Does not exist yet

- Everything after the guides (0.27.0) in ROADMAP.
- The golden profiles of 0.25.0 to 0.27.0. They need nothing special: no key of the diary's files changed.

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

**A save that fails for an outside reason meets the last-resort message** (DESIGN §7, decided
for 0.1.0). Everything it says stays true, since the file is unchanged, but its details are
labelled for a bug report. Separate wording is deferred (DESIGN §11).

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

## Decided this session

**0.27.0** (2026-12-25, built on 0.26.0 and released after it) guides newcomers. The rules are in DESIGN §10, and how it is
built is in ARCHITECTURE §6:

- **A quick start, eight chapters, seven tips and Help,** all over the real app. The first start of an empty diary offers them.
- **Help lists every keyboard shortcut** in one table, `ShortcutGroup.All`. The views give the shortcuts their work, so
  one that is added or changed there has to be written there too. A test checks those that are in `DiaryKeys`.
- **A guide holds back what it does not ask for,** with a veil over the diary and a look at each key. The first plan was
  that nothing is blocked, but then it was too easy to press around and lose the guide.
- **No new dependency.**
- **`schemaVersion` is 27.** No key of the diary's files changed. `settings.json` has five new ones.
- **Not measured yet:** how long the guides take someone who has never seen the app. That test is ROADMAP's *Done when*.
- **Tried on Linux:** every chapter, the tips and Help, in light and dark themes and in the smallest window. On
  Windows only the tests have run.

**0.26.0** (2026-12-25, built on 0.25.0 and released after it) adds the last settings and runs the day from the
keyboard. The rules are in DESIGN §4, §7 and §10, and how it is built is in ARCHITECTURE §5 and §6:

- **Two settings:** how many entries a review holds, and how many recovery copies are kept, never under 25.
- **The ladder is not a setting,** settled on drawings.
- **Every button can be reached from the keyboard,** after MB had tried it and still needed the mouse to choose how to
  practise. The arrow keys go between the menu, the list and the page, and choose. Each window was tried without
  the mouse.
- **Every key is on its button's tooltip,** and Ctrl+N, Ctrl+F and Ctrl+S mean what they mean elsewhere.
- **Enter opens a paper from the list,** and Ctrl+W closes it. Esc does not, since words begun beside it would go out of sight.
- **An entry saved beside a paper without a question is no longer said to come back.**
- **`schemaVersion` is 26.** No key of the diary's files changed. `settings.json` has two new ones.
- **Tried on Linux** with an empty diary, an example diary and in the smallest window. On Windows only the tests
  have run.

**0.25.0** (2026-12-25, built on 0.24.0 and released after 0.24.1) draws five more kinds of graph: polar, path, 2D
map, 3D surface and vectors. The rules are in DESIGN §9, and how it is built is in ARCHITECTURE §6:

- **All six kinds are in one window,** settled on mockups, with sliders for letters and logarithmic axes.
- **No new dependency.** The app draws the surfaces itself, quickly enough to turn them.
- **Measured points, error bars and fits are left out.** MATLAB and the like do them better.
- **`schemaVersion` is 25.** The new graphs stand in an entry's text like the old ones, whose text is unchanged.
- **Tried on Linux** in a light and a dark theme, in review and in the smallest window. On Windows only the tests
  have run.

**0.24.1** (2026-12-25, built on 0.24.0 and released after it) mends the text that is picked from a paper. The rules
are in DESIGN §9, and how it is built is in ARCHITECTURE:

- **"ff" and "fi" are put back in a paper that Firefox saved,** which has hidden signs in their place. It was a
  known defect since 0.14.0, and is seen to work on the computer where it failed.
- **A power, an index and a root within a sentence keep their meaning,** as "√(|q|² + m²)". The searched text
  still says "m2".
- **A tall root no longer cuts its paragraph,** so all of it is picked and marked.
- **Nothing in the diary's files changed,** so 0.24.0 opens a diary that 0.24.1 has saved.
- **The published Linux file is tried on screen,** with a paper that Firefox saved. On Windows only the tests have run.

**0.24.0** (2026-12-24, built on 0.23.0 and released after it) draws graphs, looks up physical constants and puts
the toolbar in groups. The rules are in DESIGN §9, and how it is built is in ARCHITECTURE §6:

- **The toolbar has everything one click away,** settled on mockups, with graphs and constants before molecules.
- **No new dependency.** The app reads the formulas and draws the curves itself. The constants are CODATA's of 2022.
- **`schemaVersion` is 24.** A graph stands in an entry's text, and an older version shows it as typed. A constant
  is an ordinary formula, which older versions show too.
- **The published Linux file is tried on screen:** it opens diaries from 0.1.0, 0.11.0 and 0.23.0, copies them
  first, and puts a graph and a constant in an answer. On Windows only the tests have run.

**0.23.0** (2026-12-24, built on 0.22.0 and released after it) draws molecules. The rules are in DESIGN §9, and
how it is built is in ARCHITECTURE §6:

- **By name, by clicking or by code,** all without the network. Clicking was settled on mockups: the molecule
  first, then what to add.
- **One new dependency, Indigo,** of which only the main library goes into the app.
- **`schemaVersion` is 23.** A molecule stands in an entry's text, and an older version shows it as typed.
- **The published Linux file is tried on screen:** it opens a diary from 0.22.0, copies it first, and puts a
  molecule in a question and an answer. On Windows only the tests have run.

**0.22.0** (2026-12-24, built on 0.18.0 and released after 0.21.0) sorts "Your data". The rules are in DESIGN
§7, and how it is built is in ARCHITECTURE §6:

- **One thing at a time,** settled on mockups: how the backups are doing, and four lines that each open alone.
- **Deleted entries are found in every copy at once,** each offered from the newest that holds it.
- **Nothing it could do is gone.** Folders that hold nothing are no longer listed.
- **`schemaVersion` is 22** with no key changed, since every minor raises it.
- **The published Linux file is tried on screen:** it opens a diary from 0.21.0, copies it first, and brings
  back a deleted entry. On Windows only the tests have run.

**0.21.0** (2026-12-24) is Inse: the name, the logo and Puff, the bird. The rules are in DESIGN §10, and how it is
built is in ARCHITECTURE §3 and §6:

- **The data folder and the code keep their names,** so no diary moves.
- **The light themes come first and Sage is the standard.** A diary where none was ever picked changes to it.
- **The bird can't tell a Pass from a Fail,** and is not there while a question is.
- **The Linux download is a `.tar.gz`,** and the app makes its own menu entry when asked to.
- **`schemaVersion` is 21** with no key of the diary changed. `settings.json` has two new ones.
- **The name may still change** (ROADMAP). In the side menu it is an outline, which a search for it does not find.
- **The published Linux file is tried on screen,** with diaries from 0.1.1 and 0.20.0, and the menu entry in
  GNOME 46 before that. On Windows only the tests have run. The Linux download is not tried on KDE.

**0.20.0** (2026-12-24, built on 0.16.0 and released after 0.19.0) reads back through the daily log as one
text. The rules are in DESIGN §8, and how it is built is in ARCHITECTURE §6:

- **A way of showing the log's page,** not another place in the navigation.
- **The days run from the chosen one towards now,** with each day's entries under it.
- **`schemaVersion` is 20** with no key changed, since every minor raises it.
- **The published Linux file is tried on screen.** On Windows only the tests have run.

**0.19.0** (2026-12-24, built on 0.18.0 and released after it) finds symbols by drawing or by asking in words.
The rules are in DESIGN §9, and how it is built is in ARCHITECTURE §6:

- **No model and no new package.** A drawing is compared with example drawings, which are in a file of their
  own under the ODbL.
- **Six suggestions and not eight,** so that the line under them, which leads to the search, is seen. The right
  symbol is among them for 96 of 100 drawings, against 97.
- **The panel holds about all that RaTeX can draw,** chemistry included, and opens with the everyday symbols.
- **`schemaVersion` is 19,** 18 being for the release before it.
- **The published Linux file is tried on screen.** On Windows only the tests have run.

**0.18.0** (2026-12-24, built on 0.17.0 and released after it) hides parts of a figure in review. The rules are in DESIGN §9, and how it is built is in ARCHITECTURE §6:

- **It does not need cloze or explicit review shapes,** which ROADMAP had it wait for. What is hidden is
  written in the entry's text.
- **One entry, one ladder** (DESIGN §2) holds as it was written.
- **A figure with parts hidden is a question by itself,** also from a paper. Only a figure
  in the question offers to hide parts, since MB found it unclear which box it belonged in.
- **`schemaVersion` is 18,** 17 being for the release before it.
- **Tried on screen on Linux.** On Windows only the tests have run.

**0.17.0** (2026-12-24, built on 0.16.0 and released after it) adds quick capture. The rules are in DESIGN §2, §9 and §10, and how it
is built is in ARCHITECTURE §5 and §6:

- **It works from the first start,** since "turning on" made no sense to its first user. The app writes the
  shortcut into the system, which starts it with `--capture`. The app listens for no keys.
- **The menu opens it too,** and the window has a button that takes a screenshot.
- **Two tabs, *Entry* and *Daily log*.** The first has a question, tags and an answer. One box alone, tried first,
  gave entries that review could not ask well.
- **An entry without a question is kept and not asked,** in review or free practice, until it has one. It keeps its
  box, the scheduler knows nothing of it, and the filter finds these entries.
- **The menu is in three groups,** with *New entry* as the one coloured button on top.
- **A thought is a file in `captured/`** until the diary makes an entry or a post of it, so the window never
  needs the lock.
- **No inbox and no mark:** what is saved is an ordinary entry or post.
- **`schemaVersion` is 17,** 16 being for the release before it.
- **Tried in a whole GNOME desktop,** version 46: the keys pressed in another program, where the window gets
  the keyboard at once, a screenshot taken there, and back in that program after saving. On Windows only
  the tests have run, and they press no keys and mark no part of a screen.

**0.16.0** (2026-12-23, built on 0.15.0 and released after it) adds "Look back", a page that shows an old
day. It was planned for after 1.0 and moved forward. The rules are in DESIGN §5, and how it is built is in
ARCHITECTURE §6:

- **One page, settled on mockups,** always in the navigation and never with a badge.
- **"Still known" is a pass after a month or longer.**
- **It opens on a day not shown in the last half year,** so it needs no daily visit.
- **Which days were shown is kept in `settings.json`,** on this computer only.
- **`schemaVersion` is 16** with no key changed, since every minor raises it.
- **Tried on Linux,** in every theme. On Windows only the tests have run.

**0.15.0** (2026-12-23, built on 0.14.0 and released after it) adds the search over everything. The rules
are in DESIGN §4 and §9, and how it is built is in ARCHITECTURE §6:

- **No index.** Everything is read at each search, in under 0.2 seconds for 300 papers, or half a
  second when nothing is found.
- **The text of papers is kept in `paper-text/`,** outside the diary and its backups.
- **A slip in spelling is forgiven from five letters on,** also in a word not finished yet, and comes after
  the word itself.
- **An accent set apart from its letter is joined to it** when a page is read ("K¨onig"), which also mends
  passages taken into entries.
- **`schemaVersion` is 15** with no key changed, since every minor raises it.
- **Tried on four papers from arxiv.org,** on Linux. On Windows only the tests have run.

**0.14.0** (2026-12-23, built on 0.13.0 and released after it) adds the reader and entries made from a
page. The rules are in DESIGN §7 and §9, and how it is built is in ARCHITECTURE §1 and §6:

- **PDFium reads and draws,** called without a wrapper. Its version goes up at every release (ROADMAP).
- **A paper takes the whole window,** with the entry being written beside the page.
- **A click on a source opens the PDF at its page,** from the diary too, which went to the paper's page.
- **Looking up a source does not move where the paper was left.**
- **Links, the table of contents and a typed page number work,** each with a way back to where it was.
- **A click picks a whole paragraph over columns and pages,** and an equation as a picture.
- **A locked PDF asks for its password each time,** since the app keeps none.
- **A picture that says how large it is meant to be is shown at that size,** wherever it came from.
- **`schemaVersion` is 14** with no key changed, since every minor raises it.
- **Tried on 13 papers from arxiv.org and 60 PDFs made with journals' templates,** on Linux. On Windows only
  the tests have run.

**0.13.0** (2026-12-23, built on 0.7.0 to 0.12.0, brought together on its branch, and released
after them) adds papers and sources. The rules are in DESIGN §7 and §9, and how it is built is in
ARCHITECTURE §5 and §6:

- **BibTeX is read by the app,** with no package, and kept as it was pasted.
- **A deleted paper leaves its name** on what was written from it.
- **A paper's summary entry names the paper** in its question, since review hides the source.
- **A PDF changed by another program is copied again** beside the automatic backups.
- **A click on a source** goes to the paper's page from the diary, and opens the PDF from a review.
- **Images work in log posts too,** which bringing 0.11.0 and 0.12.0 together made possible.

**0.12.0** (2026-12-23, built ahead of 0.8.0 to 0.11.0 and released after them) adds the daily log. The
rules are in DESIGN §7 and §8, and how it is built is in ARCHITECTURE §6:

- **A post has no title,** and belongs to the day its sheet was opened.
- **Only days with something written are listed.**
- **In review the log is offered with the answer,** when that day has one. L opens it.
- **The readable export keeps the log apart,** behind its own button.

**0.9.0** (2026-12-23) adds the symbol panel. The rules are in DESIGN §9, and how it is built is in
ARCHITECTURE §6:

- **A panel at the side of the sheet,** as in the mockups, opened by a button or Ctrl+M.
- **Tab goes from blank to blank** and then out of the formula.
- **RaTeX drops the last row of a matrix whose last place is empty.** `FormulaReader` works around it.
- **The diary's list draws formulas,** and the line beside it can be dragged. The width lasts until the
  app closes.

**0.8.0** (2026-12-22) draws formulas and chemistry. The rules are in DESIGN §9, and how it is built is
in ARCHITECTURE §3 and §6:

- **RaTeX draws, and the release builds its Windows library,** so nothing needs installing.
- **`$…$` and `$$…$$`,** with rules that keep amounts of money as text.
- **The preview stands beside the text** at all times, and the sheet is wider for it. The line
  between them can be dragged.
- **Text boxes and the list show what was typed:** the font no longer turns `->` into an arrow there.
- **In the diary's list a formula is its LaTeX** (until 0.9.0).

**0.10.0** (2026-12-22) colours code whose language is named after the ```. The rules are in DESIGN §9 and
§10, and how it is built is in ARCHITECTURE §6:

- **No new package.** The app finds comments, strings, numbers and keywords itself, in Python, MATLAB,
  C#, C and C++, Java, JavaScript and TypeScript, Julia and R.
- **An unnamed language is never guessed,** and one the app does not know is plain.
- **The code button opens a list of the languages,** because Markus could not tell that one is written
  after the ```.
- **Three colours for all dark themes and three for all light ones,** each at 4.5:1 or more.

**0.11.0** (2026-12-22) adds images. The rules are in DESIGN §7 and §9, and how it is built is in
ARCHITECTURE §5 and §6:

- **`schemaVersion` goes from 7 to 11,** the numbers between being for 0.8.0 to 0.10.0.
- **The export copies images beside the text files,** which ROADMAP left open.
- **An entry brought back from a backup brings its images,** which a diary on a new disk lacks.
- **No image is opened larger by clicking it.** Wait for a figure that needs it.

**0.7.0** (2026-12-22) makes an entry's title and body markdown. The rules are in DESIGN §9, and how it is built is
in ARCHITECTURE §6:

- **Markdig reads, the app draws.** Tried beside three ready-made controls, with maths and chemistry in
  the same entry. RaTeX is the likely renderer for 0.8.0, with two points to settle first (ROADMAP).
- **What is not drawn is shown as typed,** and nothing in an entry is fetched.
- **The heading button goes from large to small to none,** and the code button makes a block of several
  lines and marks words within one.

**0.6.0** (2026-12-22) adds free practice and filtering. The rules are in DESIGN §4, §5 and §10:

- **One filter, on the diary's list.** Practice, a review of only these and the export take what the
  list shows.
- **The Review button always starts with everything,** and a filtered review lasts one session.
- **More than ten ready opens with two;** "keep going" is then an ordinary session.
- **No filter reads review history** for now.
- **An answer in practice can be undone,** and is saved with `isPractice: true`.

**The road to 1.0** (2026-12-22): after 0.11.0 comes a PhD edition in four releases, 0.12.0 to 0.15.0
(ROADMAP), then the features added that December, 0.16.0 to 0.25.0, then the polish, the tutorial and 1.0.0.
Papers are read inside the app with PDFium, there is no archive, and automatic backups keep each
paper once (DESIGN §7, §9 and §13). Profiles, sharing, review shapes and macOS moved past 1.0.

**0.5.0** (2026-12-22) gives the app its look. The rules are in DESIGN §4 and §10, and how it is built
is in ARCHITECTURE §5 and §6:

- **Sixteen themes on Avalonia's own theme,** with no theme library.
- **Undo is one save,** so the box and the history cannot part.
- **A cancelled new entry keeps its words** until the app closes.
- **"Add tag" has no frame on an untagged entry,** since nothing may ask for a tag.
- **The diary opens on the newest entry,** and after a review the focus is on Review.
- **The window is at least 940 by 560,** the least three panes can be read in.
- **No tests of the views.** They were compared with the mockups on screen, in every theme.

**0.4.0** (2026-12-22) keeps a diary safe and moves it in and out. The rules are in DESIGN §7:

- **A backup is one zip file** with everything but the recovery copies.
- **Automatic backups run on closing, on opening if that was missed, and once a day.** The newest ten
  and the first of each of twelve months are kept. Markus agreed that the app may delete its own.
- **Whatever a restore replaces is kept first,** as a backup in `pre-restore/`.
- **Only entries that are gone can be brought back.**
- **The readable export also holds the tags,** which ROADMAP's list did not mention.

**0.3.0** (2026-12-22) gives an entry tags. The rules are in DESIGN §10:

- **A tag is one word,** typed on one line with the others; capitals are kept but not compared.
- **Tagging is not editing:** the date the words last changed stays.
- **In review, tags appear with the answer,** because the subject is a hint.

**0.2.0** (2026-12-22) edits an entry. The rules are in DESIGN §2 and §7:

- **An edit changes the words and nothing else,** not even when the question is a new one.
- **The diary is copied to `pre-upgrade/` before the first save over an older version's files,**
  inside the profile.

**0.1.1** (2026-12-22) lets the title take line breaks. A title is a review question and can need
several lines, so nothing assumes it is a single one.

0.1.0 built and released for Linux and Windows; Windows smoke-tested on a dual-boot install.
The decisions are in ARCHITECTURE §5–6 and DESIGN §2, §4 and §7:

- **Alternatives are one property; neighbours are several.** The window holds one `Current`
  screen, and the diary holds its review the same way.
- **Questions are asked in the window,** as view-model state that holds what it asks about.
- **Restore reaches the damaged screen as an offer from `App`,** so the JSON store is named only
  in the composition root.
- **A session serves the longest-ready half and a random half, shuffled;** `NextReviewOn` is on
  `IReviewScheduler` for it. An untitled entry was reviewed as a Note until 0.17.0. Review is always available.
- **A review saves its history before the entry.**
- **The blank-entry rule lives on `Entry.IsBlank`,** asked by the constructor and the Add button.
- **A Debug build keeps its own data folder,** `studydiary-dev/`.
- **An outside save failure meets the last-resort message** in 0.1.0; separate wording deferred.
- **A provisional blue look,** every colour in `App.axaml`.
- **App.Tests fakes the store by hand and compiles Data.Tests' clock** rather than copying it.

## Next session targets

**Use it.**

**Try 0.11.0 and release it.** Still to be tried when there is a chance: 0.8.0's formulas on a Windows
without Visual C++ installed.

Open, not blocking:

- **The work laptop** blocks unsigned downloads outright. Asking IT to add the .NET 10 SDK to the
  company portal, to run from source with `-c Release`. ARCHITECTURE §3 rejects code signing on
  cost; a managed machine removing *Run anyway* entirely is a new fact if that is revisited.

## Understanding debt

A record of 0.1.0, and no longer a list to work through: since 2026-12-22 Claude writes the code
and Markus decides, tries and approves each version.

Steps 1–7 of the unhappy path were both typed and pasted rather than only typed, and are about
half understood. That code ships in every binary. In the app, the tests from the damaged screen
on, and any others pasted, were pasted rather than typed; tests do not ship, but they are what
proves the rules.

Still worth tidying: split `JsonEntryStoreShould` (about 840 lines) by topic.
