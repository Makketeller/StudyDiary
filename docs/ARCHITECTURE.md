# Architecture

> Stack, project layout, development environment, and the code rules that make DESIGN.md's
> invariants structural rather than remembered. Changes when the code does.
>
> **Reference rule:** this file cites DESIGN.md **with** section numbers, because DESIGN changes
> rarely and its numbering is stable. DESIGN.md and ROADMAP.md may point back at this file, but
>  **never with a section number** — this file renumbers whenever the code moves.
> It points at nothing else: not ROADMAP.md, which changes per release, and not STATUS.md, which
> changes every session.
> If a rule here can only be stated with a release number
> attached, the rule belongs in ROADMAP.md.

---

## 1. Stack (verified 2026-08)

- **.NET 10** — current LTS (SDK 10.0), supported to **November 2028**. LTS chosen deliberately
  for DESIGN §1's longevity principle: three years of patches, no forced churn.
- **Avalonia 12** — current major; scaffolded from the `Avalonia.Templates` package on the **12.1.x**
  line. Deliberately not pinned to a patch here, so a routine bump doesn't make this file wrong.
  Note: Avalonia 12 carries breaking changes vs 11 — renames, data-validation handling moved to the
  base `Control`, obsolete APIs removed. **Ignore Avalonia-11-era tutorials.**
- **Persistence: JSON via `System.Text.Json`** — in the BCL, so no dependency. **Two files per
  profile**, a plaintext `profile.json` header and a `payload.json` blob, plus an `attachments/`
  folder for images and a `papers/` folder for PDFs; `schemaVersion`, Guid ids, atomic
  write-then-replace. DESIGN §7 has the shape and the argument for two files rather than one. SQLite is **not a scheduled migration**: if
  it ever lands it arrives as a second `IEntryStore` implementation behind the existing interface,
  and the access approach (raw `Microsoft.Data.Sqlite` vs an ORM) gets weighed against the
  dependency-cost rule at that point, not now.
- **Markdown: Markdig** — reads markdown into a tree and draws nothing. No dependencies of its own,
  BSD-2-Clause, in use since 2016. Two classes name it (§6), so replacing it is a change to those.
- **Formulas: RaTeX** — lays out LaTeX and mhchem. The engine is a native library written in Rust;
  `RaTeX` calls it from .NET and `RaTeX.Avalonia` draws the result with the KaTeX fonts, all MIT or
  OFL. It is young: 1.0.0 is from October 2026, and the .NET part has one author. It was chosen all the
  same because nothing else for Avalonia draws `\ce` (DESIGN §9). `FormulaReaderShould` holds what an
  entry is promised, so a new version that breaks it fails a test. Before it was taken in, 150,000
  random formulas and ones nested 10,000 deep were tried: each was drawn or refused, none ended the
  app. Neither library imports a network function.
- **PDFs: PDFium** — the engine Chrome draws PDF pages with, a native library in C++. Google publishes no
  builds, so the app takes those of `bblanchon.PDFium.Linux` and `.Win32`, packages with the library and
  no code, and calls the functions it needs itself (§6). BSD-3-Clause and Apache-2.0. The
  builds are the ones without JavaScript, so a script in a PDF never runs. DESIGN §13 has the choice and
  its costs. **Its version goes up at every release.** Then check that it still needs nothing installed
  and imports no network function: `objdump -p pdfium.dll | grep "DLL Name"` gives only `KERNEL32`,
  `ADVAPI32`, `GDI32` and `USER32`, and `nm -D --undefined-only libpdfium.so` has no `socket`, `connect`
  or `getaddrinfo` (checked 2026-12, 162.0.8230).
- **Molecules: Indigo** — reads SMILES codes and places the atoms, a native library in C++ from EPAM,
  Apache-2.0 and still maintained. Only the main library of the package `Indigo.Net` goes into the app,
  15 MB on Linux and 9 MB on Windows. Its renderer and its .NET code are left out: the app calls the functions
  it needs itself and draws the lines (§6). RDKit does as much and is several times larger, and NCDK is all C#
  but has had no release since 2021. It imports no network function, looked up as for PDFium (checked 2026-12, 1.49.0).
  **A new version may write other codes** for the same molecule, and `KnownMoleculeShould` then fails: the codes
  in `molecules.txt` have to be written again with it.
- **Solution format: `.slnx`** — the newer XML solution format, default in .NET 10. Some tooling
  still expects the older `.sln`; if a tool can't find the projects, this is a prime suspect.
- **Internal/code name: `StudyDiary`** — solution, projects, namespace root and the data folder. The
  *product* is called Inse (DESIGN §10), and so is the file people download: `AssemblyName` in App's
  project. Deliberately allowed to differ: renaming namespaces is tedious, and moving diaries is a risk.

Not locked forever: challenge every heavy dependency against the standard library and long-term
maintenance cost — and against licence compatibility, since GPLv3-or-later (DESIGN §1) rules out
proprietary and licence-key components outright. But the items above are settled; don't
re-litigate without a reason.

---

## 2. Project layout

Separation of concerns is enforced by the **compiler**, not by discipline: a project can only
reference what it explicitly declares, so `StudyDiary.Domain` having no reference to Avalonia or to
any storage library makes it *physically incapable* of depending on them.

```
StudyDiary.slnx
├── src/
│   ├── StudyDiary.Domain      class library — Entry, DayLog, Paper, scheduler. No UI, no I/O.
│   ├── StudyDiary.App         Avalonia shell.        → references Domain, Data
│   └── StudyDiary.Data        IEntryStore, JSON, backup, migrations. → references Domain
└── tests/
    ├── StudyDiary.Domain.Tests  xUnit.                            → references Domain
    ├── StudyDiary.App.Tests     view models, never views.          → references App
    └── StudyDiary.Data.Tests    round-trips a saved profile folder. → references Data
```

**Dependencies point inward, toward Domain, always.** Domain references nothing of ours, and
nothing of anyone else's beyond the BCL.

`StudyDiary.Data` and `StudyDiary.Data.Tests`
are scaffolded in the first release, since the thin slice persists.
`StudyDiary.App.Tests` arrives with App's first rule.

**Namespaces mirror the projects**, with `StudyDiary` as the root, and Domain is subdivided by
concern — `StudyDiary.Domain.Scheduling` holds the ladder, the interval and the scheduler;
`StudyDiary.Domain.Entries` holds `Entry` and `DayLog`; `StudyDiary.Domain.Papers` holds `Paper` and
the reading of BibTeX. Keeping the subdivision is
worth the small friction: it is the cheapest available signal that a type has wandered into a
neighbourhood it doesn't belong in. An `Entry` names its paper by id, in a `Source`, so neither of
those two references the other. `Entries` referencing `Scheduling` is expected — an entry
holds its own `ReviewState`. The reverse would not be: `Scheduling` never names a type from
`Entries`, which is the same rule the scheduler's signature already enforces.

---

## 3. Development environment & cross-platform release

**Dev machine: Fedora (Linux).** Local commands in notes assume `dnf` and Linux paths. This is a
dev-machine fact, not a scope narrowing (DESIGN §1).

**Editor: VS Code + the official Microsoft C# extension.**

- VSCodium was tried first and **does not work** for C#: Microsoft's C# extension and C# Dev Kit are
  licensed only for official VS Code builds and are not published to Open VSX. Without a language
  server there is no IntelliSense, no hover docs, no live diagnostics. Third-party options exist
  (SharpLsp — MIT, promising but 0.x/alpha as of 2026-07; community forks; the official
  `roslyn-language-server` wired up by hand). Recorded so future-us doesn't repeat the search.
- **C# extension only — not C# Dev Kit.** Dev Kit carries VS-Community-style license terms, expects
  a Microsoft sign-in, and bundles IntelliCode AI completion. None of that is needed; the C#
  extension alone provides the Roslyn language server and debugger.
- VS Code telemetry is set to `off` (`telemetry.telemetryLevel`). Unlike Rider's free
  non-commercial license, which cannot opt out of usage statistics, VS Code's is switchable.

**Release targets: Windows, macOS, Linux** (DESIGN §1). The app code is fully cross-platform from
one codebase; nothing platform-specific exists in Domain.

**Runtime identifiers.** `linux-x64` and `win-x64` from the first release. macOS needs **`osx-arm64`
first** — every Mac sold since 2020 is Apple Silicon — with `osx-x64` optional and only if someone
asks. `linux-arm64` and `win-arm64` are unscheduled; each is one more `dotnet publish` line if a
user ever turns up needing one.

### No installer on Windows or Linux — a decision, not an omission

A self-contained single-file executable already opens on double-click on Windows with no runtime, no
installer and no admin rights. SmartScreen shows "Windows protected your PC" only for files carrying
the downloaded-from-the-internet marker — copied by USB or network share there is no prompt at all,
and downloaded from GitHub it is one click through *More info → Run anyway*.

**Code signing is rejected on value.** *(Figures checked 2026-07; the conclusion is meant to survive
them moving.)* Certificates run a few hundred dollars a year and are capped at short, roughly annual
lifespans, so it is a permanent subscription rather than a purchase; and EV certificates no longer
bypass SmartScreen on first download, so paying does not remove the warning anyway. A recurring cost
forever, to soften one click on a free app, is the wrong trade — and it stays the wrong trade unless
signing starts actually removing the prompt. The README explains the click instead.

On Linux a browser never keeps the permission to run, so a bare file needs a terminal before its first
start. **The Linux file is therefore packed in a `.tar.gz`,** which keeps the permission. GNOME's file
manager unpacks it on a double click and starts the program on another (tried in GNOME 46, 2026-12).
The app then makes its own menu entry and moves itself to a proper folder (§6). Flatpak and `.rpm` would do both as well, and each is one more
thing to maintain.

**macOS is the exception.** A `.dmg`/`.pkg` needs Apple notarization, which requires a Mac, so
cross-compiling from Fedora is not enough. Expected approach: GitHub Actions with a macOS runner
doing that one job, while the Linux and Windows binaries are plain `dotnet publish` output from any
runner.

### Tests and releases on GitHub Actions

GitHub runs two workflows, files in `.github/workflows/` that say what to do and when.

- **`tests.yml`** runs every test on Linux and on Windows, for each pull request and each merge to
  `main`. It also fails if anything but `TimeProvider` reads the clock (§4).
- **`release.yml`** is started by hand. It runs the tests, builds both files and leaves a *draft*
  release. Publishing stays a person's decision, because a published file can't be taken back from
  whoever downloaded it.

**The formula engine's Windows library is built by the release workflow,** from the same pinned source,
lock file and compiler as the one in the package. That one needs `VCRUNTIME140.dll`, which a fresh
Windows lacks, and the promise is nothing to install. Shipping Microsoft's file beside a GPL app is a
licence question; one compiler switch, `crt-static`, puts the few functions needed inside the library.
`packaging/windows/build-ratex.ps1` does it and stops if the result still needs the file. The formula
tests then run against it. A local build on Windows uses the package's own library.
`packaging/windows/build-indigo.ps1` does the same for molecules, with CMake's `MultiThreaded` runtime.
That build takes over ten minutes and the formula one over a minute, so GitHub keeps each finished
library until its script changes, and builds it anew if a week passes without a build needing it. The
checks and the tests of both run either way.

**`packaging/THIRD-PARTY-NOTICES.txt` goes with every release,** because the licences of what is inside
the files ask for it. A new dependency adds its own text.

A release built this way comes from committed code on a clean machine, not from whatever happened to
be on a laptop. The version is read from `StudyDiary.App.csproj`, so it is written down once.

---

## 4. Domain code conventions

These follow from DESIGN's decisions. They exist so the invariants are enforced by types and
signatures rather than by remembering.

### What Domain is not allowed to know

DESIGN §2 calls the decoupling of content, review shape and scheduling *the core architectural rule
of the whole app*. A rule that load-bearing should not depend on anyone remembering it. Each item
below names something Domain must not learn, and the mechanism that stops it learning.

**The clock.** "Today" and the actual review date arrive as *parameters*. A method that calls
`DateTime.Now` internally can only be tested by changing the system clock; a method that takes a date
can be tested for any date, instantly. This is what makes DESIGN §3's determinism claim literally
checkable. Forbidding it in Domain only works if it is *allowed* somewhere, or the app can't run:
that somewhere is a single `TimeProvider` (BCL since .NET 8 — no dependency) resolved once in App
and passed down, with `Today` derived from it as a `DateOnly` in the user's local timezone
(DESIGN §4). **No other line in the codebase calls `DateTime.Now`, `DateTime.Today` or
`DateTimeOffset.UtcNow`** — that is a grep, which makes it an enforceable rule rather than an
intention, and `tests.yml` runs that grep on every pull request.

**What an Entry is made of.** DESIGN §2's invariant — content type and review shape have *zero*
effect on scheduling — is enforced by the scheduler's **signature**, not by care. The shape,
whatever the method ends up called:

```csharp
ReviewState Advance(ReviewState current, ReviewOutcome outcome, DateOnly reviewedOn, LeitnerLadder ladder);
```

It receives box state, an outcome, a date and the ladder. It is **never handed an `Entry`**, so it
cannot read a review shape or a body, and therefore cannot branch on either. Put `Entry` in that
signature and the invariant reverts to discipline — which is the thing this file exists to prevent.
`ReviewState` holds scheduling state and nothing describing content.

The same signature buys DESIGN §2's *one entry, one ladder* rule for free: a scheduler that cannot
see an entry cannot be told the entry generated three prompts, so per-prompt scheduling is not
something a future cloze feature could introduce by accident.

(Whether the ladder arrives as a parameter or as a constructor dependency is taste. What is not
taste: it arrives from outside, and the scheduler never reaches for a static.)

**Tags.** DESIGN §2 states they must never reach the scheduler, since a per-tag ladder would make how
often something is shown depend on its subject. Same mechanism as above — tags live on `Entry`, and
the scheduler never sees an `Entry`.

**Filtering, and the session cap.** Both are *serving* concerns and live in the UI layer (DESIGN §4).
The domain never learns that filtering exists, and the session cap has no domain type and no domain
validation — it must not acquire one later just because a settings screen appears. Contrast the
ladder, which is a domain value and *does* validate at construction (below); the difference is that
one is a rule about correctness and the other is a preference about pacing.

**Whether a rep was practice or scheduled.** Free practice is enforced by *absence*: it simply does
not call the scheduler (DESIGN §4). `isPractice` is a field on the **persisted review event** and
appears nowhere in Domain — not as a parameter, not as a property, not as an enum member. Second
grep. If a `LeitnerScheduler` ever branches on it, enforcement-by-absence has been thrown away.

**That files exist.** Domain references neither `System.Text.Json` nor `StudyDiary.Data`; migration
code lives in Data behind `IEntryStore` (DESIGN §7). This one is enforced by the reference graph in
§2 and needs no vigilance at all.

**Not on the list: identity.** `Entry.Create` calls `Guid.NewGuid()`, which is ambient in the same
shape as a clock and is allowed anyway. The rule above is not "Domain touches nothing ambient", it
is that DESIGN §3's determinism claim must stay checkable: two people applying the same rules to
the same history and ladder compute the same next review date. No scheduling input derives from an
id, so a fresh Guid cannot move a date. A clock can, which is the whole difference. The narrower
test — *could this value change what the scheduler returns?* — is the one to apply to anything
ambient that turns up later.

### Types: `record` vs `class`, and the equality trap

**Value objects are `record`; entities are `class`.** The test is: *is this thing defined by its
contents, or by its identity?*

- **`record`** — interchangeable data. Two instances with equal contents *are* the same thing.
  → `ReviewInterval`, `LeitnerLadder`, `ReviewState`.
- **`class`** — has an identity that persists while contents change. Two entries with identical text
  are **different entries**; editing an entry's text leaves it the same entry.
  → `Entry`, `DayLog`, `Paper`.

Getting this backwards is a real bug, not a style preference: a record-typed `Entry` would report two
distinct entries as equal whenever their text matched, and they would collide in sets and
dictionaries.

**A profile is not a Domain entity.** The profile header is a Data-layer type: the picker reads
`profile.json` and never opens the payload (DESIGN §7), and nothing in Domain needs to model a
profile to schedule, review or write anything. If that changes, it changes with a reason recorded.

**Types are `sealed` unless something is designed to derive from them.** Sealing is the default
rather than an optimisation: it keeps an inheritance hierarchy nobody designed from appearing, and
for records it removes a genuine footgun — compiler-generated record equality compares the runtime
`EqualityContract` as well as the members, so a derived record is never equal to its base even with
identical contents. Sealing makes that question unaskable.

**A `record` holding an `ImmutableArray` must override `Equals` and `GetHashCode`.** Compiler-
generated record equality calls `EqualityComparer<T>.Default` on each member, and for
`ImmutableArray<T>` that is **reference equality on the underlying array** — so two ladders with
identical contents compare *unequal*, which is exactly what a record is supposed to make impossible.
Fix: override `Equals` using `SequenceEqual`, and `GetHashCode` by folding the elements through the
BCL `HashCode` struct. Any future record with an array-shaped member inherits the same obligation.

**Domain values are immutable; state transitions produce new values.** A review does not mutate an
entry's state — it returns a new `ReviewState` (`with` expressions make this cheap), so a
half-applied transition is not a state the type system permits. This is *not* what protects free
practice from corrupting the schedule: that guarantee is absence (DESIGN §4), and immutability is
the second layer behind it, not the first.

**Validation belongs in `init` accessors, not in the constructor body.** A `with`
expression does not call the primary constructor: the compiler generates a protected
copy constructor, `with` invokes that, and then assigns through each property's `init`
accessor. So a check written in the primary constructor body is bypassed by exactly the
operation the paragraph above encourages —
`LeitnerLadder.Default with { BoxIntervals = default }` produces an invalid ladder and
throws nothing. The fix has two halves, and the second is easy to miss. Declaring the property
explicitly in the record body does suppress the synthesized one — but it also leaves the
primary constructor parameter assigned to nothing, which the compiler reports as
**CS8907** (*"Parameter 'Count' is unread"*). That is a warning, not an error: the build
succeeds and every instance silently carries the type's default value. So the parameter
must be read explicitly in a field initializer, and the rule then has two entry points —
construction and `with` — which is one rule too many to write twice. Factor it into a
private static that both call:

    private readonly int _count = Validated(Count);   // primary constructor
    public int Count
    {
        get => _count;
        init => _count = Validated(value);            // with-expression
    }
    private static int Validated(int count) { ... }

The copy constructor copies the backing field directly, which is correct — it was
validated when first set. Any future record with a validated member inherits the same
obligation, including a round-trip test that a constructor argument survives to its
property. That test is the only thing that catches CS8907 becoming a silent default.

**An enum-typed member is validated too.** An enum is an integer underneath, so
`(ReviewOutcome)99` is a legal C# value that names no member, and nothing stops it unless
something checks. A record with an enum member checks it with `Enum.IsDefined`, through the same
two entry points. A `switch` over that member keeps its discard arm anyway: the compiler asks for
one, and it now guards a state that construction already forbids. The round-trip test for an enum
member uses a member other than the one pinned to 0, since 0 is what a silent default produces.

### Dates and time

**Whole-day dates use `DateOnly`, never `DateTime`.** DESIGN §3 says scheduling is whole-day; using a
type with no time-of-day and no timezone makes that structurally true instead of a comment someone
can violate.

**Entities carry two creation dates, and both are stored.**

- `CreatedOn` — a `DateOnly`. The calendar day the entry was written, in the user's local timezone at
  the moment of writing. This links an Entry to a DayLog (DESIGN §8) and feeds any date arithmetic.
- `CreatedAt` — a `DateTimeOffset`. Display and stable ordering only (newest-first browsing needs to
  break ties within a day). **Never read by scheduling.**

`CreatedOn` is **stored, not derived from `CreatedAt` at read time.** Deriving it would mean the day
an entry belongs to could shift when the user travels or the machine's timezone changes — an entry
written at 23:40 could silently move to the next day and lose its DayLog link. The offset in
`CreatedAt` is retained for the same reason: it records *what the clock said where the user was*,
which is the fact a diary wants.

A DayLog carries the same pair for the same reasons (DESIGN §8): a created-day that decides which day
it belongs to, and a timestamp that orders posts within that day. The two can disagree on purpose: the
day is settled when writing starts and the timestamp when it is saved, so a post finished past
midnight stays on the day it is about.

**`Entry.ModifiedAt` is a nullable `DateTimeOffset`,** null when the text was never edited (DESIGN
§2). `Entry.Edit` is the only way to change the text, and it sets the timestamp in the same call,
so the two cannot drift apart. A review does not touch it.

### Tags

**A tag is a value: `Tag`, a sealed record holding one name.** It refuses what could not be typed
back into a tags box: a blank name, white space, a comma, or a leading `#`, which is decoration and
never part of the name. Its equality ignores case (DESIGN §10), so it overrides `Equals` and
`GetHashCode`, and everything that compares tags, the filters included, gets that rule from the
type.

**`Entry.Tags` is an `ImmutableArray<Tag>` without repeats,** in the order they were given. A repeat
is dropped rather than refused, because a set that holds a tag twice says nothing that holding it
once does not. `Entry.SetTags` replaces them all and touches nothing else, `ModifiedAt` included.

### The ladder and the scheduler

**Ladder intervals are `ImmutableArray`, not `IReadOnlyList`.** `LeitnerLadder.Default` is a single
shared static instance; `IReadOnlyList` is only a read-only *view*, so anyone holding the original
`List` reference could mutate the default ladder process-wide. Ships in the BCL — no new dependency.
(Note: `.Length`, not `.Count`; and `default` of an `ImmutableArray` wraps a null array that throws
on first use.)

**Value objects validate on construction, and validation lives where the rule is uniform.**
`LeitnerLadder` rejects a `default` or empty `BoxIntervals`, a null interval, and any interval
with `Count <= 0`. `ReviewInterval` permits `Count >= 0`, rejecting only negatives (DESIGN §3),
and rejects a `Unit` that names no member. All of it follows the two-entry-point pattern above.

The split is not arbitrary. `ReviewInterval` is a general span of whole days, months or years, and
zero is arithmetically meaningful on a span — `AddTo` simply returns the same date. Positivity is a
property of a *rung*: a box you wait zero days in is not a box. Putting the rule on the wrong type
either forbids a legal value or lets an illegal one through, and both look like style choices when
they are not. The `default` check is not paperwork either: without it, an uninitialised ladder throws
somewhere far from where it was constructed.

Enforced at construction, because that is where an invalid ladder can come to be. No setting changes the
ladder (DESIGN §3), so only code ever meets the error.

**Box-number ↔ index translation lives on `LeitnerLadder.IntervalForBox(box)`**, not in the scheduler.
Boxes are 1-based, the array is 0-indexed; box numbering is the ladder's own concept, so the
scheduler never writes `- 1`, and range validation gets a natural home.

**The ladder is the single source of truth for its own size and its own rungs** (DESIGN §3). Two
consequences, both code rules rather than preferences:

- **The top box is the ladder's length (`MaxBox`), never a literal `5`.** A hardcoded cap would make
  a sixth box silently unreachable, breaking the promise that adding a rung is a one-line change.
- **The fail path looks up box 1's interval rather than hardcoding a day.** Numerically identical
  today — that is precisely the point. It stays correct when the ladder changes.

**No `Week` interval unit.** A week is exactly 7 days with no calendar subtlety, so `(1, Week)` and
`(7, Day)` behave identically but compare **unequal** under record value-equality — two encodings of
one value, which leaks into tests, settings comparison and serialization. `Month`/`Year` genuinely
cannot be reduced to days (the conversion depends on the date), so they stay. Box 2 is `(7, Day)`;
rendering that as "1 week" is a UI formatting concern.

**The scheduler sits behind an interface** (`IReviewScheduler`), testable with no UI and no files, so
a future FSRS/SM-2 implementation is a swap rather than a rewrite (DESIGN §3, §11).

**The scheduler also says when an entry is next ready** (`NextReviewOn`), so a session can
serve the entries that have waited longest (DESIGN §4). Serving reads the date and never
changes it, so the order cannot reach scheduling, and the swap promise holds: FSRS schedules by
date too.

**Readiness is derived, never stored.** An item is ready when its next-review date is on or before
today (DESIGN §4). A stored `IsReady` flag would need invalidating at every midnight and would be
wrong for exactly as long as nobody noticed. Compute it from state and a supplied date.

**`ReviewState` stores the day an entry entered its box, not its next-review date.** Both shapes
answer readiness identically until the ladder changes: a stored next-review date is a snapshot of
the old ladder, so an edit reaches an entry only at its next transition, while the entered-day
applies it to everything at once. The entered-day is also the primitive — `AddMonths` clamps, so a
derived date cannot be inverted back to the day it was derived from, which `ReviewIntervalShould`
proves. Deriving state by replaying review history is the third option and is closed: the log
contains practice events, so replay would have to read `isPractice`.

**`ReviewState.Box` has no upper bound.** The maximum is the ladder's and `ReviewState` holds no
ladder; `IntervalForBox` already range-checks. A type-level bound would also make every box-4
entry unconstructable if the ladder ever shrank — saved data the app could not load.

### Naming

**The word "due" does not appear anywhere** — not in a type, a property, a method, a local, a test
name or a UI string. DESIGN §5 makes "ready" the vocabulary and keeps "due"/"overdue" out of the UI;
the cheapest way to keep a word out of the UI is for the value behind it never to have been called
that. `NextReviewOn`, `IsReady(today)`, `ReadyEntries`. Third grep.

The same section's harder constraint is not a naming rule and cannot be made one: no count of
outstanding work is surfaced at all, so a correctly-named `ReadyEntries` still must not be rendered
as a number. That one stays a UI review, not a grep.

**Enums that get persisted have explicitly pinned integer values.** An enum is an int underneath; if
members are reordered after values have been stored as integers, every saved row silently changes
meaning. Due from the first release, since `outcome` is persisted then. Pin `IntervalUnit` as well
even though nothing persists it today — it costs one line per member, and a ladder that ever becomes
a saved setting would make it persisted retroactively. How enums are *written* is Data's business
(§5).

---

## 5. Data layer conventions

Domain has no idea files exist; everything below is `StudyDiary.Data`'s job. These are DESIGN §7's
rules restated as code obligations, and all of them hold from the first release.

**The data folder layout is fixed from the first release.** Resolved from
`Environment.SpecialFolder.LocalApplicationData`, so the same code lands in
`~/.local/share/`, `%LOCALAPPDATA%` and `~/Library/Application Support/` respectively:

```
studydiary/
├── settings.json           this computer's, not a diary's (DESIGN §7)
├── paper-text/
│   └── default/            the words inside each PDF, which can be made again (DESIGN §9)
└── profiles/
    ├── pre-restore/
    │   └── default/        a backup of each diary a restore replaced (DESIGN §7)
    └── default/
        ├── lock            held while the diary is open (DESIGN §7)
        ├── profile.json
        ├── payload.json
        ├── recovery/       the app's own copies (DESIGN §7)
        ├── damaged/        damaged files kept aside (DESIGN §7)
        ├── pre-upgrade/    the diary as an older version left it (DESIGN §7)
        ├── captured/       thoughts from quick capture, until taken in (DESIGN §9)
        ├── attachments/    the images in entries and log posts (DESIGN §7)
        └── papers/         the PDFs of papers (DESIGN §7)
```

**Profiles sit one level down from the first release, before profiles exist.** DESIGN §7 puts
the pre-restore copy *beside* the profiles, so they are siblings in a container — the layout is
already implied by a decision made long before the release that needs it. Building it now costs
one `Path.Combine` segment. Not building it means the profiles release has to find a real user's
only copy of their notes and move it, which is the worst code in the app to have to write.

**Folder names are lowercase, every one of them, from a single constant.** Linux is
case-sensitive and Windows is not, so a name created as `Profiles` and looked up as `profiles`
works on the dev machine's opposite and fails on Fedora. Matches `attachments/` (DESIGN §7).
The top folder is the code name, `studydiary`, and stays that whatever the product is called:
renaming it after release means moving every user's data.

**`pre-restore` is therefore a name no profile's folder may have,** and whatever lists the profiles
skips it.

**Every key and folder is described in FORMAT.md,** for someone reading a diary without the app. A
test reads the keys from the serializer and fails when that file does not name one.

`payload.json` has exactly three top-level keys, `entries`, `dayLogs` and `papers`. `papers` came with
`schemaVersion` 13, and a file from before then lacks it. `dayLogs` was written as
an empty array from the first release until DayLog existed: it is a collection rather than a field with semantics, so
there is no wrong default available, and it makes the payload's shape legible to someone reading
the file by eye — which is a promise DESIGN §1 makes about this format.

**The header/payload split is a code rule, not just a folder layout.** `profile.json` carries
`schemaVersion`, the profile id, the profile name and `encryption` (`"none"` today). `payload.json`
carries entries, review history and DayLogs. Two invariants follow:

- **Nothing outside the payload may contain user text.** The profile name is the one accepted,
  stated leak, because the picker has to show it. Attachments and papers are the other: they are files in
  `attachments/` and `papers/`, not payload content.
- **Nothing may depend on reading part of the payload without reading all of it.** No byte-range
  reads, and no index living outside it.

Both are what make encryption a later change of *content* rather than a change of *shape*. Nothing is
built for encryption; these two rules are what keep it free, and they earn their place for reasons
that have nothing to do with it.

**The profile picker reads the header only** and never opens the payload. That is what keeps it
working unchanged if `payload.json` ever becomes ciphertext.

**Domain types are never serialized directly. Data owns a DTO per persisted type.** A DTO — a
*data transfer object* — is a plain class whose only job is to match the file: settable properties,
no validation, no behaviour. Data maps Domain → DTO on save and DTO → Domain on load, by hand,
both directions.

Three consequences, all load-bearing:

- **Property names in Domain are not the file format.** Renaming a Domain property is a refactor,
  not a schema change.
- **The file shape is decided here, not inherited.** `EntryDto` nests a `ReviewStateDto`, because
  box-and-entered-day is one thing in DESIGN §3 and stays one thing on disk. It mirrors the Domain
  shape today; the point of the DTO is that it need not tomorrow.
- **The review-history event lives here and has no Domain counterpart.** It carries `isPractice`,
  which §4 forbids anywhere in Domain. Written by the App layer, read by nothing until FSRS
  (DESIGN §7). **It nests inside its entry on disk, not in a top-level log.** A flat array would
  need a sixth field naming the entry it belongs to, where DESIGN §7 specifies five. Nesting makes
  ownership structural instead: an event cannot reference an entry that does not exist, and
  deleting an entry takes its history with it, so no reference counting is needed. Same reasoning
  as attachments below, reaching the opposite arrangement for the same reason — an attachment is a
  file the user may restore, an event is not. The usual argument for a flat log, that append-only
  wants one, buys nothing here: the payload is rewritten whole on every save regardless, so
  append-only is a rule about what may be done to the list, not about how the file is written.

**Data has two tiers, and only one of them is internal.** DTOs are `internal` — they are Data's
private vocabulary for the file, and App never sees one. But App is the layer that appends a
review event (§4), so the event type it constructs must be `public`. `ReviewRecord` —
`ReviewedOn`, `Outcome`, `BoxBefore`, `BoxAfter`, `IsPractice` — is a sealed `record` by the same
test as any other value object, and lives in Data's public surface. Domain does not reference
Data, so `isPractice` still cannot reach it; the grep in §4 is unaffected.

**`IEntryStore` is per-entry and asynchronous.**

```csharp
Task<IReadOnlyList<Entry>> GetAllAsync();
Task AddAsync(Entry entry);
Task UpdateAsync(Entry entry);
Task DeleteAsync(Guid id);
Task RecordReviewAsync(Entry entry, ReviewRecord record);
Task AppendReviewAsync(Guid entryId, ReviewRecord record);
Task UndoReviewAsync(Entry entry, ReviewRecord record);
```

Per-entry because the interface describes what App wants to do, not what storage happens to do
underneath. A load-everything/save-everything interface would put App in charge of what the file
contains, which is the one thing that would make §1's "SQLite arrives as a second implementation
and App does not change" untrue — a store that must be handed the whole world cannot be backed
by one that touches a single row. The JSON implementation genuinely does hold everything in
memory and rewrite the file on every call; that it is hidden is the point.

Asynchronous because `async` is contagious: a method that awaits must be `async`, and so must
every caller above it. One word per signature now, against a refactor through the whole App layer
later. It has paid for itself since: a save of a large diary runs on another thread (below).

**A review is one store call,** `RecordReviewAsync`, though it is two facts: what the entry's state is now,
and what happened to it. Both go in the same save, so a crash leaves no moved box without a record of why,
which could not be backfilled (DESIGN §7). Free practice has only the second fact, so it calls
`AppendReviewAsync` and never the scheduler: DESIGN §4's enforcement-by-absence, with nothing added to
enforce it.

**Undoing a review is one store call,** `UndoReviewAsync`. It puts the entry
back and takes the record away in the same save, so a crash leaves the answer whole or undone and
never a box without its record. It is the only way anything leaves a history (DESIGN §7), so it is
narrow: it is handed the record to remove, and refuses with `InvalidOperationException` when that is
not the latest one.

**Tags are written as plain names, without the `#`:** `"tags": ["chemistry", "exam-january"]`. The
key is absent before `schemaVersion` 3 and reads as no tags. A name `Tag` refuses is damage like any
other value the Domain refuses.

**An id the store does not hold is a bug in the caller, and so is an id it already holds.**
`UpdateAsync`, `DeleteAsync`, `RecordReviewAsync` and `AppendReviewAsync` throw `KeyNotFoundException` for an entry
the store does not hold; `AddAsync` throws `InvalidOperationException` for one it already does.
Nothing changes the files while the app runs (DESIGN §7), so a wrong id can only come from App,
and the store cannot tell a harmless race from a bug. Doing nothing would turn every such bug
into silent loss: an edit or a box move gone after a restart, a review record that can never be
backfilled. The check runs before anything changes, so a refused call leaves memory, both files
and the recovery copies untouched. Not `ArgumentException`, which the mapping turns into damage.
The rule is part of the interface, written on it as `<exception>` documentation, and any second
implementation keeps it. Every store call is awaited: an exception inside an un-awaited `Task`
is never observed, which is the silent no-op this rule exists to prevent.

**Round-trip tests verify the mapping.** `StudyDiary.Data.Tests` saves, reloads, and asserts the
result equals what went in. A field added to a Domain type and forgotten in the mapping is silent
data loss otherwise.

**Entry → DTO takes the review history as an argument.** `Entry` has no history, so the mapping
cannot know it; a DTO built from the entry alone would save with an empty history and erase the
entry's reviews. So the mapping requires it: a new entry passes an empty list, an update passes
the history of the DTO it replaces, which the store holds in memory. The mapping always builds a
fresh DTO rather than copying fields into the old one. Copying in place keeps the history too,
but a field someone forgets to copy keeps its old value and looks right in every test that does
not change it; in a fresh DTO the forgotten field comes out empty, and the round-trip test fails
at once.

**DTO → Entry goes through the Domain constructors, and what they refuse is damage.** A
hand-edited entry is checked by the same rules as every other: a box below one, a both-blank
entry, an empty id. The mapping catches the `ArgumentException` around each constructor call and
throws a `JsonException` naming the entry by position and id, with the original kept as its
inner exception, so the store has one signal for a damaged file and the detail is there for the
refusal message to show (DESIGN §7). It catches `ArgumentException` and nothing wider: anything
else is a bug in this app, and must crash rather than be reported as damage and send the user to
a recovery copy. The mapping also refuses what no constructor can see: a null inside a list, and
two entries sharing an id, which would leave update and delete not knowing which one they mean.

**Every refusal names its file.** The check runs in three parts, each about one file: the version
probe of `profile.json`, its strict read, and the strict read and mapping of `payload.json`. Each
part catches whatever it refuses and rethrows it as a `RefusedFileException`, a `JsonException`
that also carries the file's name, so the damage signal is unchanged and the details can say which
file to open (DESIGN §7). The name goes on where the file is known rather than being worked out
afterwards, so a check added inside a part is named without anyone remembering to. The one
refusal outside the parts, a newer version in the full check, is built already named. A missing
file is the same refusal, made where the file is read, so it needs no signal of its own. A refusal
turns itself into the `DamageDetail` that `Damaged` carries, the one place where .NET's line
count, from 0, becomes an editor's, from 1.

**Serialization is source-generated, through one shared `JsonSerializerOptions`.** Data holds
exactly one options instance, and every read and write passes through it. Its resolver is a
generated `JsonSerializerContext` naming the two root DTOs and the version probe, and nothing else: no reflection
fallback. Reflection-based serialization is switched off in a trimmed app (checked 2026-09), and
`dotnet test` never trims, so reflection would pass every test and throw only in a published
binary. With the context as the only resolver, a type nobody registered throws in a test
instead. Whether a release is published trimmed is then a packaging choice, not a rewrite.
Metadata mode only: the fast path serializes but never deserializes, buys throughput a diary
does not need, and would have reads and writes running different generated code.

**JSON keys are camelCase** (`JsonNamingPolicy.CamelCase`), matching DESIGN §7's field names, while
C# properties stay PascalCase. Set once in the shared `JsonSerializerOptions`.

**The file is written to be read by eye** (DESIGN §1). Indented, and escaped with
`JavaScriptEncoder.UnsafeRelaxedJsonEscaping`: the default encoder writes every non-ASCII
character as a `\u` code, and the all-languages encoder still escapes `&`, `<` and `>`, which
markdown, maths and code use constantly. "Unsafe" means unsafe inside an HTML page, and this file
never goes into one — so these options are never reused for anything that does. Two things no
setting changes: a line break inside a string is always `\n`, which JSON requires, and emoji are
still escaped (checked 2026-09). Both read back correctly; they only look worse.

**Atomic write-then-replace now covers two files, not one.** Write to a temporary file in the same
directory, then replace (`File.Move(tmp, target, overwrite: true)`). Truncating the real file first
means a crash leaves an empty one — the old copy destroyed before the new one exists. Rename is
what avoids that: replacing a file by rename is atomic on both Linux and Windows, so any crash
leaves either the complete old file or the complete new one. **The temp file must be in the same
directory**, since atomicity only holds within one filesystem; across a mount boundary the rename
degrades into copy-then-delete, which is the failure being avoided. **Every save writes both
files, header first** (DESIGN §7): both temp files are written and read back (below) before
either is renamed, then the header is renamed into place before the payload. A crash between
the two renames leaves `schemaVersion` ahead of the content, never behind it, and ahead only
makes an older app refuse the file as newer. **The header is stamped with this app's
`schemaVersion` at every save, never the one it was read with:** a store opened on an older
file would otherwise carry the old number through every save, beside content in this app's
format.

**Every step that changes the disk goes through `DiskSteps`.** One method per kind of step: fill a
file, copy one, rename one over another, make a folder, delete something outdated. Two things need
that one place. A rename that another program blocks for a moment, which antivirus and indexing do
on Windows, is tried again for under two seconds before it counts as failed. And the tests can stop
the app at any step: `CrashShould` runs a save, an upgrade, a backup and a restore again and again,
dying one step later each time, with a half-written file where a file was being filled, and
requires a diary that opens every time. The hook is an `AsyncLocal`, a value that belongs to one
flow of calls, so tests running side by side do not stop each other. Code that writes around
`DiskSteps` is code those tests cannot see.

**The store does one thing at a time.** Screens move on before a save has finished, so a second
change can arrive while the first is being written. Each save, backup and export waits its turn at
one `SemaphoreSlim`, which is a lock that code can `await`. `CloseAsync` takes a turn too, and
every change after it is refused: a restore closes the open store first, so nothing still on its
way can write the old entries over the restored ones. `AppSettings` takes turns the same way, since
trying one theme after another saves faster than a slow disk can follow.

**Each temp file is flushed to disk before it is renamed** (`FileStream.Flush(flushToDisk:
true)`, checked 2026-10): the rename protects against the app crashing, and the flush against
the machine losing power, which could otherwise leave the rename on disk and the new contents not.

**A backup is written the same way:** filled under a temporary name in the folder it is going to,
read back, compared with the bytes that passed the check, and only then renamed (DESIGN §7). The
temporary name is always the same, so what a crash leaves is written over by the next backup. Zip
entries are named with `/` on every system, and a backup made on Linux is kept in the tests, which
also run on Windows. The folder's contents are listed, never named in code, so whatever a later
version adds is backed up without touching this. When a backup's other files are put back, a name
that would land outside the profile is skipped.

**A save reads its own temp files back before it replaces anything,** through the same strict
read and mapping that opening a profile uses, so the live file has always passed the check it
will face at the next open (DESIGN §7). The check is its own method, tested directly against
hand-damaged files, because a correct writer can never reach its failure branch. A failure is a
bug in this app, not damage, so the save wraps the `JsonException` in an
`InvalidOperationException` and lets it go. The target is not replaced, the temp file is left
as evidence for the next save to overwrite, and no `JsonException` ever leaves a save, so a bug
cannot be mistaken for a damaged file.

**A save runs on another thread.** `SaveAsync` hands its work to `Task.Run`, because the whole diary is
written, read back and copied each time, and the window would stand still meanwhile: about half a second
for ten years of daily use. What is held in memory is changed before that, on the thread that
asked and in its turn, and the next change waits for the turn, so the save never meets a half-made change.
An entry is copied when the call is made and not when its turn comes, since a quick answer or undo can move
its box in between.

**A recovery copy is taken after every save, then older ones are pruned** (DESIGN §7). Once both
renames are done, the two live files are copied into a new folder under `recovery/`, named by
local time and its distance from UTC like `damaged/`, so the newest copy is always the last save that passed the
read-back. Copies in the same second get `_2`, `_3`, always one past the highest that second
already has: pruning leaves gaps, and refilling one would sort the newest copy among the oldest,
where the next prune deletes it. A crash between the renames and the copy loses nothing: the
live files are good, and the next save copies them. A copy's age is read from its folder name,
never from file dates, which change when a folder is copied or backed up, and names are compared
as a moment and then a counter, since as plain text `_10` sorts before `_2`, and in the hour that
comes twice when clocks go back a later copy has an earlier time. Names from before the distance
was recorded sort before all others: only older versions wrote them, and those refuse a diary this
version has saved. Pruning keeps the
newest twenty-five and the first copy of each of the seven latest days that have one, which are
the days the app saved, and deletes nothing else: a folder in `recovery/` whose name is not one
of ours is left alone, because the app deletes only what it can tell it made.

**How many are kept is asked at each save and floored by the pruning itself.** The store is handed a
`Func<int?>`, a function to call and not a number, so a changed setting holds from the next save without
opening the diary again. `RecoveryDepth` has the numbers on offer and the lowest, and `CopyFolders` applies it, so a
settings file edited by hand cannot go below. `null` means that the settings could not be read, and nothing is pruned.

**A save over an older version's files copies them to `pre-upgrade/` first** (DESIGN §7). The
header in memory holds the version it was read with until a save stamps it, so "is this an
upgrade?" is one comparison just before the stamp, with no flag to keep, and it is true once per
store. What is kept is the bytes the store was read from: the profile's own files when opened, the
copy's when restored, because the live files are then the ones being replaced, already in
`pre-restore/`. Like `damaged/`, the folder is an archive and does not count as a profile living here.

**A bug stops the app with a message, never a vanishing window.** Code that meets a bug does
not catch it where it happens; the exception travels up to one last-resort handler in App,
which says in plain words that the diary is safe and the last change may not have been saved
(DESIGN §7), then closes.
Carrying on is not offered, because memory and file no longer agree. This is what "crash"
means everywhere in this file.

**Absent reads as default, and only where an older file could lack the key.** A property added
to an existing type is optional: never `[JsonRequired]`, and its absence never throws
(DESIGN §7). Every other property is `[JsonRequired]` — everything the first release writes, and
every property of a type that did not exist before. A missing required key makes the reader throw
a `JsonException`, and the store treats that exactly like a payload that will not parse.
`schemaVersion` bumps with every minor and major release (DESIGN §7).

The attribute rather than the C# `required` keyword. The serializer treats the two the same, but
the keyword does not compile under `System.Text.Json` source generation (checked 2026-09),
and this project serializes through source generation (above).

**Refuse to write rather than write a partial object.** Two cases, one rule: a `schemaVersion` higher
than this app understands, and a payload that will not parse. Say so, name the file, and do not save.
Silent field-dropping on save is the one way a local-first app destroys the data it was trusted with.
Only the second case then offers a recovery copy: a newer file is not damaged (DESIGN §7).

**A key the reader does not know is damage, and so is a key given twice.** The options set
`UnmappedMemberHandling = Disallow` and `AllowDuplicateProperties = false`, so either makes the
reader throw a `JsonException` (checked 2026-09), and the store treats it exactly like a payload
that will not parse. The defaults skip an unknown key and keep the last of two, and a skipped key
is gone at the next save (DESIGN §7). One consequence: removing a field is no longer free. An
older file still carries the key, so the DTO keeps the property, read and ignored, or migration
code removes it.
A share file is the exception (DESIGN §7): it is read once and never written back, so an
unknown key in one is skipped and reported, not refused. A duplicate key is still damage.

**A null where the type forbids one is damage too.** `[JsonRequired]` only asks that the key be
there, so `"reviewState": null` passes it. The options set `RespectNullableAnnotations = true`, so
the reader throws a `JsonException` for a null in any property whose type does not allow one, and
the store treats it like a payload that will not parse (checked 2026-09). The same setting refuses
to write a null, which is the refuse-to-write rule above applied to one field. A property that may
legitimately be null says so in its type (`string?`). Absence is unaffected: the setting checks
values that are present, never keys that are missing, so absent-reads-as-default still holds. It
cannot see two places, and code covers both: a null inside a list, such as `"entries": [null]`, is
left to the mapping, and a file that is only `null` to the store.

**A UTF-8 byte-order mark is skipped, not refused.** Some editors put three invisible bytes
(`EF BB BF`) at the start of a file they save, and hand-edited files are expected (DESIGN §7);
JSON's own standard (RFC 8259) lets a reader ignore them. Reading from bytes, `System.Text.Json`
treats them as an invalid value (checked 2026-10), so the store strips them before parsing, in
one helper every read goes through, the version probe included. The writer never adds one, so
the next save removes it.

**The version is read before anything is read strictly.** A newer file carries keys this app has
never seen, so a strict read would call it damaged and offer a recovery copy, which DESIGN §7
forbids for a newer file. So `profile.json`'s bytes are read once and passed over twice. First a
probe: a DTO holding only `SchemaVersion`, marked
`[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]`, which overrides the shared
options for that one type and nothing else (checked 2026-10). Every other rule still applies, so
a missing, repeated, null or non-integer version throws `JsonException` like any other damage,
and a file that is only `null` is turned into one. Above this app's version, one constant in
Data, the file is newer and refused without a copy; below 1 it is damage. Then the strict
`ProfileDto` read, over the same bytes. `JsonDocument` is the obvious alternative and is not
used: a wrong shape there throws `InvalidOperationException` or `KeyNotFoundException`, which
this file treats as bugs, and the key name would be a loose string outside the naming policy.

**Data owns `profile.json` outright; App sees outcomes, never the header.** `IEntryStore` has no
open method, so it stays about entries. A store is made by one of three static factories on the
implementation, behind a private constructor, so no half-loaded store can exist:

- **Open** reads and checks, and never creates or changes the profile's two files. Nothing of
  ours in the folder (no `profile.json`, no `payload.json`, no recovery copy) is reported as no
  profile here; `damaged/` does not count, being an archive rather than a diary, and counting it
  would refuse a fresh start with nothing to offer instead. Anything else missing is damage,
  including both files gone while copies remain, because a diary lived there. Then the version
  is read on its own (above), the header strictly, and the payload strictly through the mapping.
  `encryption` must be `"none"`: anything else is a hand-edit, since a genuinely encrypted file is
  always written by a newer version and refused first. On damage both files, as found, are copied
  into a new folder under `damaged/` named by local time, a taken name getting `_2`, `_3`; then
  the recovery copies are tried newest first through the same check until one passes, all before
  Open returns: the dialog cannot be worded until App knows whether a copy exists. No profile
  here, newer and damaged are expected outcomes, so they come back as a result, not as
  exceptions.
- **Create** writes both files and the first recovery copy, with a name App supplies, and
  refuses, as a bug, if anything of ours is already in the folder, so a first run can never
  overwrite a diary.
- **Restore** puts a copy back, a recovery copy or a backup, and is called only after the user accepts it
  (DESIGN §7). Open looks and Restore touches, so nothing changes before the user answers. The
  copy is read and checked again, since it may have changed while the question was open, then
  saved through the ordinary save, so a restore is written, read back and copied like any other
  change. Before that, whatever is there is kept as a backup in `pre-restore/`, unchecked, because
  it may be the damaged diary. A restore replaces two files and otherwise only adds, so it needs no
  step that undoes it. A copy that no longer passes throws `InvalidOperationException` for the last-resort
  handler: the user changed it under an open dialog, the diary is unchanged, and the next Open
  offers the next copy, so a result type for it would be code for a case no one meets. App names
  a copy only through a `DiaryCopy` that Data made, a `RecoveryCopy` or a `BackupFile`: it can read
  when the copy was taken, and point at a file the user chose, but never say what is in it.

"No profile yet" and "a profile that will not load" therefore never share a code path: they are
different methods. A `TryLoad` that falls back to an empty profile on failure is the exact shape
of the bug DESIGN §7 forbids, and it looks like reasonable code. Reading a header is its own
small piece inside Data, so the picker can read headers without opening a payload.

**Open returns one of four cases, each holding only what its case needs.** `OpenOutcome` is an
abstract record with a private constructor and one sealed nested record per outcome: `Opened`
holds the store and how the diary differs from the app's last save, if it does, `NoProfile` holds nothing, `Newer` holds the file's `schemaVersion` and the
highest this app reads, so `CurrentSchemaVersion` never leaves Data, and `Damaged` holds the
details, where the damaged files were kept or nothing when neither was there, and the newest
recovery copy that passed or none (DESIGN §7). Those two nulls are answers of their own, which
App must check before using either. An enum plus nullable fields was rejected: "the store is set
only when the profile opened" would be a rule to remember rather than a shape, and reading it in
the wrong case is a null at run time. App tells the cases apart with a `switch` whose default arm
throws, because on this C# version the compiler cannot see that the cases are all there are;
C# 15's `closed` modifier would make that check the compiler's (checked 2026-10). `Opened` holds,
and Create returns, an `IProfileStore`, so App names the JSON implementation in one class.
`CopyCheck`, the answer to whether a copy can be restored, has the same shape.

**`IProfileStore` is `IEntryStore` plus what concerns the whole profile:** backing up, exporting,
finding and bringing back lost entries, closing. The diary and its reviews are handed only the
`IEntryStore` part, so what they can do stays about entries.

**A changed file is noticed by comparing bytes.** Every save copies the files it wrote, so a
payload that differs from the newest recovery copy was not written by a save. Only then are the
two compared entry by entry, as the text each would be written as, so every field counts and one
added later counts by itself. A crash between a save's renames and its copy looks the same, once,
which is why the message says the file is not as last saved and does not say who changed it.

**Automatic backups keep no record of when they ran.** The newest backup is compared with the diary,
and a difference is what asks for another (DESIGN §7). The folder is per diary, named for the
profile's folder and the start of its id. Pruning follows recovery copies, with months for days,
and like it deletes only what has a name of ours.

**One copy of the app holds a profile through `ProfileLock`,** a file kept open with
`FileShare.None`, which asks the operating system to let nobody else open it. App takes it before
anything reads the diary and holds it until it exits.

**Quick capture hands its thoughts over as files.** Its window is a process of its own that takes no
lock, never reads the diary, and writes one file per thought into `captured/`. The process that has
the diary makes entries and posts of them, saves once, and only then deletes the files. Each gets the id in
its file, so a crash in between cannot bring it twice. Files need no connection between the two
processes, and wait as long as they have to for a diary that is closed, damaged or not yet made. The
images are the exception: they go straight into `attachments/`, where every file has a new name and
none is ever changed.

**Settings are read leniently, unlike a diary.** A key from another version is carried through a save
(`[JsonExtensionData]`), and a file that cannot be read counts as none, because nothing in it is
worth stopping for (DESIGN §7).

**A missing attachment is not a parse failure.** It renders as a visible placeholder in that one
entry and changes nothing else. The entry keeps its reference, and the payload is never rewritten to
"clean up" a file the user may be about to restore.

**Attachments are referenced by bare filename** — a generated id plus the extension for what the file
holds (`a3f2c9d1b07e.png`), resolved relative to the data folder at load time. Never an absolute path, which
breaks the moment the folder is copied; never the user's filename, which breaks the moment two
`diagram.png` files meet. The original name is stored alongside as a **display label only**; nothing
ever resolves through it. Both are in the body, as `![label](name)`, so the file has no key for
images. `AttachmentName` says what such a name looks like, and `Open` refuses any other, so an entry
pasted from anywhere cannot point at another file on the computer.

**Images are reached through `IEntryStore.Attachments`.** They belong to entries, so whatever is handed
the store has them, and only the daily log is handed them beside its own. Data looks at how a file
begins to see that it is an image, and never decodes one.

**Attachments are never shared between owners, and orphans are never collected.** The same image
pasted into two entries writes two files with two ids — no deduplication, no reference counting. No
code path deletes an attachment automatically, ever.

**A paper's PDF is kept as an image is,** under a generated name, with the user's own name for it as a
label. `NewFile` is the one place that writes a file nobody else may have: under another name first,
flushed, then moved. `IPaperFiles.Find` gives a path and not a stream, because another program opens it.
Data looks for `%PDF-` at the start and never reads further.

**What is known about a paper is not saved apart from its BibTeX.** `Paper.Reference` reads it when the
paper is made, so the file holds the BibTeX and the title and nothing derived from either.
`BibTeXReference.Read` never throws: text it cannot read gives null, and the paper keeps the text.

**A source naming a paper that is not in the file is damage.** The mapping refuses it, as it refuses two
entries with one id. So deleting a paper is one store call with the entries it touches,
`DeletePaperAsync(id, writtenFromIt)`, and one save: no crash can leave a link to nothing. A missing PDF
is not damage, for the same reason a missing image is not.

**`PaperCopies` keeps the papers beside automatic backups.** It runs before the zip is made, so a zip
never names a paper that is not there yet. A copy is recognised by name and size, without reading every
PDF at every backup. One whose size differs is copied as `…_2.pdf` and up, and a restore takes the
highest number.

**Enums serialize as strings** (`JsonStringEnumConverter<TEnum>`) while persistence is JSON: it
sidesteps the reordering hazard and keeps the file readable by eye. The generic form, one per
persisted enum, because the non-generic converter cannot be used with source generation (checked
2026-09). That leaves a trap: an enum with no converter is written as its integer, and a
round-trip test still passes, because an integer round-trips fine. So a test asserts the written
text of every persisted enum — `"outcome": "Pass"` — and that test is what catches a missing
converter. Construct each with
`allowIntegerValues: false`: by default it also reads plain integers, including
ones no member has, so `"outcome": 99` would load (checked 2026-09). The types still check (§4),
because the converter is not the only way a value gets in. Pin the integers anyway (§4) — it is the
pinning that makes any later move to a numeric store safe rather than a silent reinterpretation of
every row.

**The camelCase rule covers keys, not values.** An enum is written with its C# member name
unchanged — `"outcome": "Pass"`, not `"pass"`. Lowercasing it would mean a second naming policy,
configured separately from the one for properties and able to drift from it, in exchange for
nothing: the member name is the value's actual identity in the code, and one fewer transformation
between code and disk is the safer default.

**Paths are built with `Path.Combine`, always.** A literal `/` or `\` in a path string is a
portability bug that the dev machine will never reveal.

**App finds the machine's data folder, Data owns every name inside it, and the store is handed
its folder.** App resolves `Environment.SpecialFolder.LocalApplicationData` once at startup
with `SpecialFolderOption.Create`: the default returns an empty string when the folder does not
exist yet, and an empty root combines into a relative path that lands wherever the app was
launched from (checked 2026-10). One static class in Data holds every folder and file name and
turns that root into a profile's folder. The store takes its profile folder and the
`TimeProvider` (§4) as required constructor parameters, with no defaults, and refuses a path
that is not fully qualified. Nothing in Data looks either up, so no test can reach the real data
folder: each hands the store a fresh temporary folder and a clock that moves only when the test
moves it, a small `TimeProvider` subclass in the test project rather than a testing package. The
store is given a profile's folder rather than the root, so profiles (DESIGN §6) add a way to
choose a folder and leave the store unchanged.

**A Debug build keeps its own data folder.** It opens `studydiary-dev/profiles/default/`, beside
the real `studydiary/` and never inside it; a Release build opens the real one. `App` chooses
with `#if DEBUG`, and Data owns both names. Plain `dotnet run` builds Debug, so development never
opens the diary in daily use, while `dotnet run -c Release` and every published build do.

**Migration code lives here, behind `IEntryStore`** — never in Domain (DESIGN §7).

---

## 6. App layer conventions

App is the composition root and the views. Like Domain and Data it holds rules, and the
conventions below keep those rules where the tests reach and its failures loud.

**View models are plain C#.** Views live in `StudyDiary.App.Views`, view models in
`StudyDiary.App.ViewModels`, and no file in the second names an Avalonia namespace. Fourth
grep. A view model with nothing of Avalonia's in it can be built and checked by plain xUnit in
`StudyDiary.App.Tests`, which is where App's own rules are tested: newest-first order, the
session cap (DESIGN §4), refusing an entry whose title and body are both blank.
Tests hand them a small `IEntryStore` written in the test project, as Data's tests hand the
store a clock of their own, rather than a mocking package. Avalonia's way
to refresh a method-bound button's enabled state needs one of its attributes, so enabled state
is a `bool` property bound to `IsEnabled` instead.

**No MVVM library.** View models implement `INotifyPropertyChanged` by hand through one small
shared base class, lists are `ObservableCollection<T>`, and buttons bind straight to methods,
which Avalonia supports without a command class. That leaves a library nothing to save but a
few lines per property. Every view declares `x:DataType`: Avalonia 12 compiles bindings by
default, so a misspelled binding fails the build instead of showing an empty box.

**Only entry points are `async void`.** Avalonia calls a bound method and discards what it
returns (checked 2026-10, in its source), so a bound method returning a `Task` discards its
exception with it: the silent no-op §5's await rule exists to prevent. The only `async void`
methods are UI entry points, the bound methods, the startup open, the window's closing and the
timer for a day's backup, and each does nothing but
await an `async Task` method. A bound method's is on its view model, where tests call it. The
startup open's is in `App`, the one place that reaches the real data folder and clock, so no
test calls it, and it only routes: open, create on a first run, hand the result to the view
model. An `async void` method's exception
goes to the UI thread's loop, where the last-resort handler meets it.

**Questions are asked in the window, as view-model state.** A confirmation, such as deleting an
entry or opening a recovery copy instead, is a question the view model holds until it is
answered, shown inside the window rather than in a dialog window. Avalonia has no built-in
message box, so a dialog would mean a second window or a library, and a question held as state
is one the tests can ask and answer. The question holds what it is about, so the answer acts on
exactly that.

**The writing sheet is one view over two view models.** `WritingViewModel` holds the title, body and
tags being typed, and is abstract; `NewEntryViewModel` and `EditViewModel` say what saving and
cancelling mean. The diary holds whichever is open as `Writing`, over the list rather than in its
place. Both work on copies, so no entry changes before it is saved. An edit that changed nothing
writes nothing and leaves `ModifiedAt` alone. A cancelled new entry keeps its words for the next time
the sheet opens, until the app closes.

**Markdown is read by a view model class and drawn by a view.** `MarkdownReader` turns a title or
a body into `TextBlockPart`s, plain records that say what each part is. Only it and `FormulaMarkdown`, which teaches
Markdig what a formula is, name Markdig.
What an entry comes to on the page is therefore tested without a window. `EntryText` makes one control
for each part and gives it a class, and `Look.axaml` says how that class looks, so entries follow
every theme. Paragraphs after each other are one part, because a selection cannot leave its control.
`LinkedText` is Avalonia's selectable text with links in it, found by where their words are drawn.

**`FormulaReader` is the only class that calls the formula engine.** It gives back a layout or the reason
there is none, and catches what a library outside .NET can do wrong, such as not being there at all. It also
mends a matrix before it is drawn: RaTeX 1.0.0 drops the last row when its last place is empty.
`Formula` draws the layout in the colour around it. A drawn formula takes one place in a line of text,
so `LinkedText` remembers what was typed there, for copying. `ListLine` draws the same pieces in the
diary's list, where a click chooses the entry, so nothing in it can be selected or followed.

**The preview keeps what did not change.** `EntryText` compares the new parts with the old and replaces
only those between the first and the last difference; making every control anew took 35 ms a key in an
entry with fifteen formulas, and this takes 3. The preview is also drawn at a lower priority than keys
are handled, so several quick ones are drawn once. An image in a part that did change is put in its new
place instead of being read again, which would make it blink at every key.

**Code is coloured by one reader, and languages are data.** `CodeReader` cuts code into pieces, each of
one kind, with a single regular expression per language: comments first, then strings, keywords,
numbers and names. `CodeLanguage` holds what differs between languages, so a new one is an item in its
list and a test. It knows no grammar, and so cannot tell a type from a variable. The pieces put
together are always the code itself, which a test holds it to with long and broken input.

**`ImageReader` decodes images with SkiaSharp,** the library Avalonia draws with and brings along, and
is the only class that names it but `PngPicture`, which writes the pictures cut out of papers. Avalonia's
own reader ignores how the camera was held, so phone photos would lie on their side. It also puts paper
under a figure with a clear background, choosing white or dark by what is drawn on it and not by the
theme. `AttachedImage` reads its file on another thread each time it comes on
screen, keeps nothing after it leaves, and looks for a missing file again when the window is returned
to.

**`MoleculeReader` is the only class that calls the chemistry engine.** `Indigo` declares its functions with
`LibraryImport`, as `Pdfium` does. A code becomes a `Molecule`, which is atoms with places and the bonds between
them, or the reason it can't be drawn in plain words. The engine has one session behind one lock, and gives text
back in a buffer it uses again, so a text is copied before the next call. `CodeFor` gives the one code that a
molecule always has. That is how a molecule put together by hand is recognised in `KnownMolecule`, which reads the
names from `molecules.txt`.

**Building is functions from a molecule to a molecule.** `MoleculeBuilding` adds a piece, changes an atom or takes
one away, or says why it can't. `MoleculeViewModel` is the sheet: the search, what is chosen, and the steps to go
back. It knows places on the page in bond lengths and never pixels, which `MoleculeCanvas` turns clicks into.
`MoleculeDrawing` works out the lines, wedges and letters, and `MoleculePicture` and `MoleculeCanvas` draw them.

**In the text a molecule is an image with `smiles:` for its address** (`MoleculeText`), so the tag in the writing
box, the cursor that steps over it and the label come from what images have already.

**A graph goes from text to a picture in four steps.** `GraphText` reads and writes the code in the entry.
`GraphFormula` reads a formula with one method for each strength of sign, and gives back a C# function: a
`Func<double, double>`, or one of two numbers, made of the functions of its parts, so nothing is read again for each
point. A `GraphPlot` works out what there is to draw, and `GraphPicture` draws it in the size there is. Only the last
one knows of pixels, so nearly everything is tested without a window.

**Each kind of graph has a plot and a painter.** `PlanePlot` does curves and paths, `PolarPlot`, `VectorPlot` and
`FieldPlot` the others; a map and a surface are the same numbers drawn in two ways. What the window has to know about a
kind, such as its name, its formulas and the graphs to begin with, is data in `GraphKindFacts` and `GraphStart`, so
`GraphView` has no part that belongs to one kind.

**`PlanePlot` looks at 20 000 points and draws far fewer.** With as few as a screen has dots, a fast wave would
come out as a slow one that is not there. Of each group it keeps the first, the lowest, the highest and the last,
which look the same. A closer look at the highest point tells a real top from a place where the curve goes to
infinity. It is quick enough to be done at every key.

**A logarithmic axis holds powers of ten.** The plot gives 2 as the place of 100, and only the text of the mark says
100. So the painters draw every axis in the same way.

**Maps and surfaces are drawn dot by dot.** `MapDrawing` and `SurfaceDrawing` fill an array of colours, which
`PixelPicture` puts on the screen as one picture. For a surface each dot remembers how near it is, so what is behind
stays hidden however the surface is turned. It is cut in strips that several cores draw at once, and takes about
17 ms in a large window.

**`GraphColours` makes the colours from the theme's,** in OKLab, where equal steps look equally large.

**Constants are data.** `constants.txt` has them, with where the values are from at its top, and `Constant` makes
the LaTeX. In an entry a constant is that formula and nothing more, and it is a tag in the writing box for as long
as it is exactly what the app writes. `MarkdownReader.TagsIn` finds these beside the images. `ConstantShould`
works out most of them from the others, so a slip in the file fails a test.

**`WritingPanels` holds the two panels beside the text,** symbols and constants, and closes one when the other
opens. It lives as long as the app, so a panel stays as it was left from one entry to the next.

**Hidden parts of a figure are text, read into a value.** They stand in the image's markdown title, as
FORMAT.md describes. `HiddenPart` is one of them in percent of the figure, `HiddenPartsText` reads and
writes them, and `ImagePart` carries them to the view. Neither Domain nor the scheduler can know of them,
because to both they are part of a string. `Formatting.HideParts` writes them into a text and changes
nothing else in it, which needs to know where markdown thinks the image ends: `MarkdownReader.ImagesIn`.

**Drawing the boxes is a view model that knows percent and no pixels.** `HidingViewModel` is told where the
mouse is pressed, dragged and released, and decides whether that draws, moves or pulls a corner, so all
of it is tested without a window. The keys move the same boxes, and all they do to one is one step to undo. `HidingCanvas` turns pixels into percent and draws. The sheet and the
reader both hold one as `Hiding`, from the writing base. `CoveredPicture` puts the covers on in review.
Which are lifted is the view's alone, since nothing is decided by it.

**The text box shows an image as a tag, and its text never changes.** `WritingBox` is Avalonia's text box
with a presenter of its own, which hands the layout one drawn piece as long as the image's markdown. So
copying, undo and the preview work as if it were not there. `ImagePlace.Outside` keeps the cursor and the
selection from ending inside one, and is tested without a window. A text without images is laid out by
Avalonia alone. The box's template is a copy of the theme's, to be compared with it when Avalonia is updated.

**Pasting is stopped, looked at, and then done.** Asking the clipboard what it holds has to be awaited,
and a text box does not wait. So `ImagePasting` always stops its paste, and asks for it again when there
is only text.
`OneLinePasting` does the same for every box that holds a single line, such as the tags, because Avalonia
pastes only the first line there, and nothing when that one is empty. It puts all the lines after one another.

**What a formatting button writes is a function from text to text.** `Formatting` takes a text with its
selection and gives back another, so every button is tested without a text box. `WritingView` pairs each
function with its button and key, and types only the part that differs over the old, as one step of
Undo.

**The symbol panel is the same mechanism.** A `Symbol` is a line of data, its LaTeX with a mark for each
blank, and `FormulaWriting` is the function from text to text that puts one in. `FormulaPlace` says
which formula the cursor is in: it asks `MarkdownReader`, so the panel and the page agree on what a
formula is, and looks for one only begun by itself. The next blank is found from what stands around
blanks in the symbols, so nothing has to be remembered while the user types. One thing is: that a
symbol was just written, because a letter typed right after `\alpha` needs a space first. The tests go
through every symbol, so a new line of data is checked by being there.

**Finding a drawn symbol is a comparison, not a model.** `DrawnShape` turns a drawing into 256 numbers, the
ink in each of four directions in each square of an 8 by 8 grid, and `SymbolDrawings` compares those with
some 34 000 example drawings from `symbol-drawings.txt`. That is about a hundred lines of arithmetic and no
dependency. A small neural network was tried and found the right symbol one time in a hundred more often,
which is not worth a file of weights that nobody can read. A test holds the matching to drawings that are
not among the examples, because a mistake in it would show in no single drawing. A new symbol is found by
drawing once it has a line in that file. The examples are read in the background when the place to draw in
is opened, which takes about a second.

**The list shows rows, not entries.** `EntryRow` is an entry with what the list and the page show of
it: a headline, a preview line, and the day's heading on the first entry of each day. The headings
are part of the rows, so the list stays one list with one selection. `Entry` is Domain and
announces no changes, so the diary replaces its row to have it drawn again.

**A session is one view over one base too.** `SessionViewModel` serves entries one at a time:
prompt, reveal, answer, tagging, undo. `ReviewViewModel` and `PracticeViewModel` say which entries
come and what an answer means. Only the first is handed a scheduler and a ladder. The second cannot
move a box because it has nothing to move one with, which is DESIGN §4's enforcement by absence as a
constructor. A session gets its entries when it starts and goes through those to its end.

**`FilterViewModel` holds what is asked, and answers whether an entry matches.** There is one, on the
diary. `Entries` stays every entry and `Rows` becomes the ones shown, and whatever acts on the
filter, a review, practice or the export, is handed the entries in `Rows`. So what the list shows is
what they get, without a second reading of the filter. A new kind of question is a property, a line
in `Matches` and one in `Parts`, which puts the filter into words. `Rows` is replaced as a whole when
the filter changes, because a list control draws a new collection once and an altered one row by row.

**The daily log is beside the entries, not over them.** `DailyLogViewModel` is always there on the diary,
and `ShowsDailyLog` says which of the two stands next to the navigation. It keeps the posts and
puts one day of them on the page. It also
answers `PostsOf(day)`, which is all a session is handed of it: a function from a day to its posts,
so a review can show the log and has no way to change it. The same split is in Data. `IDayLogStore` is
apart from `IEntryStore` and from `IPaperStore`, and `IDiaryStore` is the three together, which only the
diary takes.

**Practice is told what to do in one record,** `PracticePlan`: the entries, their order and the words for the filter.
`PracticeStartViewModel` is handed every entry and the ones shown, and makes the plan from the tags pressed. So the
diary's own filter is never touched, and `PracticeViewModel` knows nothing of tags.

**A post has two places to be written, and one view model.** `NewDayLogViewModel` is an ordinary writing sheet's,
over the same base as an entry's, and `LogDay` tells the sheet to show a day in place of a title and tags. The
page's own box is bound to the same object, held as `DailyLogViewModel.Writing`. "Images, formulas and more" only
moves it from there to `DiaryViewModel.Writing`, so no word has to be copied. Midnight is why the log keeps two
days, the one it calls today and the one on the page: `NoticeANewDay` moves them on, but never the day of a post
that is being written.

**Reading back is a book in three parts.** `LogReadingViewModel`, held as `Reading`, has every written day by
month, and `Place`, which of them the book is open at. It is handed no store, so it cannot save. `BookPages`
is arithmetic: from how high each post is and where its lines end, it says what stands on which page, and is
tested without a window. `Book`, a control, finds those heights out, draws two pages and turns them.

- **A month is laid out when it is first opened.** All of a long log would take seconds. The slider therefore
  goes by days and not by pages, which nobody has counted.
- **The book always has the same size, and a `Viewbox` makes it fit the window.** The pages would otherwise be
  counted anew with every pixel a window is dragged, and a day would move to another page.
- **A post is measured with `EntryText` itself,** in a panel that is never shown, so what is measured is what is
  drawn. Only a picture is left out: its size is read from the head of its file, off the UI thread. On a
  page, a post that goes on on the next is drawn whole both times and cut by a `Canvas` at the end of a line.
- **A page is turned by hand, frame by frame with `RequestAnimationFrame`,** as Puff walks on memory lane, and a
  `Rotate3DTransform`. The new pages lie under the old ones from the start, so a second key press only has to end the first turn.
- **It is gone when a post is written, changed or deleted in the diary,** because it holds the posts as they
  were. A post from quick capture is put in instead, since someone is reading it.

**Papers are a third place beside the navigation,** and `DiaryViewModel` holds which one shows as a single
private value, so no two can. `PapersViewModel` is built like the daily log's. It reaches the diary
through `PapersActions`, a record of named functions: C#'s way of handing over six callbacks without
six parameters in a row. A session is handed `ISources`, which can say where an entry came from and open
the PDF, and cannot change a paper.

**`PdfiumDocument` is the only class that calls the PDF engine.** `Pdfium` declares its functions with
`LibraryImport`: .NET writes the code that calls a C function when the project is compiled, which is
P/Invoke without the work at run time. Those calls take pointers, so these two files alone have `unsafe`
methods. PDFium does one thing at a time for the whole process, so everything waits its turn, on another
thread, and a page scrolled past before its turn is never drawn. The file is read whole when it opens,
so nothing holds it while a paper is read. View models see `IPdfDocument`, and count pages from 1.

**What a page says is worked out from where its letters are.** A PDF has no paragraphs, only placed
letters. `PageText` gets those and finds the lines, and a paragraph as lines of one size under each other,
up to one that is pushed in or follows one that ended early. It is geometry and calls nothing, so it is
tested on pages made of a few lines. The tests of the engine write their own small PDFs, and so also show
that the library works on each system they run on.

**Six small classes stand around `PageText`.** `TexLetters` puts back the "ff" and "fi" that a PDF made
with TeX may give only as a number, by the font's name in `PdfiumDocument`, or by the letters beside it
where the font has none. `JoinedLetters` does the same for a PDF that a browser wrote, which has other
signs in their place: a sign means nothing by itself, so the words it stands in on the page tell which
letters it is. `FormulaInText` writes powers, indices and roots within a line when a passage is read, and
leaves the searched text alone. How far a root reaches is in no letter: `PdfiumDocument` looks for the bar
among the page's drawn lines. `LineNumbers` takes a manuscript's numbers out of the letters before any line is
made of them. `WholeParagraph` follows a paragraph to the next column or page
and is handed a function that reads a page, so it needs no PDF in its tests. `OutlineViewModel` is the
table of contents, which knows the place being read and marks its section. What is picked is a `Passage`
with parts on one page or more, and `CutOutAsync` puts their pictures under each other.

**The reader is one view model over the diary or a session.** `ReaderViewModel` holds the place, the zoom,
what is looked for and what is picked. `DiaryViewModel` holds it as `Reader`, over what was there, which
is why a review waits as it was. `PageLayout` is where every page lies at a zoom, and `PaperPages` is one
control that draws only the pages in the window, first from what it has and then sharply. A place is a
page and a part of its height, so it holds at any size of the window. `IPaperOpener` opens a file and
keeps the places, which are in `settings.json` and so not the diary's store to keep.

**`PassageEntryViewModel` is a third sheet over the writing base.** It makes the body from the user's own
words and the passage. The picture is a function it is handed, called once and only if a picture is
wanted. `Formatting.Quote` writes text from a page as markdown that reads the same, and a test holds it to
that by reading it back. A cut-out PNG states its density, and `ImageReader` shows any PNG that does at
the size it means.

**`SourcePickerViewModel` is choosing a source,** used by the writing sheet and by `SourcingViewModel`,
which is to sources what `TaggingViewModel` is to tags. A source is worked out from it only on saving, so
a paper that is renamed or deleted meanwhile is met as it is then.

**The search reads everything each time, and there is no index.** Measured in December 2026 on 300 papers of 15
pages and 5000 entries: under 0.2 seconds, off the UI thread, and half a second when nothing is found, since
it then looks once more for words that only begin almost like it. An index would be a second
copy of the diary that can disagree with it. `DiarySearch.Find` is a function from the words and the texts to
what was found, and `SearchWords` holds the rules of what counts as the same word. `SearchedText` keeps each
text beside a copy with its capitals and accents gone, letter for letter, so a place in one is a place in
the other. Try an index only if a real diary is slow, and then for papers alone: they are what is large.

**`PaperTexts` is what the search knows of the inside of papers.** It takes the text out of a PDF once, with
the reader's own `PageText`, so whatever the search finds the reader finds too. `PaperTextFolder` keeps it, one
file for each PDF with the PDF's size in it, which tells when another program changed it. When
`PageText` learns to read a page better, raise `PaperTextFolder.CurrentVersion`, and every paper is gone
through again. Such a file breaks neither rule of §5: it holds what the PDF beside the payload holds, and
nothing of the payload.

**`OldDays` decides which day "Look back" shows,** from three plain things: how much was written on each
day, when each was last shown, and today. It knows no entry and no clock, so each rule of DESIGN §5 is a
short test. Chance comes in as a `Random` it is handed. `LookBackViewModel` holds the day and the lines
under it. It changes nothing in the diary, and tells `IShownDays` which days it showed, which keeps them
in `settings.json`.

**Memory lane is worked out without Avalonia, and only drawn with it.** Each part is a small calculation that is tested by
itself: `SkyMoment` says what time of day it is and where the sun or the moon stands, `SkyColours` mixes that with a
`Theme`, `Lane` is the shape of the path, and `PuffWalk` says where Puff is at each moment of its way and how it holds
itself. A test goes through all day in every theme and checks that text can be read on every sky.

- **The view model says where the stones are in the diary, the view where on the page.** `LaneStone.Place` counts days
  from the first one. `MemoryLane` puts a day further than seven stones away seven stones away, so that no flight takes
  long. The hills and the path have no end, since `LanePicture` works out what is in sight at each frame.
- **The view model hands out one list of stones and `WasGoneTo`,** and `MemoryLane` compares it with what it had. So whatever
  changes the day, a button, a key or a stone, Puff follows.
- **Frames come from `RequestAnimationFrame`,** only while Puff is on its way. The sky is looked at once a minute.
- **The stones take the keyboard as a list does:** only the one of the shown day has it, and Left and Right choose another.
- **`SystemMotion` asks the system whether to move at all,** since Avalonia 12.1 can't tell: `SystemParametersInfo` on
  Windows, and `gsettings` in GNOME. Without an answer Puff moves.

**"Your data" is a place beside the navigation too,** made afresh each time it is opened. `YourDataViewModel`
holds which of its parts is open as a single private value, and each part looks up on disk what it shows
when it opens. One that is still at work when someone leaves, such as on a long backup, is kept and shown
again, so that a failure is not lost. Since the menu stays in reach there, `DiaryKeeper` calls `PutOutOfUse`
before a restore: what was written while a copy takes the diary's place would go to a closed store.

**`LostEntriesViewModel` looks through the copies one by one, newest first,** and shows what it finds as it
goes. Each look has a number, and one that is overtaken by another choice adds nothing more. A row stays
when its entry is back, because a row that went would put the next one's button under a double click.

**`StillKnown` is in Domain, beside the ladder it reads.** It asks how long the box before this one waits,
so it holds for any ladder. `ReviewState` is enough for it: only a pass leads up from a box, so the box
tells what the last answer was. The scheduler does not know it.

**Tagging has a view model of its own too,** `TaggingViewModel`, because it is offered in two places:
on the diary's page, and mid-review once the answer shows. Each holds it as `Tagging`, and until it
is saved or cancelled the other buttons are gone, so a pass or fail cannot throw away a half-typed
tag. The writing sheet holds the same line of text itself, saved with the rest.

**The look lives in two files.** `Look.axaml` holds sizes, spacing, fonts and icons: first for plain
controls, so a screen nobody styled still looks right, then for roles a view asks for by class, such
as `Classes="accent"`. Colours come from `Theme`, nine of them by role (DESIGN §10), and a view names
a role and never a colour. A theme is a line of data in `Theme.All`, and the tests check the contrast
of every one, so a theme that cannot be read fails a test.

**A theme is an Avalonia `ThemeVariant`.** Avalonia ships two, light and dark, and lets an app add
more that fall back on one of those. `ThemeColours` makes one for each theme at startup, under our
role names and under the names Avalonia's own controls look for, so changing theme is setting one
property and nothing is rebuilt. View models see `IThemeKeeper` and stay free of Avalonia.

**The bird is drawn in code.** `Puff` is one control with a `PuffPose`, and every pose is the same body with
other wings, eyes and things to hold, so a change to the body is made once. View models say which pose:
`DiaryViewModel.MenuPuff` follows the place, and `SessionViewModel.EndPose` only asks whether anything was
answered. `ThemeKeeper` turns all of them off through one resource, `ShowsPuff`, which their style in
`Look.axaml` reads. A page with a condition of its own puts that on a panel around the bird. On memory lane it has
a `PuffStride` in place of a pose, which is one moment of a walk or a flight, and in a dance a `DanceMoment`. The logo is
`packaging/logo.svg`, and the `.ico` and `.png` in App are made from it.

**Its clothes are data.** `outfits.txt` has the shapes of each outfit in five layers, from behind the bird to its hat, and
`OutfitDrawing` reads them, so a new outfit is a few lines there and one in `Outfit`. `Wardrobe` is what was chosen, and
says what is worn on a given day; `Occasion` knows the holidays. Both are records that never change: a choice makes a new
one with `with`, C#'s way to copy a record with something different in it. `ThemeKeeper` keeps it and puts the outfit in
a resource, `PuffOutfit`, which every bird reads through its style, as with `ShowsPuff`.

**A dance is worked out, not played.** `PuffDance.At` gives how Puff holds itself at a given time, and `ConfettiPiece.At`
where a piece is, as `PuffWalk` does for the lane. So the tests can look at every frame without a screen. `DanceMoves` has
the moves, each a function of the beat, and a dance is a list of them. What shows is the mean of the last few instants, so
one move goes over into the next without either knowing of the other. That is why a `DanceMoment` has its own `+` and `*`:
C# lets a type say what its operators mean, and then a mean reads as one. `PuffDancer` asks for frames with
`RequestAnimationFrame` only while something moves. `ReviewViewModel.Dance` says which dance, if any, and the settings, kept
as resources beside `ShowsPuff`, whether there are any.

**The view decides which key, the view model whether.** `SessionView` listens on the window, so the
keys work wherever the last click was, and turns each into the method its button calls. A key can
arrive when its button is not on screen, so the view model says what may be done now: `CanReveal`,
`CanAnswer`, `CanUndo`, `CanFinish`. Those are tested; the keys, like every view, are tried by hand.

**How tags are typed is App's business.** `TagText` turns a line of text into tags and back. Domain
knows what a tag is, never how one is typed.

**Restore reaches the damaged screen as an offer.** The screen holds when the copy was
taken and a function that opens it, as one value or none, so it cannot ask about a copy it has no
way to open.

**`DiaryKeeper` is the one class that names the JSON store.** It opens the diary, shows the screen
the outcome asks for, and does what the "Your data" screen asks: back up, restore, export. The
screens see it as `IDiaryKeeper`, or as `ICopyKeeper` where no diary is open, and the system's file
windows as `IFilePicker`, so view models stay free of Avalonia and of the disk, and the tests hand
them small fakes. `App` finds the data folder, loads the settings, takes the lock and makes the
keeper.

**A failure outside the app is said on the screen when the diary itself was not being saved.** A
backup, an export and a look at a copy catch `IOException` and `UnauthorizedAccessException`, say
what the system said, and carry on, because memory and file still agree. So does a sheet with words in
it: `WritingViewModel.TrySaveAsync` keeps it open, and `JsonEntryStore.SaveOrTakeBackAsync` takes the
refused change out of memory, which is what makes carrying on right. An edit is made in a copy of the
entry first, since the diary shows the entry itself. Any other failed save of the diary still goes to the
last-resort handler (§5), whatever caused it, and so does any other exception. A
restore that fails has already closed the store, so the diary is opened afresh.

**`--capture` opens `CaptureWindow` in place of the main one.** `App` branches before it takes the lock, so
no `DiaryKeeper` exists in that process. From the menu the same window opens in the diary's own
process, and still hands its thought over as a file: one way in is enough. In the main process,
`DiaryKeeper` takes in what is waiting when the diary opens, whenever the window becomes the active one,
and before the last backup. It does not watch the folder: looking then is enough, and a watcher reports on
another thread and can miss a file.

**Its two tabs are two `CaptureSheetViewModel`s,** each a `WritingViewModel` with pictures beside its text.
`CaptureViewModel` holds both, says which one is on screen, and keeps the words of the other when one is
saved.

**The system keeps the shortcut, and `ICaptureShortcut` is how the app sets it.** `App` picks one of three:

- `GnomeCaptureShortcut` writes one of GNOME's custom shortcuts through `gsettings`, which comes with GNOME.
  The alternative was a D-Bus call to the desktop's portal, which needs the app to be running. When the
  app runs with an `XDG_DATA_HOME` of its own, the command carries it, so a thought reaches the diary
  the shortcut was set in.
- `WindowsCaptureShortcut` writes a link with a shortcut key into the Start menu, where Windows looks for
  them. Links are made through COM, and three functions of `user32` tell whether keys are free. Ctrl +
  Alt is AltGr to Windows, so keys that type a sign with it on the user's keyboard count as taken.
- `CaptureShortcutByHand` only knows the command, for every other desktop. KDE has no program for it like
  `gsettings`, and shortcuts written into its files are reported as ignored (KDE bugs 488997, 511924).

**`QuickCapture` sets the keys the first time.** `settings.json` only says that this was done, so that keys
the user removed don't come back. Which keys they are can be changed in the system too, so the system
is asked each time. A copy of the app with a data home of its own, opened to try something out,
doesn't take the shortcut from the diary that has it. A release build points it at itself when it opens, since a new version is often a new
file somewhere else. A Debug build does not, or it would take it from the diary in daily use.

**The app menu is behind `IAppMenu`.** `AppMenu` joins the system's entry to the setting that says the
offer was answered, and `App` picks the entry:

- `LinuxAppMenuEntry` writes a desktop entry and the logo into the user's data folder, where every
  desktop looks (freedesktop.org's Desktop Entry Specification). Its file is `studydiary.desktop`, the name people were told to use when they made
  it by hand, so that theirs is taken over. A copy of the app with an `XDG_DATA_HOME` of its own gets
  an entry of its own, whose command carries it. `StartupWMClass` is what Avalonia calls its windows, and
  is how a desktop gives them the logo.
- `WindowsAppMenuEntry` writes a link into the Start menu, through `WindowsLink` as quick capture does.

**The app moves itself in two halves, one on each side of a restart.** Windows doesn't let a running program delete its own
file, so:

1. `ProgramFile.CopyAsync` writes the copy beside its goal under another name and renames it, so an older version there stays
   whole until the new one is. `ProgramPlace` then starts it with `--moved-from` and the old path, and closes the window the
   usual way, last backup included. If the copy doesn't start, as on a disk that refuses programs, it is removed again.
2. The new one waits for the lock on the diary before it reads anything, the settings too, since the old one still writes to
   both. `ProgramFile.DeleteFormerAsync` then deletes the old file, trying for some ten seconds, because Windows holds it a
   moment longer than the lock.

Three things keep that from deleting the wrong file. The two must be the same to the last byte. The old one is first renamed,
and if the running program's own path is empty after that, both paths led to one file and it is named back. And a file is
replaced only if it has the name of the Domain assembly inside, which every version since 0.1.0 has: a Linux program has no
version to ask for.

The copy is written as new bytes. Windows' mark for downloaded files stays behind with the download, so its warning isn't shown a
second time for a program that was already allowed. `IProgramPlace` is null in a Debug build, for a build that is not one
file, and for a copy with a data folder of its own.

An entry that starts another file than the one running is written again when the diary opens. A Debug build
does none of this, for the same reason as with the shortcut.

**Screenshots are behind `IScreenshots`,** and the window hides while one is taken (`OutOfTheWay`):

- `PortalScreenshots` asks the desktop's portal over D-Bus, with `Tmds.DBus.Protocol`, which Avalonia
  brings along. Wayland lets no app read the screen itself. GNOME 46 can answer that nothing was taken
  when it was, because its window closes before the picture is written, so the clipboard is looked at
  as well: GNOME puts every screenshot there.
- `WindowsScreenshots` copies each screen with GDI and has the user mark a part of the copy in
  `ScreenPartWindow`. Windows' own tool gives its pictures only to packaged apps.

The writing sheet has the button, so quick capture and the diary take screenshots through the same method of
`WritingViewModel`, each with its own window going out of the way. A maximized window that is hidden and shown comes
back at its normal size in Avalonia 12. `OutOfTheWay` sets the state again just before `Show`, since anything
earlier is forgotten on X11.

**A zoom is a view model, and `Zoomed` is the control that shows it.** `ZoomViewModel` is one size and its steps.
`WritingZoom` holds three and is an `IZoom` itself, so the buttons and keys for all of them are the same ones as for one.
`Zoomed` is Avalonia's `LayoutTransformControl`: it scales before the layout is worked out, where a `RenderTransform`
scales the finished picture, so lines break anew at the new width. A text box is not scaled that way but given a
larger font, which keeps its cursor and its scrolling right. `IZoomKeeper` is what remembers, in `settings.json`.

**The window is put back where it was.** `WindowKeeper` follows its place while it is not maximized
and saves it once, on closing. A place no longer on any screen is not used, only the size. A
second copy of the app never saves it: the first one's settings are not its to change.

**The diary's keys are a list beside its buttons.** `DiaryKeys` holds them all, so that two pages with one key
for different things are seen there. `DiaryView` pairs a button, its name, a key and what it does in
one call, which writes the tooltip too, so a key and what is said of it cannot differ. The window is listened to and
not the view, since a view hears keys only while something in it has the focus. It hears them last: a box that uses a
key marks it handled first. The view decides which key, and the view model whether it may be done now. Pages with keys of
their own handle them in their own view. One key may stand there twice: the first that may act now is taken, so
Ctrl+E changes the entry or the paper, whichever is on screen.

**The arrow keys are Avalonia's, one part of the window at a time.** `XYFocus.NavigationModes` lets them go to the
nearest button that way, as far as the highest control that has it set. Set on the window, they would run from
a list into whatever lies beside it. So `Look.axaml` sets it on each part (the menu, a list, a page, a sheet, a bar), and
`DiaryView` takes them sideways from part to part. A `ListBox` swallows the sideways arrows, so those are heard on
the way in. A picture that is worked on, as a page or a molecule, hears them itself and passes on those it has no use for.

**A sheet's keys are heard on the way in.** An event in Avalonia goes down from the window to the control (tunnelling)
and then back up (bubbling). A text box makes a line of Enter on the way up, so `SaveKeys` takes Ctrl+Enter on the
way down. `ArrowReading` gives the arrow keys to pages that are only read, which Avalonia's `ScrollViewer` does not.

**A guide is data, and a step is a function that looks at the diary.** Each time something changes, the step under way is
asked what to say now, and answers with a `GuideLine` (the words, what they point at, the button) or `null` when it is
done. So a step holds no list of events, and one that was done in another way than the guide thought of is done too.
`GuideViewModel` listens to the diary and what is open in it, asks, and moves on. `QuickStart`, `GuideChapter`, `HelpTopic`
and `Tip` hold the texts. A look that changes something is not looked at in the middle of itself, but once it is over.

**A guide points with a `GuideTarget`, and a view marks a control with it:** `views:GuideRing.Marks="Save"` in XAML. That is
an *attached property*, a value that one class defines and any control can carry, as with `Grid.Row`. `GuideRing` goes round
the marked controls that are in sight and can be pressed. So no guide knows a view, and a test fails when
a target has no mark.

**While a guide runs, `GuideVeil` lies over the diary** with holes where something may be used. A `GuideLine` says what that
is: its target, and `Uses` for what else is needed, such as the text while it is written. The veil is one control that
is hit everywhere but in its holes (`ICustomHitTest`), so no view has to switch its buttons off. The keyboard does not
go through it, so `GuidedDiaryView` hears keys on the way in and `GuideKeys` says which may pass. A line that `IsFree`
holds nothing, for a sheet with too many ways through it. Where a target can't be found on screen the veil lifts.

**`GuidedDiaryView` lays the veil, the ring and the box over the diary,** which knows nothing of them. It puts the box clear of what is
under it, and hides the other Puff by setting the resource that shows it for `DiaryView` alone: a resource
is looked for from the control upwards, so the nearest one counts.

**`IGuideKeeper` is what is remembered of the guides,** in `settings.json` through `GuideKeeper`. Nothing there is worth a
message when it cannot be saved: at worst a tip shows once more.

**The size of a session is an interface.** `ISessionSize` is what the diary asks when a session starts and what the
settings change. `SessionSizes` has the choices, and takes any other number in the file as the usual one. The tests
hand in a size of their own.

**Closing the window waits for the last backup.** `Closing` cannot await, so the first request is
cancelled, the keeper finishes, and the window is closed again: at most ten seconds later, because
a folder on a lost network can hang for minutes. Work that reaches outside the data folder runs
through `Task.Run`, on another thread, so a slow stick does not freeze the window.

**Nothing in App blocks on a `Task`.** No `.Wait()`, `.Result` or `.GetAwaiter().GetResult()`:
the UI thread would wait for a continuation that can only run on the UI thread, and the app
hangs without a window. Fifth grep.

**The last-resort handler hangs off `Dispatcher.UIThread.UnhandledException`.** §5 says what
it tells the user. Inside the event it does as little as possible, as Avalonia's source asks:
it copies the exception, because the event's argument object is reused, marks it handled, and
posts the message to run just after. The message replaces the window's content, so nothing left
on screen can reach a view model that no longer matches the file, and closing the window ends
the app. A second failure, or one before a window exists, is left unhandled and crashes: a
handler that caught its own failure would loop forever.

**Startup shows the window before the diary opens, and after the settings are read.**
`OnFrameworkInitializationCompleted` cannot await, so it starts everything from a one-line
`async void`. The settings come first, because the theme and the window's place must be right when
it appears. They are one small file, and one that cannot be read counts as none (DESIGN §7). Avalonia installs its synchronization context before calling it (checked
2026-10), so the open resumes on the UI thread and may change what the window shows. An open
that throws rather than returning an outcome is a bug, and reaches the handler like any other.

## 7. Telemetry (checked 2026-07)

- **No telemetry ships in the app.** A compiled .NET app does not phone home; there is no runtime
  telemetry baked in. End users and their diaries are never touched. This is DESIGN §1's promise, and
  the ship-nothing-that-phones-home architecture is what guarantees it.
- .NET's own telemetry is **developer-side**: the SDK/CLI (`dotnet build`/`run`, and the newer
  Microsoft Testing Platform) send anonymous usage data from the *developer's* machine. Per MS docs
  it collects no personal data, doesn't scan code, and isn't embedded in the build.
- Opt out on the dev machine with `DOTNET_CLI_TELEMETRY_OPTOUT=1` (and
  `TESTINGPLATFORM_TELEMETRY_OPTOUT=1`). Optional hygiene; it has zero bearing on the promise to
  users.
- **Avalonia's build tools send telemetry too, also developer-side** (checked 2026-12). The
  `Avalonia` package brings in `Avalonia.BuildServices`, which reports anonymous usage data when
  the project is compiled: hashed project and machine names, Avalonia version, target framework,
  operating system. Avalonia states that built apps are unaffected. Opt out with
  `AVALONIA_TELEMETRY_OPTOUT=1`.
- The same reasoning covers editor choice and any future website funding model: what matters is what
  the **shipped binary** does.
