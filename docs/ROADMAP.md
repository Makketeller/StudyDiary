# Roadmap

> Release order and what each release contains. Changes per release.
>
> **Reference rule:** this file may point at DESIGN.md and ARCHITECTURE.md. Neither points back.
> DESIGN.md is cited with section numbers, because it changes rarely and its numbering is stable;
> ARCHITECTURE.md is named without them, because it changes when the code does. If a paragraph
> here is arguing *why a product rule exists*, it belongs in DESIGN.md; this file says *when*.
>
> Versioning is SemVer with the 0.x relaxation: below 1.0 anything may still change.
> **PATCH** = bug fix only. **MINOR** = one user-visible capability, one feature branch.
> **1.0.0** = the version you'd hand a stranger.
>
> Two deliberate exceptions to one-capability-per-minor, each finishing one theme in one place:
> 0.4.0 carries almost all of data handling (0.2.0 takes the two parts an upgrade needs), and
> 0.6.0 everything about choosing what to study — free practice, filtering and basic search.
>
> Minor is an integer, not a decimal: 0.9.0 → 0.10.0 → 0.11.0.
>
> The app version and the data file's `schemaVersion` are separate counters that move together:
> every minor and major release bumps `schemaVersion`, and a patch never does (DESIGN §7).
>
> Order is dependency-ordered, not contractual.
>
> **"Done when" is the list Markus tries by hand** before a version is approved, so each line is
> something to do in the app and see. The tests come on top of it and are not repeated there.

---

## The thin slice

### 0.1.0 — Usable minimum. Linux and Windows.

Add an entry (title + body, plain text), delete with confirm, browse newest-first, review the
ready pool in sessions of up to 10 (reveal → pass/fail). JSON persistence in the per-user data
folder with Guid ids and atomic writes. Self-contained single-file executables for `linux-x64`
and `win-x64`, with a `.desktop` entry alongside the Linux binary so double-click works there
too. No editing. One provisional look: a blue gradient and a blue accent, set once in `App.axaml`
and following the system's light or dark setting, so the app is pleasant to use every day until
0.5.0 lays the real foundations.

**The cap is a stopping point, not a limit** (DESIGN §4). When a session ends and something is
still ready, "keep going" starts another session of the same size, and "done for now" stops at
any point without recording or counting anything. The end of a session offers "keep going" or
not; it never says how much is left.

Scaffolds `StudyDiary.Data` (`IEntryStore` + the JSON implementation) and `StudyDiary.Data.Tests`
(round-trip a saved file, and refuse a hand-damaged one). Establishes the
 `profile.json` + `payload.json` file shape (DESIGN §7), the App-layer
 `TimeProvider` seam that supplies "today", `CreatedOn`/`CreatedAt` on `Entry`, and
pinned integer values on `outcome`. Each of those is nearly free now and a migration later.

`profile.json` carries all four header fields from this release: `schemaVersion`, the profile id,
the profile name, and `encryption` (`"none"` in MVP). Nothing reads `encryption` yet and writing
it is one line — but it is what makes DESIGN §8's deferral genuinely free. Every version that ever
ships then knows to check the field before parsing `payload.json`, so an app meeting an encrypted
payload says so rather than failing on bytes that are not JSON. Added later, every release before
it lacks that check.

**Review history is recorded from this release** — `reviewedOn`, `outcome`, `boxBefore`,
`boxAfter`, `isPractice` (shape and reasoning in DESIGN §7). `isPractice` is always `false` until
free practice ships at 0.6.0; it is in the schema from the start so that release adds no format
change. Nothing in 0.1.0 reads any of it back: the review screen only needs the current box.

**Recovery copies are taken from this release** (DESIGN §7). The app keeps its own copies of the
profile's two files in `recovery/`, and when a profile will not load it offers the newest copy
that does: one dialog, shown only when something is wrong. The damaged file is copied aside
before the question is asked, and if no copy loads the app says so rather than opening an empty
profile.

Here rather than later because this is the first release that refuses a file it cannot load, and
refusal with no way back is a lockout: the notes are intact and a non-technical user cannot reach
them. A copy that was never taken cannot be offered, so taking them starts with the first write,
even though most of the rest of recovery waits for 0.4.0.

**Save a golden file when tagging,** and at every release after: one file written by that
version, kept for the test 0.2.0 builds. Saved at the tag it costs a minute; collected later, it
means rebuilding old tags. Like the `schemaVersion` bump from 0.2.0, it is part of cutting a
release.

**Raise PDFium's version at every release from 0.14.0 on,** patches included: take the newest
`bblanchon.PDFium` packages, both of them, and check again that they need nothing installed and
import no network functions (ARCHITECTURE has the commands). It is the one part of the app that
opens files written by strangers, and it regularly has memory bugs fixed (DESIGN §13).

*Windows caveat:* the extra binary is one more `dotnet publish` line, but a Windows build that has
never been launched on Windows is a claim, not a release. Either smoke-test it in a VM before
tagging or mark it explicitly untested. Path handling must use `Path.Combine` throughout —
`LocalApplicationData` already resolves correctly per OS.

*Done when:* write an entry, close, reopen tomorrow, pass it, and it returns in a week. And: delete
a key from `payload.json` by hand, reopen, and the app offers a copy instead of crashing or
opening empty. And: with more than ten ready, "keep going" offers more, and stops offering once
nothing is ready.

---

## Content — makes it worth writing in

### 0.2.0 — Edit an entry.

Retires the delete-and-retype workaround. Adds `modifiedAt` (additive,
so older files simply lack it). First, smallest, highest-relief
feature — and deliberately the first live test of DESIGN §7's
absent-reads-as-default policy: files written by 0.1.0 have no `modifiedAt`, and absent must read
as "never edited" rather than throw.

*Not pre-added at 0.1.0, unlike `isPractice`.* The review-history event shape is settled (DESIGN
§7), so writing four of its five fields would diverge from a decided shape. Nothing similar
obliges `modifiedAt` early: a field no code can write has undefined semantics, and exercising
absent-→-default here — on the cheapest field in the format, where getting it wrong costs nothing
— is worth more than the consistency.

**The first release to bump `schemaVersion`,** to 2 (DESIGN §7). From here every minor bumps it
and nothing enforces that: a missed bump reopens the hole DESIGN §13 closed on 2026-09-22. Make
the bump part of cutting every release.

**The upgrade safety net ships here,** because this is the first release to change the format:

- **A copy before an upgrade.** Every release bumps `schemaVersion` (DESIGN §7), so the first
  save by a new version locks every older version out of the file; if that version has a bad
  bug, there is no going back with your notes. When a profile written by an older version
  opens, the app copies it before its first save, and that copy is never removed
  automatically. Recovery copies do not cover this: within about a week of daily use, pruning
  has removed every copy in the old format.
- **The golden-file test:** one saved file per released version from 0.1.0 on, kept in the test
  project forever, each asserted to still load. This is the test that proves DESIGN §7's
  migration policy is real.

*Done when:* fix a typo in an entry's title and body, close, reopen, and the change is there. Its
created date, its place in the list and when it next comes back are all unchanged. Start editing
and cancel, and nothing has changed. Clear both title and body, and the app will not save it. And:
open a diary written by 0.1.1, and every entry is there, with a copy of the old diary kept.

### 0.3.0 — Tags.

Free-form, many-to-many labels: `#chemistry`, `#german`, `#thermodynamics`. Non-exclusive, unlike
a deck — one entry is `#chemistry` *and* `#exam-january` without existing twice (DESIGN §10).

**Placed here, early, on purpose.** DESIGN §10 says tags must land early because every entry
written before tags exist is an untagged entry, and retro-tagging a year of notes never happens.
Two releases of untagged entries is a backlog that drains through ordinary use.

Tagging is available wherever an entry is: the browse screen from 0.1.0, the editor from 0.2.0,
and mid-review. It is not a mode you enter, it is one more thing you do to an entry you are
already looking at.

`Entry` gains its tag set here, not at 0.1.0. Additive (DESIGN §7):
absent reads as the empty set — which is exactly what every entry written before
this release is. Unlike the Card-vs-Note default, which comes after 1.0, there is no wrong answer
available here.

Filtering itself arrives with 0.6.0, together with free practice.

*Done when:* give a new entry two tags, add a tag to an old entry while editing it, and add one in
the middle of a review, which then carries on where it was. Remove a tag. Close, reopen, and every
entry has the tags it should. An entry with no tags looks normal, and nothing asks for one.

## Foundations — data finished, and a window worth opening

### 0.4.0 — Your data, finished.

Everything about keeping the diary safe and moving it in and out, in one release, so that later
releases plug into it rather than reopen it. Deliberately large: the files are the one thing the
app cannot afford to get wrong, and DESIGN §7 makes trivial backup and even easier restore an
explicit MVP goal.

There are two dangers, and 0.1.0 covers only the first. A bug in the app or a damaged file is
what recovery copies are for. A dead disk or a lost laptop takes the recovery copies with it,
because they sit on the same disk (DESIGN §7: recovery copies are not a backup). This release is
the answer to the second.

**Getting data out and back in.**

- **"Reveal my data"** opens the profile's folder in the system file manager (DESIGN §7).
- **"Back up now"** writes a backup wherever the user chooses. A backup is the profile's folder,
  not a list of named files, so whatever later releases add to that folder — images at 0.11.0 —
  is in it without touching backup again. Its layout carries the profile from the start, for the
  same reason `profiles/default/` exists from 0.1.0: several profiles, after 1.0, must not change it.
- **"Restore this backup"** replaces the current profile's contents. Destructive by intent, so
  it confirms, **names the profile being replaced**, and first copies that profile's folder to a
  `pre-restore/` folder beside the profiles. There is no cloud to recover from; that copy is the
  only thing that makes a misclick undoable. Pre-restore copies are kept and **never removed
  automatically**.
- **Restore checks the backup before touching anything,** as restoring a recovery copy already
  does (ARCHITECTURE). A backup that will not load is refused, and the current profile stays as
  it was.
- **Import copies, never moves.** Moving would delete the user's only backup from where they put
  it. "Move" may exist later as an explicit, clearly-labelled option; restore must never be able
  to destroy the source it restored from.
- **Restoring never merges.** It replaces. Merging is sync, and sync is 2.0.
- **A readable export:** one `.md` file per entry — title, created date, body — that opens in any
  text editor. The JSON is readable but not pleasant across hundreds of entries; this is what
  makes "easy to leave" real. For reading, not keeping: no box state and no review history,
  which is what a backup is for. Export only — importing a folder of files is a different problem
  and stays with Interop, beyond 1.0.

Bringing a file in means the app asks what the user meant, in the user's words rather than the
format's (DESIGN §7). Here there is one answer, restore. "Add as a new profile" and a share file join
the same question after 1.0.

Three things leave the app, on three different buttons: a backup is everything, the readable
export is entries for reading, and a share file (after 1.0) is entries for someone else. None of
them is a checkbox on another's dialog — "I unticked the wrong box" is how someone mails out
their journal.

**Automatic protection.**

- **Automatic backups to a folder the user chooses,** keeping several older versions. A button
  only protects someone who remembers to press it. Pointing the folder at a synced service is
  the user's call; the app never talks to a network itself, so DESIGN §1 holds either way.
  Finding a backup again is the app's job, not a hunt through folders.
- **A failed backup says so plainly** — the folder is missing, the USB stick is not plugged in —
  as a statement of what went wrong. How it says so without becoming a number that grows is
  open (below).

**Better recovery.**

- **Choosing among recovery copies,** rather than being offered only the newest.
- **Bringing back one entry** from a recovery copy or a backup, with its review history, without
  restoring the whole profile. Rescues a deletion noticed days later without throwing away
  everything written since. Not a merge: the entry no longer exists, so nothing can conflict.
  Chosen over a trash can, which would put a "deleted" marker in the file that every list and
  the ready pool must remember to skip — and forgetting once puts deleted entries into review.
- **Comparison on load.** A hand-edit that still parses — an entry cleanly deleted, say — passes
  every check a load makes, and only comparing against the app's own copy would notice. It can
  report the difference but not undo it, because the app cannot tell a mistake from a
  deliberate edit.
- **The clock-change hour.** Copy folders are named by local wall-clock time, so in the hour
  repeated when clocks go back, a later copy can sort before an earlier one. Fix it for recovery
  copies, and do not repeat it in backup names.

**Safety while the app runs.**

- **One copy of the app per profile.** Two windows on the same diary each hold their own version
  in memory, and whichever saves last silently wipes out the other's changes. While a profile is
  open, the app holds a lock on a file in its folder, and a second copy says the diary is
  already open. The lock must be one the operating system releases when the app exits, crash
  included: a lock that is just a file existing would survive a crash and lock the user out of
  their own diary — the lockout DESIGN §7 exists to prevent. The lock file joins DESIGN §7's
  list of what a profile folder holds, and backups leave it out.
- **Brief locks on Windows.** Antivirus and indexing can hold a just-written file for a moment,
  so a rename fails with nothing actually wrong. Retry briefly before reporting a failure.
- DESIGN §7's "no watching, no polling" for edits made while the app runs stays as decided. The
  lock covers a second copy of the app, which is the case that actually happens.

**One screen for all of it.** "Your data": where the folder is, the backup folder and how the
last backup went, the buttons above, and the size of each folder the app never deletes from —
`damaged/`, `pre-restore/` and the pre-upgrade copies. Those grow forever by design (DESIGN §7),
so showing their size lets the user clean up by hand, when they choose. A size on disk is not a
score; DESIGN §5 is not touched.

**Written down.** A description of every key in `profile.json` and `payload.json` and what its
values mean, so the diary can be read without the app — from a short Python script in ten
years, say. 1.0.0's written compatibility guarantee is built on it.

**Proved by tests.**

- **A crash at every step:** simulate the app dying at each step of a save, a copy, a backup and
  a restore, and assert the profile still opens every time.
- **Across platforms:** a backup made on Linux restores on Windows.

The decisions this needed are in DESIGN §7: a backup is one zip file, without the recovery copies;
automatic backups run when the app closes, or at the next chance after that; the app deletes its
own old ones, and only in a folder it made; settings live beside the profiles; only entries that
are gone can be brought back; and the format is described in FORMAT.md.

*Done when:* delete the whole data folder — the dead disk — restore from the automatic backup,
and everything is back. Starting the app twice gives one window and one "already open" message.

### 0.5.0 — Look and feel foundations.

The first real care for the GUI, placed early because the app is used every day from 0.1.0. It
lays the foundations every later screen inherits and leaves the final polish to 0.26.0: free
practice and filters, the editor, maths preview, images, DayLogs and the profile picker all
arrive after this, so styling every screen in detail now would mean doing much of it twice.

- **One shared look, defined in one place.** Colours, fonts, sizes and spacing set once and used
  by every screen, including screens built later. A new screen should look right without being
  styled by hand. 0.1.0's provisional blue already lives in that place and is where this starts;
  its blue carries on as the Daylight theme.
- **The layout of DESIGN §10:** the three-pane diary, the writing sheet over it, and review on the
  diary page. Only what already works gets a place on screen: the preview, the symbol panel, the
  filters and free practice join in their own releases, and nothing is shown greyed out until then.
- **Sixteen themes, and a picker for them** (DESIGN §10). Dark: Forest, Midnight, Graphite,
  Aubergine, Ocean, Moss, Ember and Ink. Light: Daylight, Sage, Dune, Blossom, Lagoon, Lavender,
  Peach and Paper. The choice is remembered in `settings.json`.
- **Undo for the latest answer** (DESIGN §4). Here because this release rebuilds the review screen
  and gives Pass and Fail keys, which makes the wrong one easier to press.
- **Start from Avalonia's built-in theme.** A theme library is a dependency like any other and
  has to survive the maintenance-cost rule before it is added.
- **Review without the mouse.** Keys for starting a session, reveal, pass, fail, "keep going"
  and "done for now", so a whole session runs from the keyboard. The rest of the shortcuts stay
  with 0.26.0.
- **Comfortable reading.** Text size and line length chosen for reading long entries, not only
  for fitting the window.
- **Remembers the window's size and position,** in `settings.json` too — one reason this release
  comes after 0.4.0.
- **Focus lands where the next action is:** the title box when adding an entry, the reveal
  button in review.

*Not here:* fuller search (0.15.0), first-run empty states and the rest of the shortcuts (both 0.26.0),
and testing on someone who is not the author (0.27.0).

*Done when:* a full review session runs without touching the mouse. Press Fail by mistake, undo it,
and the entry is back with its answer showing; pass it instead, and only the pass is in the file.
Undo works on the last answer of a session too. Pick a light theme on a system set to dark, close
and reopen, and it is still there. Go through every theme on the diary, writing and review
screens, and everything can be read. A screen added in a later release looks right with no styling
of its own.

## Review behaviour — makes it a study tool rather than a notebook

### 0.6.0 — Free practice and filtering.

Placed before the content releases on purpose: in the middle of a course, "just this subject" is
the first thing worth wanting, and none of it waits on markdown. All it needs is tags from 0.3.0
and the `isPractice` field that has been in the schema since 0.1.0.

**Free practice** on any entry, ready or not. It does not move boxes and does not reschedule
anything, and it is enforced by *absence* — no practice-mode flag exists anywhere in the domain
(DESIGN §4). Practice reps are appended to review history with `isPractice: true` and
`boxBefore == boxAfter`. The field already exists, so this release starts writing `true` and
changes no format.

**Foot-in-the-door:** when the ready pool is large, the session opens with a tiny first batch
(~2) rather than the full cap (DESIGN §4). "Keep going" and "done for now" have existed since
0.1.0.

**Filtering, wherever there is a list to narrow:**

- **The diary list** — find entries.
- **Free practice** — drill exactly the entries chosen.
- **The ready session** — tag filters, opt-in, starting unfiltered every time; all subjects
  mixed is the default, deliberately (DESIGN §4). A filter here is never remembered, because a
  remembered filter is a quiet default.
- **The readable export from 0.4.0** — export one course rather than everything.

What a filter can ask, at this release:

- **Tags:** has this tag, any of these, all of these, not this one — and untagged, as a filter
  someone chooses, never as a number.
- **Created date:** today, this week, a range, older than some age, one particular day. It reads
  the entry's created-day; it is not a tag and does not reuse the tag mechanism.
- **Edited date,** from 0.2.0's `modifiedAt`; absent reads as never edited.
- **Words in the title or body** — basic search. Search and filtering ask the same question,
  "which entries match?", so the simple form ships here rather than waiting for 0.15.0.

Filters combine (and, or, not), clicking a tag on any entry filters by it, and a filter that is
on always says so on screen. Free practice can sort the result or draw a random handful.

Filters that depend on later releases join as those arrive: content type, the DayLog's day, the
paper an entry came from, and review shape. Saved filters and tag hierarchy stay beyond 1.0.

All of it is serving logic in the App layer. It never touches scheduling or the definition of
"ready", and the domain never learns that filtering exists (DESIGN §4). **No filter ever shows
how many of its entries are ready** — "#physics (12 ready)" is the backlog as a number (DESIGN
§4 and §5).

The decisions this needed are in DESIGN: a filter lasts for one session, and a session after the tiny
first batch is an ordinary one (§4), and no filter reads review history for now (§5).

*Done when:* drill every `#physics` entry without moving a box; review only `#physics` in the
ready session, and the next session starts unfiltered.

## Content, continued

### 0.7.0 — Markdown + formatting toolbar.

Markdown becomes the format of an entry, its title included: bold, italic, headings, lists, links, fenced code blocks
rendered monospace. A toolbar and keyboard shortcuts wrap the selection in the corresponding
syntax (DESIGN §9 for why not WYSIWYG).

**The maths renderers were tried first,** because they come tied to a markdown one and mhchem (0.8.0)
is the requirement hardest to meet. One entry with formulas and chemistry was drawn four ways
(2026-12-22, on Linux). RaTeX drew all of it, `\ce` included, both inside `LiveMarkdown.Avalonia` and on
its own beside Markdig. `MarkView.Avalonia` could not read `\ce`, and `Markdown.Avalonia` drew no
formulas. So nothing ties the two together, and the markdown one was chosen by itself: Markdig, with
the app's own drawing (DESIGN §9).

*Plain text is valid markdown*, so entries written in 0.1.0–0.6.0 need no migration. But standard
markdown joins lines separated by a single line break, which would run old entries together, so
**a single line break stays a line break** here.

*Done when:* select a word, press the bold button, then do the same with the keyboard, and it is
bold in the diary and in review. Headings, lists, links and a code block all show as they should.
An old entry written over several lines still shows them as separate lines.

### 0.8.0 — LaTeX and chemistry.

Inline and block maths embedded in markdown with live preview beside the input. **mhchem support
is a hard selection criterion for the renderer** (DESIGN §9).

The renderer is RaTeX, the only one in 0.7.0's trial that drew chemistry. Two doubts were settled first.
Its .NET package is from October 2026 and has one author, so little of the app knows about it, and a
formula it cannot draw is shown as typed (ARCHITECTURE §6). Its Windows library needs a file that a
fresh Windows lacks, so the release builds that library itself (ARCHITECTURE §3).

*Done when:* type `$E = mc^2$` in a sentence and a matrix or an integral on its own line, and both
are drawn beside the input as you type. `\ce{H2SO4}` and `\ce{CO2 + C <=> 2CO}` come out as proper
chemistry. All of it looks right in review too, in a light theme and a dark one. A half-typed or
wrong formula shows that something is wrong without losing any text or disturbing the rest of the
entry.

### 0.9.0 — Insertion palette.

Searchable panel of common LaTeX and mhchem commands; clicking inserts at the cursor with the
cursor parked in the first blank. Extends the 0.7.0 toolbar rather than introducing a second
mechanism. How it behaves is in DESIGN §9. The diary's list draws formulas too, and can be made wider.

*Done when:* write a fraction with a Greek letter in it, and a chemical reaction, using only the
palette and without knowing the commands. Searching "fraction" finds `\frac`. After a click you can
type straight into the first blank. A title with a formula in it looks right in the list, and dragging
the list's edge shows more of a long one.

### 0.10.0 — Syntax-highlighted code blocks.

Fenced code with per-language highlighting. Separate from 0.7.0 because it is pure polish on
something that already works. It was expected to need another dependency, and does not: the usual
one has no MATLAB, so the app colours code itself (DESIGN §9).

*Done when:* a Python, a MATLAB and a C# block are each coloured for their language, readable in
every theme. A block with no language, or one the app doesn't know, still shows as plain
monospace.

### 0.11.0 — Images.

Attach and display. Completes the MVP content set. Storage is an `attachments/` folder beside
the two JSON files (DESIGN §7).

This is the release where data first lives **outside the payload**. The data folder was already
the unit of backup from 0.1.0, but until now copying `payload.json` alone happened to work; from
here a partial copy loses images silently and nothing warns you. Check the wording in the UI and
the README against that.

DESIGN §7's attachment rules all land here, and none of them are optional:

- Stored as a generated id plus the extension for what it holds (`a3f2c9d1b07e.png`), resolved relative to the
  data folder — never an absolute path, never the user's filename.
- The original filename is kept **as a display label only**; nothing ever resolves through it. A
  missing-file message shows both, recognisable name first.
- **Never shared between owners.** Pasting the same image into two entries writes two files with
  two ids. No deduplication, no reference counting.
- **Orphans are tolerated, not collected.** Deleting an entry leaves its images behind; nothing
  deletes an attachment automatically, ever.
- A missing attachment renders as a visible placeholder in that one entry and changes nothing
  else. The entry keeps its reference and the payload is never rewritten to "clean up" a file the
  user may be about to restore.

**0.4.0's machinery meets attachments here.** A backup is the whole profile folder, so
`attachments/` should travel with no change — prove it with a backup-and-restore test that
includes an image rather than assume it. Recovery copies are the two JSON files only (DESIGN §7),
which is safe because nothing ever deletes an attachment; bringing back one deleted entry finds
its images still on disk for the same reason. The readable export copies images beside its
files. The "Your data" screen adds `attachments/`
to the folders whose size it shows, since orphaned images grow forever too.

PDFs are not attached here. A PDF is a paper, with its own place and its own page from 0.13.0
(DESIGN §9), and one kind of file should not have two homes.

*Done when:* attach a figure to an entry, and it shows in the diary and in review. Back up,
restore, and it is still there. Move one image out of `attachments/` by hand: that entry shows a
placeholder with the image's original name, every other entry is untouched, and putting the file
back fixes it.

## The PhD edition — 0.12.0 to 0.15.0

Reading papers, keeping a log and finding things again: what a PhD does every day. Four releases
rather than one, so each can be tried before the next begins. The screens were settled on mockups
first, as 0.5.0's were.

### 0.12.0 — DayLog.

Optional free-form writing attached to a calendar day — **any number per day**, per profile
(DESIGN §8). Never mandatory; most days may have none. During review, an optional toggle shows the
DayLogs for the entry's created-day **after you answer or reveal**, never before — a pre-answer
reveal can hand over the answer.

The day is the unit that gets surfaced, not the post: "the log for 3 March" is every DayLog with
that created-day, in the order written. So each post carries its own id, a created-day and a
timestamp that orders posts within the day, and no title (DESIGN §8).

**First of the PhD edition,** because it only pays off months later: every week it exists sooner is
a week of days worth coming back to. It is also the smallest part. Placed *after* the content
releases, though, DESIGN §8's "same markdown container as an Entry" costs nothing: markdown, maths,
code blocks and images all work in a journal post because 0.7.0–0.11.0 already built the one
content pipeline and the one renderer. A DayLog is not a reduced journal format sitting beside the
real one — and it is only free because of where this sits in the order.

The decisions this needed are in DESIGN: a post has no title and belongs to the day it was begun (§8),
and the readable export keeps the log apart, in a folder and behind a button of its own (§7).

*Done when:* write two posts on one day and one on another, and each day shows its own, in the order
written. Review an entry from the first day: the log is offered after the answer is shown, never
before, and opening it shows both posts. A day with nothing written offers nothing. Back up and
restore, and the log is still there.

### 0.13.0 — Papers.

A paper becomes something the diary knows about, and an entry can say which one it came from (DESIGN
§9). Useful before the reader exists, and it settles how papers are stored before the reader needs it.

- **Add a paper** by choosing its PDF, which is copied into the profile's `papers/` folder, by pasting
  its BibTeX, or both. The app reads title, authors and year from the BibTeX itself, with a small
  parser of its own rather than a package, and nothing is looked up online. Without BibTeX, a title
  typed by hand is enough.
- **A source on an entry:** a paper and, if wanted, a page. Set while writing or added later, like a
  tag, and like a tag it is not an edit. In review it appears with the answer.
- **A page for each paper:** its details, "Copy BibTeX", what was written from it, and a button for an
  optional summary entry, which starts with *What did this paper show, and do I believe it?*
- **Open the PDF** in the system's viewer. The app's own reader is the next release.
- **Filter by paper,** wherever 0.6.0's filters are.

**Automatic backups keep each paper once,** in a folder beside the zips (DESIGN §7). A backup made
with the button holds everything. This is the one part that reopens 0.4.0's machinery, so prove it
the same way: restore from an automatic backup on a machine that has never had the papers.

**Settled while building:** the shape of a paper and of a source is in `FORMAT.md`; the readable export
names an entry's source and copies no PDF; and deleting a paper leaves the entries their words and the
paper's name, and takes only the link (DESIGN §7 and §9).

*Done when:* add a paper from its PDF and pasted BibTeX, and the title, authors and year are right.
Write an entry from it with a page number, and it is on the paper's page and has the source in the
diary. In review the source shows only with the answer. Delete the data folder, restore from the
automatic backup, and the paper opens.

### 0.14.0 — Reading a paper, and entries made from it.

The largest part of the PhD edition: papers open inside the app, and a passage becomes an entry
without leaving the page (DESIGN §9).

- **A viewer that behaves like the good ones.** Pages scroll, zoom and can be searched, and a paper
  reopens where it was left: the same page, the same place, the same zoom. The place is kept in
  `settings.json` rather than the diary, because turning a page is not a change to a diary and must
  not set off a backup.
- **Pick a paragraph or an equation** with a click, any run of text by dragging, or a figure by drawing a
  box around it. The entry opens beside the page, so the paper stays in view.
- **The entry asks for the question and your own words first.** What was picked is included below
  them, as text or as a picture, or left out, chosen each time. Paper and page are filled in.
- **The source opens the paper at its page,** from the diary and from review.

**The engine is PDFium,** the part of Chrome that draws PDF pages, called directly with no wrapper
package. A trial in December 2026 settled the choice: DESIGN §13 has the reasons and the costs.

- **Equations do not survive as text,** in any engine, because a page holds only placed letters. An
  equation is kept as a picture, and so can a paragraph that contains one be.
- **A scanned paper has no text to pick.** It is read like any other, and a box around a part of it is
  kept as a picture.
- **Its version is raised at every release,** patches included, as 0.1.0's release steps now say.

- **Links and the table of contents work,** and so does typing a page number. Each jump has a way back.
- **A click takes the whole of what was clicked:** a paragraph that goes on in the next column or on the
  next page, or an equation on its own line, as a picture. A manuscript's line numbers are left out.
- **A PDF locked with a password** asks for it, and the app never keeps it.

*Done when:* open a two-column paper, click a paragraph, and that paragraph is in the new entry with
its hyphenated words whole. Draw a box around a figure, and it is there as a picture, sharp. Choose
"Leave out", and only the link is kept. Close the app on page 5, open the paper again, and it is on
page 5. In review, click the source, and the paper opens at the right page.

### 0.15.0 — Search across everything.

One search over entries, the daily log and the text inside papers, with results grouped by which of
them they came from. It goes further than 0.6.0's word filter: matches are shown in their sentence,
several words can be combined, and small spelling differences are forgiven.

Placed after the log and the papers because it is worth most with all three to look through.

**The text of a paper is taken out once,** when the paper is added, and kept in a file that can be
thrown away and made again. It is not part of the diary, so it is kept outside the profile's folder
and stays out of backups.

**Settled while building:** a plain scan is fast enough, under 0.2 seconds for 300 papers and 5000 entries, so
there is no index. The rules for what counts as found are in DESIGN §4. The mockup's buttons for a tag and
a date are left out: `#tag` can be typed, and what a date asks of a paper is unclear.

*Done when:* search for a word that is in an entry, a log post and a paper, and all three are found.
Click the paper's result, and it opens at that page.

## After the PhD edition — 0.16.0 to 0.25.0

Features chosen in December 2026 to come before the tutorial, so that the tutorial is written once,
about an app that has stopped changing. Five of them were planned for after 1.0. Every one is still
measured against the four questions under "Beyond 1.0".

**The order is a working order,** and each can trade places with its neighbour. Two things are fixed:
the data page is made calmer before the tutorial, and the tutorial comes last, after the polish.

"Settled while building" says what a release turned out to do where the plan had left it open. Its rules
join DESIGN together with the release itself.

### 0.16.0 — Look back.

A page you go and open, where the diary shows you an old day. The framing is *retrospective, not
scoreboard*: it reports things that happened rather than grading them (DESIGN §5). Never on the review
screen, never a badge, never a number on the main window.

- **A day from about a year ago:** everything written that day, the entries and every DayLog, in the
  order written (DESIGN §8). Distinct from the review screen's DayLog toggle, which is triggered by an
  entry becoming ready and shows one entry's created-day. Here the calendar is the trigger and the day
  is the subject, so it can surface entries nowhere near ready, and days with only a journal.
- **"Still with you":** entries first written long ago and still known.
- **How long the diary has been kept,** and other counts that can only grow.

**Settled on mockups:** it is one page, and *"still know"* means that the latest answer was a Pass after
a wait of a month or longer. That is a claim about retention, the only one the app makes.

**"Still with you" can shrink, and survives on one condition: it is rendered as a list of specific
entries, never as a score.** "You still know 12 of your 40 entries from 2026" is a score, and a bad week
makes it 9: same words, different feature. DESIGN §5 states the general rule and the rejected examples.

**It must not depend on the exact day.** Someone who opens it once a month should find something new,
without scrolling through old days to get there.

**Settled while building:**

- It takes the fullest of the seven days around the date a year ago. With none there it goes further back,
  and then to more recent days, down to a week old, so a young diary has something to show too.
- Two cards lead on to the written days before and after, and "Another day" jumps to any other. A day that
  was shown comes back only after half a year.
- It is always in the navigation. It has no badge, so there is nothing to switch off.
- Days studied is left out. It only grows, but beside the diary's first day it shows the days missed.

*Done when:* open the page a few days after the date a full day was written last year, and that day is
there with its entries and its log. Open it again, and it shows another day. An entry passed after a
month can turn up under "Still with you"; fail it, and it is gone from there with nothing said about it.
Nothing on the page says how many entries are still known.

### 0.17.0 — Quick capture.

A keyboard shortcut that works from any program opens a small window, for an entry, a line in the daily
log or a screenshot that would otherwise be lost. The friction between having a thought and recording it is where most
notes die.

- **Write or paste, save, and be back** in the program you came from, without the diary coming up.
- **What is saved is an ordinary entry,** of the day it was written. There is no inbox to empty.
- **A screenshot is one click away,** or pasted, and becomes an image in the entry (0.11.0).

**Settled while building:**

- It works from the first start: the app sets Ctrl + Alt + N in the system, which starts the app with
  `--capture`. An app that listens for keys itself has to run all the time, and on Linux under Wayland
  it may not listen at all. Other keys are chosen in the window, by pressing them.
- *Quick capture* in the menu opens the window too, and shows the keys.
- *Screenshot* in the window lets a part of the screen be marked, and shows the picture below the words.
- That is for Windows and GNOME. Other desktops get a command to put in their keyboard settings.
- The app does not have to be running. The window never opens the diary: an open diary takes the thought in
  when its window is next used, and a closed one when it opens.
- The window has two tabs. *Entry* has a question, tags and an answer, any of which may stay empty, and
  *Daily log* has one box.
- An entry without a question is left out of review and free practice until it has one (DESIGN §2). The
  filter finds them.
- The menu is in three groups: writing on top, then *Remember*, then *Read* (DESIGN §10).
- Closing the window keeps the words for the next time.

*Done when:* open the app once. With another program in front, press the keys, type a question, a tag and an
answer, take a screenshot and save, and you are back in that program. Do it again under *Daily log*. Both
are in the diary under today, whether it was open or closed. An entry saved without a question never comes
up in review. Close the window without saving, and nothing is in the diary, but the words are there the next
time. Do it on Linux and on Windows.

### 0.18.0 — Hide parts of a figure.

Cover regions of a figure and recall what is underneath: the labels on a phase diagram, a circuit, a
Feynman diagram, an apparatus. Works on any image in an entry, one picked from a paper included.

**One entry, one ladder,** however many parts are covered (DESIGN §2). Failing one part returns the
whole entry to box 1, and the answer to that is a smaller entry.

**It does not wait for cloze deletion.** It was planned to follow it, but covering part of a picture
needs no new review shape.

**Settled while building:**

- Parts are hidden on a figure in the question, so it is in sight, covered, before the answer is. With no
  words beside it, review asks "What is hidden here?".
- While writing, an image is a small tag with its name and not a line of markdown.
- Covers come off one at a time or all together, and there is one Pass or Fail for the entry.
- The hidden parts are written in the entry's text beside the image, so the picture is never changed.

*Done when:* cover three labels on a figure while writing. In review they are covered, can be lifted one
at a time, and are all shown with the answer. The answer moves the entry one box, as for any entry.
Change a cover afterwards, and the picture itself is untouched. Back up and restore, and the covers are
still in place.

### 0.19.0 — Find a symbol by drawing it, or by asking in words.

For when you know what a symbol looks like, or what it is called, and not its LaTeX. Both are part of
0.9.0's symbol panel, and both work offline.

- **Ask in words:** the panel's search learns many more ordinary words, so "equation system" finds the
  code for one, with blanks to fill in.
- **Draw it:** draw a single symbol, see the six closest, and click one to insert it.
- **As many symbols as the app can draw,** with the everyday ones first.

**Not a chatbot, and not whole equations.** Either needs a large model inside the app, and a small one
gives wrong code with confidence. How it works is in DESIGN §9 and ARCHITECTURE §6.

*Done when:* with the network off, search "equation system" and fill in the blanks of what it inserts.
Draw an integral sign and a Greek letter, and each is among the six shown. Click one, and it is in the
formula.

### 0.20.0 — Read back through the daily log.

Going through what you wrote, day after day, without studying. No question, no cover, no Pass or Fail,
and no ladder: a DayLog is never reviewed (DESIGN §8), and reading it is only reading.

**Different from its neighbours.** The log's page from 0.12.0 is for writing and for opening one day
from a list. Look back picks a day for you. Here you choose where to begin and read on, as in a paper
diary.

**It comes beside what the log already does, and replaces none of it.** In review, the log from the day
an entry was written is still offered with the answer (0.12.0), and the log's page still shows the
entries written that day.

- **The days follow each other as one text,** with only the days that have something written.
- **Nothing is recorded:** not that it was read, how much, or when. An unread mark would be a debt.

**Settled while building:**

- It is a way of showing the log's page, opened by a button over the list of days, and not another place
  in the navigation.
- The days run from the chosen one towards now. Two cards at the top lead to the written day before and
  to where the log begins.
- The entries written on a day are under it, as lines that unfold in place. A day with entries and no post
  is left out, as in the log's list.

*Done when:* choose a day some months back and read forward through several days without going back to
a list. Formulas and images show as they do in the log. Nothing asks for an answer, and afterwards the
same entries are ready as before. Review an entry, and the log from its day is still offered with the
answer.

### 0.21.0 — Inse: the name, the logo and the bird.

The app is called **Inse**, Swedish for realizing something. It gets a logo, and a small bird that lives in
the app.

- **The name and the logo** are wherever a user meets the app: the window, the side menu, the app menu,
  the downloads and the README. Until this release it is StudyDiary everywhere.
- **The code name stays,** and so does the `studydiary` data folder (ARCHITECTURE), so no diary is moved.
- **The bird is on every page,** small and still in the side menu, with a pose for each page. It is large
  only where a page is empty and when a session is over. It can be turned off.

**The bird never nags** (DESIGN §5). It never mentions missed days, never looks disappointed, and never
reacts to Pass or Fail: a session that is over looks the same whatever the answers were. While a question
is waiting for its answer it is not there at all.

**On Linux the app puts itself in the app menu.** Nobody should have to be technical to use it, and today
it takes a downloaded `studydiary.desktop`, a path typed into it, and a hidden folder to copy it to. It is
here because the menu entry carries the name and the logo, and would otherwise change soon after it was
made.

- **It offers, and does it with one click.** It is not done unasked, needs no admin rights, and can be
  taken back the same way.
- **The entry keeps working:** when the app's file has been moved or replaced by a newer one, starting it
  puts the entry right.
- **On any Linux desktop,** since they share one standard for menu entries. The separate `.desktop` download
  and its instructions in the README go.

**The light themes come first** in the list, and Sage is the standard one instead of Forest. A theme that was
picked stays.

**Settled while building:**

- The bird is Puff, made up rather than a real kind. The logo is Puff as a notebook.
- The Linux download is an archive, because it keeps the permission to run: a double click unpacks it and
  another starts the app, with no terminal and no admin rights.
- Windows gets the same offer for its Start menu.
- The button for the themes is now *Settings*, with the switches for the bird and the menu.

**After the releases before it,** because it changes the menu that all of them share, **and before the
tutorial,** which introduces the app by its name.

**The name may still change.** It was first Fledge, which another study app already has. Inse is also a brand
of vacuum cleaners and a trademark for security software in the United States, but no study or notes app
was found with it (2026-12). The European and Swedish trademark registers have not been searched.

*Done when:* the window, the app menu and the downloaded file say Inse, and the diary opens with
everything in it. Every page has the bird, in a dark and in a light theme. Start a review, and it is gone
until the session is over. Fail every entry in one session and pass every one in another, and the bird is
the same after both. Turn it off, and it is gone from every page, also after a restart. On Linux, click once
in the app and find it in the app menu with its logo, without a terminal or a text file. Move the app's
file, start it once, and the menu entry still works.

### 0.22.0 — A calmer data page.

"Your data" has gained a part with nearly every release since 0.4.0, and shows all of it at once. It is
overwhelming when you are tired, which is also when a mistake with a backup is easiest to make.

**Nothing it can do is taken away.** What is there is sorted by how often it is needed: where the diary
is and whether it is backed up come first, and the rest is opened when wanted. A backup that is failing
is still said at once, wherever the rest is kept. No rule in DESIGN §7 changes.

**Mockups first,** as for 0.5.0. After everything that adds to the page, so that it is sorted
only once.

**Settled on mockups:** the page shows how the backups are doing and four lines, and each line opens alone
with a way back. A list that stays beside the open part was tried too, and put more on the screen.

**Settled while building:**

- It stands beside the navigation like every other page.
- Deleted entries from all copies are listed at once. Choosing a copy first asked people to know when they
  had deleted something.
- An entry that was brought back keeps its row and says so.

*Done when:* open the page and see at a glance whether the diary is safely backed up. Make a backup, go
back to an earlier copy, bring back a deleted entry and export the log, each without searching for it.

### 0.23.0 — Chemical structures.

Benzene rings, sugars, amino acids: molecules drawn as lines, in a question or in an answer. `\ce{…}` from
0.8.0 writes formulas and reactions, and this is the part it cannot do. Until then, an image does the job.

- **By name:** search for "benzene" or "caffeine" and click it, as in 0.9.0's symbol panel. Offline.
- **By building it:** start from a ring or a bond and click on atoms and more bonds. For what the list
  does not have.
- **By its SMILES code,** the one line of text that Wikipedia and PubChem give for a molecule. For whoever
  has one, and never the only way.

The app draws the molecule itself, so it follows the theme and stays sharp at any size. The entry keeps the
code, so it can be searched, copied and exported. While writing, that is a small tag and not a line of
code, as for images (0.18.0). In review the molecule's name is never shown beside it, since the name may be
what is asked.

**The drawing passed a trial in December 2026.** Indigo, a chemistry library from EPAM (Apache 2.0, still
maintained), read the codes of thirteen molecules and placed their atoms in a few milliseconds each, with no
network. Twelve came out clear and in the usual way, cholesterol and ATP among them. Ferrocene did not: metal
complexes stay images. A code that is wrong is refused with a reason.

- **Only its main library is needed,** to read and to place. It makes the app about 15 MB larger on Linux and
  9 MB on Windows. Its own renderer is another 8 to 10 MB, and is left out because the app draws.
- **Weighed against it:** RDKit is as capable, but its .NET packages are several times larger.
  NCDK is all C#, and has had no release since 2021. Writing it ourselves means placing rings that share
  sides, which is the hard part.
- **Its "generic" aromaticity setting has to be on.** Without it, caffeine's usual code cannot be drawn.

**Settled on mockups:** click an atom or a bond, and then pick what to add. The other way tried was to pick a
tool first, as chemistry programs do.

**Settled while building:**

- The names are 1,149 molecules chosen from "chemicals", a free Python package with PubChem's data (MIT). The
  codes that were wrong or odd were put right by hand. Every structure was then compared with an independent
  source: mostly OPSIN, a program from Cambridge that works a structure out from a systematic name, and two
  published lists of molecules. That found butane, pentane, hexane and heptane one hydrogen short, some
  hydrogens in unusual places, and about 70 other names that belong to something else. The other names,
  which the search uses, were read through but not each looked up.
- A molecule built by hand or pasted is recognised, and gets its name.
- The library in the package needs Microsoft's C++ runtime on Windows, so releases build it from its source.
- Rings that bridge each other, as in morphine, come out crowded. The engine's other way of placing
  atoms is no better.

**After the data page,** because it adds nothing to it, **and before the tutorial** like the rest.

*Done when:* with the network off, search for caffeine and click it into a question. Build toluene from a
ring without typing any code. Paste the code for aspirin from Wikipedia and see it drawn. All three show in
the diary and in review, in a light theme and a dark one, and review does not give the name away.

### 0.24.0 — Graphs, constants and the toolbar.

Two things every science uses, and a toolbar with room for them. Both work without the network, and neither
needs a new library.

- **Graphs from a formula:** type `sin(x)/x`, or start from a ready-made curve such as a bell curve, and the
  plot stands in the entry. Up to three curves in one graph, the part of x to show, and names on the axes. The
  app draws it, so it follows the theme and stays sharp. The entry keeps the formula, never a picture.
- **Physical constants:** a panel at the side, like the symbols. Search for "Planck", and a click writes it
  with its unit, to four digits or with all that are known. The values are CODATA's, from 2022.
- **The toolbar in groups:** letters, lists, things to add, and then the science: symbols, graph, constants and
  molecule, each with its name. In a narrow window the names go and the order stays.

While writing, a graph and a constant are small tags, as images and molecules are.

**Settled on mockups:** every tool is one click away. The other way tried put image, graph, constants and molecule
in an Insert menu, which made the bar shorter and each of them a click further.

**Settled while building:**

- One curve in review does not say its formula, since that may be what is asked. Two or more do, under the graph,
  or they could not be told apart.
- A constant is written as an ordinary formula, so other programs show it too.
- Inside a formula, a constant is its value and unit alone.

**Not in it:** a periodic table, and physics diagrams such as circuits. Nobody has missed them yet.

**After the molecules,** whose button the toolbar has to hold, **and before the tutorial** like the rest.

*Done when:* with the network off, draw `sin(x)/x` in a question and give its axes names. Search for "Planck" and
click it into the answer. Both show in the diary and in review, in a light theme and a dark one. Every button of
the toolbar can be reached in the smallest window.

### 0.25.0 — More advanced graphs.

0.24.0 draws y as a function of x. Much of physics needs more than that. The graph window now has six kinds of
graph, all in one release:

- **Curve,** as before, now with logarithmic axes.
- **Polar:** r as a function of the angle, such as what an antenna sends in each direction.
- **Path:** x and y as functions of time, such as an orbit or a Lissajous figure. Small arrowheads say which way.
- **2D map:** a function of x and y in colours, with or without contour lines, such as a potential.
- **3D surface:** the same function as a surface, which is turned with the mouse, in the diary and in review too.
- **Vectors:** a field such as that around a charge. The colour says how strong it is.

**Sliders** in every kind: a letter in a formula, such as the `a` in `sin(a x)`, gets one.

What 0.24.0 settled still holds: the entry keeps the formula and not a picture, the app draws it in the colours of
the theme, everything works without the network, and an ordinary curve is as easy as it was. The rules are in
DESIGN §9.

**No library draws the surfaces.** Measured before it was chosen: the app can draw one itself well within the time
between two pictures on a screen, also without a graphics card.

**Settled on mockups.** Measured points, error bars and fits were on the list and are left out: MATLAB and the
like do them better, and a figure from there goes in as an image.

**After the simple graphs,** which it builds on, **and before the tutorial** like the rest.

*Done when:* with the network off, make one graph of each kind, move a slider, turn the surface, and find all six in
the diary and in review, where the surface turns too, in a light theme and a dark one. An entry with a graph from
0.24.0 looks as it did.

## Finishing

### 0.26.0 — Last settings and polish.

The rest of the keyboard shortcuts (review got its keys at 0.5.0), first-run empty states, and the
final polish over the foundations 0.5.0 laid. Surfaces the settings that have accumulated hardcoded
defaults — session cap, which "keep going" follows, and the ladder if it is exposed at all.

**The two are not the same kind of setting, and the difference decides where validation lives.**
The ladder is a domain value: DESIGN §3 already validates it at construction — non-empty, every
interval `Count > 0` — enforced *now* rather than when a settings UI exists, precisely so this
release adds only the UI that surfaces the resulting error, not the rule. The session cap is the
opposite: it is serving logic in the UI layer (DESIGN §4), so it has no domain rule and must not
acquire one. Whatever bounds it is a UI concern and belongs here.

**Recovery depth** (DESIGN §7) surfaces here too, with a floor: a setting that can reach zero
switches recovery off and brings back the lockout it exists to prevent.

**Settled while building:**

- A session holds 5, 10, 20 or 30 entries. Four choices need no rule for what may be typed.
- The newest 25, 50 or 100 recovery copies are kept, and 25 is the floor.
- The ladder is not a setting (DESIGN §3), settled on drawings.
- Every key is on its button's tooltip. Help lists them all in 0.27.0.
- The arrow keys choose and Enter takes, on every page and sheet, also in a paper and on a figure.

**Before the tutorial,** which points at buttons and pages by name and place. Polishing afterwards would
mean writing parts of it twice.

*Done when:* each new setting is changed, and still holds after a restart. Every page of a new, empty
diary says in a line what it is for. Every page and sheet can be used without the mouse.

### 0.27.0 — Tutorial and guides.

The plan used to be one tutorial of a minute. By now the app also captures from other programs, reads
papers, searches, looks back, and draws molecules and graphs, which no minute can hold. So the first
minute stays short, and the rest is there for whoever wants it.

This is where "intuitive like a new video game, not like default Anki" gets tested on someone who
is not the author. Required before 1.0, because 1.0 is the version handed to a stranger.

**The first start offers three ways in:** the quick start, the full guide, or looking around alone. None
is pressed on anyone, and both guides can be started again from Help.

**The quick start, about a minute.** Four steps: write an entry → see it in the diary → practise it →
meet the daily log.

- **The user writes one real entry, and keeps it.** That teaches by doing and leaves no made-up data to
  clean up.
- **The third step is free practice, not a scheduled review.** The entry is not ready until tomorrow, and
  nothing should fake that. Free practice moves no boxes, so the real gesture — recall, reveal, grade
  yourself — has no consequence. It ends with one honest sentence: *tomorrow it comes back on its own.*
- **The daily log is the pitch, and it cannot be demonstrated.** Seeing the day you learned something come
  back with it takes months. One sentence states the promise; no year of history is faked. Being the only
  tool that does this is the reason a stranger picks it, so it earns the last step.

**The full guide, in chapters.** Each is a minute or two and can be read in any order, stopped, and picked
up later. The whole takes as long as it takes, and its real length is measured before it is printed.

1. Writing: the toolbar, tags, a picture.
2. Science: formulas and symbols, graphs, constants, molecules.
3. Reviewing: ready, Pass and Fail, why it comes back later each time, hiding parts of a figure.
4. The daily log, and looking back.
5. Papers, and entries made from them.
6. Finding things: tags, the filter, search.
7. Quick capture.
8. The keyboard: shortcuts, the arrow keys, and picking text in a paper.
9. Your data: where it is, backups, getting something back.

**A tip the first time a page is opened,** one or two sentences long, such as "Draw a symbol to find it".
Each shows once. One switch turns all of them off.

**A Help page** in the menu: both guides, and a list of everything the app can do that can be searched. Each
line says how, and has a button that goes there. The keyboard shortcuts are here too.

**Rules for all four:**

- **Over the real app, never a slideshow.** Pictures of screens go stale with every release and teach
  nothing. A small panel beside the real buttons is enough, so no tutorial framework is added.
- **A guide leads firmly, and can always be left.** Only what it asks for can be used, and doing it is what goes on to
  the next step. Beside a tip the app works as usual.
- **Nothing nags about what is left.** The quick start says "step 2 of 4", to show how short it is, and a
  finished chapter has a check mark. There is no bar at 25 percent, no reminder of an unfinished guide, and
  no mark on the menu (DESIGN §5).
- **Puff stands on the panel, but the words are the app's.** DESIGN §10 has Puff say nothing and leave while
  a question waits. Both hold: no speech bubble, and the panel is without a bird during practice. While
  Puff is on the panel, the place in the menu is empty, so there is never more than one.
- **One text, one place.** The tips and the Help page share their sentences, so they cannot disagree.
- **It all works without the network,** as the app does.

**Not in it:** videos, a sample diary, and badges for finishing.

**Settled while building** (the rules are in DESIGN §10):

- **The first plan was that nothing is blocked.** Tried by hand, it was too easy to press around and lose the guide. So
  the rest of the app is dimmed and held back while a guide runs, the keyboard too.
- **The full guide waits,** in Help and at the end of the quick start. Two guides in a row would be the manual
  that nobody asked for.
- **Seven tips:** writing, symbols, the daily log, papers, text picked from a paper, search and looking back. A page that is empty already
  says what it is for, so it gives none.
- **That wrong text from a paper can be saved as a picture is said three times:** in the chapter on papers, in Help, and
  as a tip the first time text is picked. Formulas are where text goes wrong, and the button is easily missed.
- **The keyboard has a chapter of its own,** which is done with the shortcuts it speaks of. A list in
  Help is only read by someone who already looks for a shortcut.
- **No length is printed on the full guide.** It has not been measured on someone who has never seen the app.
- **The drawings came first,** and the app follows them. One sentence differs: the box for drawing a symbol is
  behind a button, so the guide says to press it.

**Late,** so that it is written once, about an app that has nearly stopped changing.

*Done when:* someone who has never seen the app writes an entry, practises it and finds the daily log,
with nobody helping, in about a minute. They do one chapter of the full guide, close the app in the middle
of another, and pick it up again from Help. They find in Help how to hide part of a figure. A tip that was
closed does not come back, and with tips off none show.

### 0.28.0 — Memory lane.

"Look back" worked, but everything on it ran into everything else, and it was not inviting to click. It is meant to be a trip
down memory lane, so now it is one: Puff walks a path of days, under a sun and a moon that follow the clock. The rules
are in DESIGN §5.

**Before 1.0,** though it adds nothing the page could not do. It is a page people will remember the app by.

**Settled while building:**

- **Three ways were drawn first:** the diary as a book, a wall of memories, and the lane. The app follows the drawing of the
  lane, except that the lettering is the app's own.
- **The sun moves with the clock.** In the drawing it had four fixed places.
- **The hours are fixed,** the same all year. Following the real sunset would mean knowing where the computer is.
- **One thing at a time on the card.** The day's log first, what was learned that day and "Still with you" when asked for.
- **Puff on foot to two stones away, and flying further.** A longer walk would be a wait.
- **No new package.** The sky, the hills and the walk are drawn in code, as Puff is.

*Done when:* the page is opened in the morning, by day, in the evening and at night, in a light and a dark theme, and every word on
it can be read. Puff walks to the next day and flies to one far away. Everything on it is reached without the
mouse, and fits in the smallest window. With animations turned off in the system, Puff is there at once.

### Gate: storage decision point — before 1.0.0. Decided: JSON stays.

**Not a release.** JSON or SQLite was to be settled against real usage before 1.0.0 commits to the format.
No diary is old enough yet, so made-up ones were measured in December 2026, with 0.27.0. They assume
diligent use: 5 entries of some 1000 characters on each of 230 working days a year, each one reviewed
within days of being ready, 290 log posts, 60 papers and 200 images a year.

| Daily use | Entries | Reviews | `payload.json` | The window shows after | One save |
|---|---|---|---|---|---|
| 1 year | 1155 | 5000 | 3 MB | 1.0 s | 0.06 s |
| 5 years | 5805 | 47 000 | 19 MB | 1.1 s | 0.3 s |
| 10 years | 11 615 | 143 000 | 46 MB | 1.4 s | 0.5 s |

- **Search and lists** answer at once or within a second, at ten years too.
- **Answering a review** was the one thing that could be felt: the window stood still for two saves, half a second at
  ten years. An answer is now one save, on another thread, and the next key is heard at once.
- **Recovery copies** are whole copies, so they take the most room: up to 32 of them, 1.5 GB at ten years.
- **Three times as much,** 35 000 entries and 130 MB, still opens and works, with waits of a few seconds and
  2 GB of memory. The review history is more than half of the file by then.

Measured on a cloud computer with a fast disk, so an older laptop is slower. Look at this again if a real
`payload.json` passes 50 MB. SQLite would then be a second `IEntryStore` implementation with an importer, in a
minor of its own, and 0.4.0's backups and copies, which assume plain files, would be checked against it.

### 1.0.0 — Release.

A written data-format compatibility guarantee built on the format description from 0.4.0. The
golden-file test that has run since 0.2.0 is the evidence; here it becomes a promise. The README with
screenshots that a stranger needs came just ahead of it, in December 2026.

**The app has its name by now,** from 0.21.0: 1.0 is the version handed to a stranger, and renaming a
public product gets more expensive with every user. The code name `StudyDiary` stays whatever the
product is called — namespaces are tedious to rename, a product is not (ARCHITECTURE).

Otherwise nothing new; only the promise that what exists is stable. One sentence is added, for the stranger: the
*Review* button's tooltip, a tip over the first review and the guide say how a review is put together, which only Help
and the README did.

*Done when:* the mouse over *Review* shows how a review is mixed. The first review has a tip that says the same, and the
next one has none. The guide's chapter on reviewing says it too.
A diary from 0.28.0 opens with everything in it, and `pre-upgrade/` holds a copy of it from before.

## The first updates — 1.1.0 to 1.4.0

What came up in the first days of daily use, planned at the end of December 2026. The four are built side by side and
published in this order.

### 1.1.0 — Inse moves to a proper folder.

There is no installer, so the program stayed among the downloads, and a new version became a second file beside the old one.
Now it moves itself, and a new version takes the old one's place. The rules are in DESIGN §10.

**Settled while building:**

- **A welcome asks, not a bar above the diary.** The bar worked, but it was easy to overlook and spoke of paths. Nobody has to
  know what a folder is to press the recommended answer.
- **One question on a first start,** for the folder and the app menu together.
- **The app closes and opens again** when it moves. A program can't delete its own file while it runs on Windows.
- **No version is read from the file that is replaced,** since a Linux program doesn't tell. The settings remember the newest
  version that was in the folder.
- **No new package,** and no updater: it never looks for new versions.

*Done when:* the new file is opened from the downloads and welcomes you and asks once. The recommended answer takes it to its folder, with the old one
replaced, the download gone and the diary as it was, and the Start menu opens the new one. After *Leave it where it is* it doesn't ask
again, and Settings still moves it, also to a folder of your choice. All of it on Windows and on Linux.

### 1.2.0 — Zoom, screenshots while writing, and practice by tags.

Three things that were missing in daily use, and a fourth that came up while trying them.

- **Zoom in the question, the answer and the preview,** each on its own or all together, and where an entry is read, in the
  diary and in a review. 50% to 300%, remembered on the computer (DESIGN §10).
- **A screenshot wherever words are written,** as quick capture has.
- **Free practice by tags,** chosen where practice starts. An entry with any of them comes, and the list keeps its filter.
- **A tag is found by typing,** in the filter and where practice starts, and by its bare name in the box over the list.

*Done when:* an entry with several formulas and a picture is written and read at a size that suits it. A part of the screen
goes straight into a new entry. Practice is started on two tags without touching the list's filter.

### 1.3.0 — Puff's outfits and dances.

- **Twenty outfits for Puff,** twelve for any time and eight for holidays. A festive one is worn by itself from three days before to
  three days after, and so is the birthday one, on a day you choose. It can be changed by hand, or turned off.
- **Three dances:** disco after 10 reviewed entries, happy feet with a throw of confetti after 20 and every 10 after that, and the
  Puff dance under falling confetti when nothing is left. They celebrate what was done and never count what is left (DESIGN
  §5). The dances and the confetti can each be turned off.
- **Reviews no longer start with a round of two entries,** which 0.6.0 had brought in.
- **Puff is in the tip over the first review,** and in the guide's chapter on reviewing, but not at an ordinary question.

*Done when:* an outfit is chosen and Puff wears it wherever it shows. With the computer's date near a holiday, the festive
one is on by itself. A review with many entries ready starts with a full round, and Puff dances at its stops, unless that is
turned off.

### 1.4.0 — A calmer daily log.

The page showed ten days of text at once. Now it is one day at a time, and reading on is a book with pages to turn. The
rules are in DESIGN §8.

**Settled while building:**

- **A few lines are written on the page itself.** A picture or a formula takes the words along to the writing sheet.
- **All days are a page of their own,** with only the written ones on it, so the day on the page has nothing beside it.
- **The book always has the same pages,** whatever the window's size, and grows and shrinks with it.
- **A day longer than a page goes on on the next one,** and one that fits is never split.
- **No new package, and nothing new is saved.** Where someone was in the book is forgotten when it closes.

*Done when:* the page opens on today, with room to write and nothing else asking for attention. Any earlier day is a few clicks
away. The book reads from a chosen day to today, also over a day that is longer than a page.

# Beyond 1.0 — directions

> Speculative and unordered beyond the first few items. Precise sequencing eighteen months out is
> fiction; this is a menu with dependencies attached, so that when the time comes the choice is
> informed rather than improvised.
>
> **SemVer past 1.0:** MAJOR is reserved for breaking changes. For a local-first desktop app that
> means a data-format break old versions cannot read, or removing a capability users depend on.
> New features are minors indefinitely. Expect to sit on 1.x for a long time, and treat reaching
> 2.0 as a decision, not an achievement.

## The filter

Every idea below was tested against four questions, and any future idea should be too:

1. **Does it survive DESIGN §5?** No streaks, no counters of what you owe, no guilt. Sharp
   version: **can the number go down?**
2. **Does it survive DESIGN §2's invariant?** Content type and review shape must never change how
   often something is shown.
3. **Does it survive the maintenance rule?** A dependency you cannot fix yourself, on a five-year
   horizon, is a liability regardless of how good it is today.
4. **Does it earn its complexity for one person studying alone?**

## Moved past 1.0 — planned in detail, not scheduled

Four things once planned before 1.0. They serve other people more than the person who uses this app
every day, and the PhD edition took their place in December 2026. The planning is kept, because it
is done.

### Review shapes made explicit

Card vs Note becomes a real axis instead of the title-as-prompt shortcut from 0.1.0 (DESIGN §2).
This adds the first enum the *user* can see; the pinned-integer rule was already due at 0.1.0, not
here.

**Absent must read as Card, and this is the first time that choice has a wrong answer.** Entries
written before it used title-as-prompt, which *is* a Card; if absent defaults to Note, every
entry ever written silently changes how it is presented. Scheduling is untouched either way —
DESIGN §2's invariant guarantees that — which is exactly why it could ship unnoticed.

**Open before building this:** whether Notes should ever allow a pure re-read mode, against the
current recall-first default (DESIGN §12). This is the release that forces it.

### Local profiles

Video-game/Netflix picker, default profile so a solo user never thinks about it, per-profile data
isolation (DESIGN §6). No passwords.

**The picker must not imply a boundary that does not exist.** With no passwords, anyone who can
open the app can click another profile and read its DayLogs. DESIGN §8 makes shipping without
encryption conditional on saying so: one line of explanatory text when a profile is created, and
**no lock icons, no padlocks, no "private" labelling anywhere in the picker.** That is the promise
this release either keeps or breaks — implying a boundary that isn't there is worse than not
having one.

The picker reads `profile.json` only, never the payload (DESIGN §7), which is what keeps it
working unchanged if encryption ever arrives.

**Open before building this:** the on-disk layout for multiple profiles. Most of it is settled:
profiles are sibling folders, since the pre-restore copy lands beside them (DESIGN §7), and the
default profile has lived at `profiles/default/` since 0.1.0 (ARCHITECTURE). What remains is how
further profiles' folders are named and how the picker finds them. Where app-wide settings live
was settled before 0.4.0, which needed a home for the backup folder; check that the answer still
holds with several profiles.

**Waiting for this release, because they need more than one profile:**

- **"Add as a new profile"** — creates a profile from a backup, leaving everything else alone. It
  joins the question 0.4.0 already asks when a file is brought in.
- **Restore checks that a copy belongs to its profile.** With one profile the mistake cannot
  happen; with several it can.

The single-copy lock from 0.4.0 is already per profile, and backups already carry the profile
in their layout, so neither changes here.

### Share entries

Making a share file: entries and tags only — no box state, no review history, and **never
DayLogs or papers** (DESIGN §7). What goes in is chosen with the tag and date filters from 0.6.0, so "my
thermodynamics entries from this term" is one dialog rather than a manual selection.

Reading one ships here too: a share file adds entries to the current profile, because it has no
profile to be, so it offers neither "restore" nor "add as a new profile". It is the third answer
to the question 0.4.0 asks when a file is brought in. Making and reading belong in one release,
since a format nobody can produce is not a feature. Everything this needs already exists: tags
from 0.3.0, the filters from 0.6.0, and the file picker from 0.4.0.

**The UI rule is the load-bearing part.** Entries-only is what the share button *does*, never a
checkbox on the backup dialog, because "I unticked the wrong box" is how someone mails out their
journal.

**No "export for an older version" option, deliberately.** A share file is read and never written
back, so an older app imports what it understands, skips what it does not, and says so (DESIGN
§7). The sender keeps everything either way, and nobody has to know which version the recipient
runs.

**Open before building this:** the two questions DESIGN §12 has been holding — whether a share
carries its entries' attachments, and what creation date an imported entry gets.

### macOS packaging

GitHub Actions matrix completing the third release target. macOS needs notarization and therefore
a Mac runner, which is why it trails Linux and Windows (ARCHITECTURE). **`osx-arm64` is the
build that matters**; `osx-x64` only if someone asks.

## 1.x — deepening what exists

**FSRS scheduling — the first thing after 1.0, and the highest single value.** The one change that
measurably improves retention per minute studied. `IReviewScheduler` exists precisely for this, so it
is a swap, not a rewrite. Ships alongside Leitner rather than replacing it: the user picks, and
existing box state maps onto initial FSRS parameters. Requires full review *history* — which is
why 0.1.0 records every outcome from the first release.

Note the open question that lands with it (DESIGN §12): `boxBefore`/`boxAfter` are stored, but
nothing records *which ladder* was in effect. Probably fine, since FSRS cares about outcomes and
dates rather than intervals — but it is unexamined, and this is the feature that examines it.

**Cloze deletion.** `The {{muon}} has a mass of {{105.7 MeV}}` generates recall prompts from a
single body. A genuine third **review shape**, so it belongs in the domain alongside Card and Note
— an additional member on the enum that explicit review shapes introduce, with a pinned integer
like the rest.

Scheduling is already settled: one entry, one ladder, whatever the prompt count (DESIGN §2). So
what this adds is rendering and interaction, not a scheduling change — which is most of why it is
cheap. It inherits a stated cost, though: failing one blank returns the whole entry to box 1,
including the blanks you know. The answer to that is a smaller entry, which is why the split
suggestion below wants to exist first.

**Gentle handling of repeatedly-failed entries.** An item failing five times running is not a
discipline problem; it is usually one entry trying to hold three facts. Rather than Anki's
punitive leech suspension, offer: *would you like to split this?* Diagnostic, not disciplinary.
DESIGN §2 names splitting as the answer to one-ladder's cost and DESIGN §5 rejects per-box
distribution charts because the diagnosis belongs on the entry rather than in a chart — so this
is where that signal surfaces. **Before cloze**, which multiplies the failure mode it addresses.

**Encryption-at-rest and an optional per-profile password.** Deferred, not rejected (DESIGN §8 and
§11), and **demand-gated rather than ordered**: reopen if a real user asks, not preemptively.
Nothing is built or maintained for it now. What keeps the door open costs nothing — DESIGN §7's
header/payload split means `payload.json` becomes ciphertext and the `encryption` field says so,
with neither file changing shape. Two constraints come with it and are not incidental: profile
names stay plaintext so the picker works without a password, and attachments stay plaintext
because they are read on demand rather than with the payload. Encrypting those is a separate
problem with its own answer. Shipping this is what turns the stated non-boundary between profiles
into a real one.

**Extra ladder steps.** DESIGN §11 calls this trivial and it nearly is — the ladder is data, so
adding a rung is a one-line change and the scheduler asks the ladder for its own length. The part
that is not trivial is what it does to history: `boxBefore`/`boxAfter` become numbers whose
meaning depends on a ladder nobody recorded. Blocked on the same open question as FSRS above, and
cheap once that is settled.

**Entry linking and backlinks.** Wiki-style `[[references]]` with a backlinks panel. Turns a pile
of notes into a navigable structure without adding a graph database — links are just markdown,
resolved at render time. What makes the app usable as a *thinking* tool over five years rather
than only a drilling tool. Deliberately not a "graph view"; the visual is the least useful part.

**Tag hierarchy.** Nesting `#physics/thermodynamics` under `#physics`, plus saved filters. Beware:
per-subject *ladders* would violate DESIGN §2.

**More from papers.** Highlights and notes kept on the page itself, reading a Zotero library's exported
file rather than one pasted entry at a time, and references written out as a list for a thesis.

**Interop: import.** Anki `.apkg` import, markdown-folder import, CSV. The export half, which
matters more, shipped at 0.4.0: it is the data-portability promise made real, and it is what lets
a user leave. An app that is easy to leave is one people trust enough to stay in.

**Accessibility and internationalization.** Screen-reader labels, font scaling, high-contrast and
dyslexia-friendly options, string externalization. Boring, permanent, and the sort of thing that
never gets done if it is not written down.

## 2.0 — the architectural break: sync and mobile

These two are one project, and they are the reason a 2.0 exists at all.

**Sync without a server.** The same entry reviewed on two machines, in two different boxes — which
wins? The local-first answer is a user-owned folder (Syncthing, Dropbox, a USB stick) plus real
conflict resolution, not a service. Requires per-entry review history with timestamps and device
identity.

**Know what the early history does and does not buy.** Review events recorded from 0.1.0 carry
`reviewedOn` as a whole-day `DateOnly` and no device identity, because there is no clock in the
domain and there are no devices yet. Complete enough to train FSRS, *not* complete enough to
resolve "which machine reviewed this first" within a single day. Sync will add richer events from
the release that introduces it, and must treat older events as unattributed rather than assuming a
device. A known limit, not an oversight to be fixed retroactively — it cannot be.

**Mobile.** Avalonia targets iOS and Android from the same codebase, and reviewing on a phone in a
queue is where spaced repetition actually gets done. The single largest multiplier on whether the
app gets used — and worthless without sync, which is why they are one release. Expect the UI layer
to need genuine rework; a review screen designed for a mouse is not one designed for a thumb.

Together these force schema changes old versions cannot read. That is what a major version is for.

## 3.0 and beyond — genuinely open

**Handwriting and stylus input.** For mathematics the most natural input there is, and no LaTeX
palette closes the gap with writing a derivation by hand. Tablet-dependent, heavy, and possibly the
thing that makes the app irreplaceable for a physicist.

**Visual WYSIWYG maths editor.**

**Plugin or extension API.** Tempting and probably wrong: a plugin surface is a permanent
compatibility contract maintained by one person. Revisit only if there is a real contributor
community, and prefer "the file format is open and scriptable" as the extension story instead.

**A local language model** for suggesting cloze splits or catching a vague prompt. Only if fully
local, fully optional, and never generating entries wholesale — *writing the entry is the first
exposure*, so an app that writes your notes for you has removed the part that does the learning.
Assistive, never generative.

## Explicitly rejected

- **Streaks, XP, daily goals, leaderboards, badges.** Direct violation of DESIGN §5. They
  manufacture exactly the debt and shame this app is structurally designed to be incapable of.
- **Cloud accounts and hosted sync as the default.** Optional self-hosting is a different
  conversation; a default server is not.
- **Any telemetry, including "anonymous usage to improve the product".** The promise is worth more
  than the data.
- **Social features** — shared progress, following other users, public profiles. Wrong audience,
  wrong philosophy, permanent moderation burden.
- **AI-generated decks from arbitrary text.** Undermines the premise and produces cards nobody
  understands.
- **A deck marketplace or store.** Import/export of an open format is the whole benefit with none
  of the platform obligations.
- **Ads anywhere in the binary.** A passive donation link on the website is acceptable; nothing
  inside the app.
