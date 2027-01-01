# Design

> **Inse.** Open-source, local-first study diary with spaced-repetition review.
> Code name **StudyDiary**. Repo: https://github.com/Makketeller/StudyDiary
>
> **What this file is:** product decisions and the reasoning behind them, so a future reader
> (or future me) doesn't re-litigate a settled choice. It changes rarely.
>
> **Reference rule:** STATUS.md and ROADMAP.md may point here; this file never points back at
> either. ARCHITECTURE.md is the one exception, because a decision recorded here often has its
> enforcement there — so this file may name it, but **never with a section number**, since
> ARCHITECTURE changes when the code does and its numbering will drift. If a paragraph here
> needs a version number, the paragraph belongs in ROADMAP.md instead.

---

## 1. What this is

A free, local-first desktop app for reviewing what you've learned over the long haul (designed
for 5+ years of continuous personal use). No cloud, no telemetry. Usable by non-technical
users: download, double-click, no runtime to install and no admin rights. Your data is yours:
plain local files, a readable export, and a backup that is a copy.

**Non-negotiables**

- Local-first. No cloud, no network dependency for core use.
- **No mandatory login.** A single user never has to think about accounts. Local **profiles**
  exist so several people *can* share one machine (§6) — purely local, never phoning home.
- Telemetry-free. Any "account" concept is for the user's own convenience, never data collection.
- Data portability: human-readable export; backup is "copy this"; restore is one click (§7).
- Longevity over cleverness. Favour the .NET standard library and low-maintenance choices;
  every heavy dependency must justify itself against long-term maintenance cost.
- **Cross-platform: Windows, macOS and Linux are all release targets.** Development happens on
  Fedora, but that is a dev-machine fact, not a scope narrowing.
- **Copyleft: GPLv3-or-later.** The promises above are only as durable as the licence that
  forces a fork to keep them. See below.

### Why copyleft

Commercial use and selling are fine; what is not fine is someone forking this into spyware,
adware or engagement-farming and shipping it closed. No OSI-approved licence can forbid a
*use* — the Open Source Definition bars field-of-endeavour restrictions — and ethical-source
licences are legally untested and not open source. Copyleft is the closest available fit: it
doesn't prohibit bad behaviour, but it forces anyone distributing a modified version to
publish the source, so user-hostile additions can't be made quietly. Losing companies who
won't touch copyleft is not a cost here: the audience is individual learners, not vendors
building products on top. **"or later"** so future FSF revisions can be adopted without
tracking down every contributor.

**No CLA, deliberately** — it is a structural guarantee against enclosure.

---

## 2. Domain model

The atomic unit is an **Entry**, made of three *independent* axes that must not leak into each
other. Keeping them decoupled is the core architectural rule of the whole app.

1. **Content** — what the entry is made of, i.e. what gets edited and rendered.
   Markdown as the container format, with maths, code blocks and images inside it (§9).
2. **Review shape** — how the entry is tested.
   - **Card**: a prompt is shown, the body hidden; you recall the answer, reveal, self-grade
     pass/fail.
   - **Note**: a single body you self-assess. Default presentation is still recall-first
     (cover → recall the gist → reveal), because passive re-reading is a weak study method and
     the testing effect is nearly free to bolt on.
3. **Scheduling** — the Leitner box state (§3). **Identical regardless of axes 1 and 2.**

**Design invariant:** content type and review shape have *zero* effect on scheduling. A maths
flashcard and a plaintext note ride the exact same ladder. "How often something is shown" is
decided entirely by axis 3 and nothing else.

**Not everything is an Entry.** The **DayLog** (§8) is a *separate entity* with no review shape
and no Leitner state. It exists alongside Entries, not as a fourth axis on them. Bolting
journaling onto Entry would break this invariant.

**Tags are not a fourth axis either.** An Entry carries a set of free-form tags, but they are
plain attributes — labels for finding and filtering. They must never reach the scheduler:
filtering *which* entries you are handed is a serving concern (§4), whereas a per-tag ladder
would make how often something is shown depend on its subject, which is exactly what the
invariant forbids.

**A source is not a fourth axis, and a paper is not an Entry.** A paper (§9) is a separate entity, as
the DayLog is: no box, never reviewed. An Entry may name the paper it came from and a page, which is
a plain attribute like a tag and never reaches the scheduler.

**One entry, one ladder — always (DECIDED).** An entry that asks several things at once, such as
a figure with several parts hidden (§9) or a future cloze deletion, still rides exactly one Leitner
state. Per-prompt scheduling would mean choosing a review shape changed the *granularity* of
scheduling — a violation of the invariant that is easy to miss, because nothing about it
looks like changing how often an item is shown. The cost is real: failing one blank returns
the whole entry to box 1, including blanks you know. The answer to that is not a second
ladder but a smaller entry — an entry that repeatedly fails is usually one entry holding
three facts, and splitting it is the correct fix rather than a workaround.

An entry needs a title or a body (DECIDED). The completely-empty entry is the one case every review shape rejects — a Card needs a prompt, a Note needs a body — so "at least one non-blank field" is the only content rule safe to enforce before the Card/Note axis becomes explicit. Which specific field is mandatory depends on that axis and is deferred with it; until then the constructor forbids only both-blank. Enforced there rather than in the UI because §7 expects hand-edited files and a blank entry parses as perfectly valid JSON, so the constructor is the last line of defence — the same reasoning as the Guid.Empty check.

**Editing changes an entry's words and nothing else.** Its id, creation date, place in the list,
box and review history all stay, so fixing a typo costs nothing. An entry rewritten into a
different question keeps its box too: the app cannot tell a typo from a new question, and asking
at every edit would make small fixes expensive. The next review sorts it out, since failing it
returns it to box 1. The app records when the words last changed and never reads that for
scheduling; an entry without it has never been edited.

Until review shapes are explicit, review reads the entry itself: a title is a Card's prompt,
with the body hidden until revealed. A title with no body reveals nothing; the grade is whether the
title's question could be answered.

**An entry without a question is kept, not asked (DECIDED).** With no title there is nothing to ask,
so neither review nor free practice serves it until it has one. It was first asked by its day, "What
did you write on 9 October?", which in use was a test of the calendar and not of the subject. The
entry is in the diary as before, the filter finds these (§4), and its page says in one line why it isn't
asked. No count of them is shown anywhere (§5).

- **This is serving, not scheduling (§4).** Such an entry has its box like any other, and the scheduler
  never learns that it wasn't asked. Once it has a question it is ready by the same rule as the rest.

Capture and browsing feel diary-like (dated entries you can flip back through). Review is
active-recall by default, because the stated goal is to actually learn.

---

## 3. Scheduling — spaced repetition (classic Leitner)

Deterministic: two people applying these rules to the same history *and the same ladder*
compute the same next review date. This is enforced structurally — see ARCHITECTURE on the
scheduler never reading the system clock.

### Box ladder

| Box | Waiting time while sitting in this box |
|-----|----------------------------------------|
| 1   | 1 day    |
| 2   | 1 week (stored as 7 days — see ARCHITECTURE on why there is no `Week` unit) |
| 3   | 1 month  |
| 4   | 6 months |
| 5 (cap) | 1 year, forever |

### Rules

- **New entry** → enters **box 1** on its creation day. First review = *created date* + box 1's
  interval.
  - The rule is uniform: **next review = the day you entered the box + that box's interval.**
    Creating an entry is how you enter box 1, so the first review needs no special case, no
    setting, and no separate lookup. Writing the entry *is* the first exposure.
  - There is no box 0. A box is a rung with its own interval *and* its own transitions, and an
    "unreviewed" rung would have neither: failing in it would have to promote you, and failing
    into it would re-review the same item every day forever. It would be an initial state
    wearing a box's clothes.
  - Wanting to look at something again the day you wrote it is served by **free practice** (§4),
    which is the correct semantics anyway — a same-day re-read is not evidence of retention and
    should not move a box.
- **Pass** → box `min(N + 1, top box)`. Next review = **actual review date** + new box's
  waiting time.
  - *The cap is the ladder's length, never a literal `5`.* A hardcoded 5 would mean adding a
    sixth box silently makes it unreachable, breaking the "adding a box is a one-line change"
    promise below. The ladder knows how many boxes it has; the scheduler asks it.
- **Fail** → box **1**. Next review = **actual review date** + box 1's waiting time.
  - The implementation must **look up box 1's interval** rather than hardcode a day, so that
    changing the ladder can never leave the fail path silently disagreeing with the table
    above. The ladder is the single source of truth. (Numerically identical today; that is the
    point — it stays correct when the ladder changes.)
- **Cap (box 5)** repeats at 1 year forever. **No auto-retire** — you keep things you learned
  years ago from silently rotting. **There is no archive either (DECIDED):** a course ends, and
  what it taught should not. An entry that is no longer wanted is deleted.

### Why anchor to *actual* review date, never scheduled date

The interval is a function of the **box**, not of elapsed time. Missing days (weekends,
illness, life) neither punishes nor rewards you — the ladder just stretches in wall-clock time
and continues. There is structurally nowhere for the app to shame you for lateness. A
genuinely forgotten item fails its review and drops to daily drilling; that is the system
working, not a penalty.

### Time granularity

Scheduling uses **whole-day dates**, not timestamps. An item ready "today" is ready all day.
This sidesteps most timezone and clock complexity. Timestamps may still exist on entries for
diary and browsing purposes; they just don't drive scheduling. Enforced in the type system —
see ARCHITECTURE.

### The ladder is data, not code

The ladder is an ordered list of intervals, one per box
— never hardcoded if (box == 2) branches. Consequences:

- Adding or removing a box is a one-line change.
- The whole scheduler sits behind an interface, so a future FSRS/SM-2 experiment is a swap,
  not a rewrite. FSRS/SM-2 are **deferred** (§11); pure Leitner is the MVP.

Concrete shape: a `LeitnerLadder` value holding an ordered list of per-box intervals, each
interval a `(count, unit)` pair where unit is day/month/year. Box numbers are **1-based**; the
list is 0-indexed. That translation lives in exactly one place (the ladder) and must not be
duplicated.

**Validation lives on the ladder, not on the interval (DECIDED).** `ReviewInterval` is a general
span of whole days, months or years — zero is arithmetically meaningful there, since `AddTo`
simply returns the same date. Positivity is a *ladder* rule: a box you wait zero days in is not a
rung. Putting the rule on `ReviewInterval` would bake a scheduling constraint into a type that
knows nothing about scheduling.

- `ReviewInterval` permits `Count >= 0`, rejecting only negatives.
- `LeitnerLadder`'s constructor validates `BoxIntervals`: non-`default`, non-empty, and every
  interval `Count > 0`.

Enforced at construction, because that is where an invalid ladder can come to be.

**The ladder is not a setting (DECIDED).** It works without anyone thinking about it. Readiness is derived
(§4), so shorter times would make many entries ready at once, which is the pile this app avoids (§5).

---

## 4. Sessions & review behaviour

Two distinct mechanisms, kept separate on purpose.

### The ready pool

- An item is **ready** when its next-review date ≤ today. "Ready" is *derived*, not stored.
- **Where "today" comes from.** The scheduler is forbidden from reading the clock, so something
  else must: exactly one seam in the App layer, a `TimeProvider` resolved once and passed down.
  See ARCHITECTURE.
- **A session holds 10 entries unless the user chose otherwise, and that is a stopping point, not a
  limit (DECIDED).** The settings offer 5, 10, 20 and 30. When a session ends and something is still ready, a voluntary **"keep going"** starts another session
  of the same size. There is no ceiling: grinding a backlog down in one sitting is the user's
  call, and actual-date anchoring (§3) means it cannot distort spacing.
- **Why the same size, and not 1.** What the number sets is how often a clean finish line is
  offered. One at a time turns every entry into a decision. A single number for every session is
  simpler, and "keep going" is then not a new idea, only another session straight away.
- **The size belongs to the computer, not to the diary (DECIDED).** It says how someone sits down to
  study and nothing about what they wrote, so it is in `settings.json` (§7) with the theme. It holds for
  free practice too, and a session under way keeps the size it began with.
- **Which entries a session serves (DECIDED).** Half of each session, rounded up, goes to the
  entries that have been ready longest, so nothing waits indefinitely when sessions stop early;
  the rest is drawn at random from what remains, so newly ready entries are not held behind a
  backlog. The session is then shuffled, so entries written together are not served together
  (interleaving, below). With no more ready than the cap, all of them are served, shuffled.
  "Ready longest" is the scheduler's next-review date, earliest first. The split is a serving
  constant like the cap. The review screen itself never mentions it. The *Review* button's tooltip, a tip over the first
  review, the guide and Help do, in one sentence they share, so that nobody has to read the README to know there is
  a system.
- **"Done for now" is always available, and stopping is never noticed.** It sits on the review
  screen at every point. Stopping mid-session records nothing and counts nothing; what was not
  reached simply stays ready. A session is a finish line on offer, not a commitment that can be
  failed — which, more than the batch size, is what keeps a large pool from overwhelming.
- **The latest answer can be undone (DECIDED).** Pass and Fail sit side by side, and pressing the
  wrong one is expensive: a wrong Fail sends an entry back to box 1, a wrong Pass can put it out
  of sight for a year. So after every answer the screen says what happened and when the entry
  comes back ("Passed. Back in a year."), with **Undo** beside it. Undo brings the entry back with
  its answer showing, in the box it was in, as if the button had not been pressed. It is offered
  until the next answer or until review is left, the end of a session included, and reaches back
  one answer only.
  - **No "are you sure?", on any box.** A question that is nearly always answered yes is soon
    clicked without reading, and costs a click every time. Undo costs nothing when it is not
    needed. For the same reason it has no threshold: it appears after every answer, not only on
    entries with long waits. Reopen if wrong answers still get through in real use.
- **Review is always available.** With nothing ready, the session says so in one plain sentence
  and offers the way back. A hidden or disabled button would leave a new user wondering why on
  their first day, before anything is ready.
- **Every session has the size that was chosen, the first one too (DECIDED).** Up to 1.0 a review with more ready
  than one session holds opened with two entries, to make starting easy. In use it was one stop too many and moved
  all the others: to 12 and 22 in place of 10 and 20. "Done for now" is there at every entry, so a whole session asks for
  nothing more than a short one did.
- The backlog shrinks through ordinary use and is **never surfaced as a number or counter**.
  The end of a session offers "keep going" or does not; it never says how much is left.
- During review, an optional toggle reveals the DayLogs for **the entry's created-day** (§8)
  once the answer shows — not today's DayLogs. Free practice has it too.

**Important separation:** all of the above is a *serving* concern — how items are handed out of
the ready pool. It does not touch scheduling or the definition of "ready", so it cannot corrupt
spacing. It is pure UI/session logic and lives in the UI layer, not the domain.

### The ready session defaults to unfiltered

Everything ready today, all subjects mixed, with tag filtering available as a deliberate choice
rather than the default path.

**A filter lasts for one session (DECIDED).** The Review button always starts with everything, also
while the diary's list is filtered. Reviewing only what the list shows is a button of its own beside
the filter, and the next session is unfiltered again. A remembered filter would be a default nobody
chose.

Filtering the ready session corrupts no spacing — but in practice, always choosing chemistry
leaves the German entries ready indefinitely: the system stays honest (no penalty, no counter,
§5 holds) while the user quietly stops learning German. Interleaving also beats blocking
pedagogically, and Anki's deck model pushes users toward blocking by construction. Mixing by
default is a real advantage, not just a simpler UI.

### Free practice / drill

- Reviewing **any** entry for extra reps, because you feel like it — ready or not. Practising a
  ready item doesn't consume it; it stays ready and still comes up in the real session.
- **Free practice does NOT move boxes and does NOT reschedule anything.** Pure bonus study that
  leaves the real schedule untouched. This is what stops "extra practice" from silently
  corrupting spacing.
- Architecturally this is enforced by *absence*: free practice simply does not call the
  scheduler. There is no "practice mode" flag inside the scheduler that could be got wrong.
- **It practises what the diary's list shows,** so filtering the list (below) is how to choose:
  "just chemistry", "things I wrote this week", or everything. It asks before it starts:
  all of them, shuffled or by date, or a random handful.
- **Tags can be chosen where it starts (DECIDED).** An entry with any of the pressed ones comes, since
  two subjects before an exam means both. They narrow what the list shows, and one button there takes the whole
  diary instead. The choice is for that practice alone: the list stays as it was. A tag that every entry
  or none has is not offered, as it would change nothing.
- **The latest answer can be undone here too.** Nothing was rescheduled, but the wrong button would
  still leave a false record.
- **Free practice IS recorded in review history (DECIDED).** History cannot be backfilled, and
  FSRS is trained on *every* exposure, not only the scheduled ones. A practice event is
  appended with `isPractice: true` and `boxBefore == boxAfter`.
  - **The flag lives on the persisted event, never in the domain.** It is a fact about what
    happened, readable only by a future FSRS trainer and by nothing else. If a
    `LeitnerScheduler` ever branches on it, enforcement-by-absence has been thrown away.

### Filtering

**One filter, wherever there is a list to narrow (DECIDED):** the diary's list, free practice, a
ready session when asked for, and the readable export (§7). Search is the same thing: both ask which
entries match.

- **What it can ask:** tags (all of these, any of these, not this one, or none at all), the day an
  entry was written, the day its words last changed, the paper it came from (§9), whether it lacks a
  question (§2), and words in its title, body or tags. A # in front looks for a tag that begins so. Of an image that is its label, never its file name. The date reads the entry's
  created-day; it is not a tag. What is asked of different things must all hold.
- **A filter that is on says so,** in words, on every screen it affects, with the way to turn it off
  beside the list. It is never saved: the app opens on the whole diary.
- **An entry does not vanish while you work on it.** One that stops matching because it was edited or
  tagged stays in the list until the filter changes. A new entry that does not match turns the
  filter off, because what was just written must be in sight.
- **A tag is listed while an entry has it.** One that is asked for stays after its last entry lost it, until
  the filter lets go of it.
- **A tag can be found by typing** once there are more than fit in a glance, here and where free practice starts. Those
  in use stay in sight whatever is typed.
- **It never says how many of its entries are ready.** "#physics (12 ready)" is the backlog as a
  number (§5).
- **It is serving logic in the UI layer.** The domain never learns that filtering exists.

### Searching everything

**One search over the entries, the daily log and the text inside papers (DECIDED),** in a place of its own
beside them. The filter narrows a list to work on, and this finds something again.

- **Every word must be there,** and words in quotation marks belong together. For an entry they may be
  spread over its title and body. For a paper they must be on one page, except those that are in its title,
  authors, journal or year: "berg edge" finds the pages about edges in Berg's paper. A `#` in front asks for
  a tag, as in the filter.
- **Capitals, accents and kinds of dash make no difference,** so "schrodinger" finds "Schrödinger".
- **Small slips are forgiven:** one letter wrong, missing, too many or swapped in a word of five to eight
  letters, two in a longer one. Not in shorter words, where "band" and "bond" are both meant, and not in
  numbers. When nothing at all is found, a word with a slip may also be the beginning of a longer one, so
  "topolgic" finds "topological" while it is being typed.
- **The word itself comes before one like it.** First the words that are it or begin with it, then those
  that hold it, as "knowledge" holds "edge", then those spelled almost the same. Within each the newest is
  first. A paper with the word itself on some pages shows only those pages.
- **What is found is shown in its sentence,** and a click opens it: the entry, the day of the log, or the
  paper at that page with the word lit up. Coming back, the search is as it was.
- **Formulas in what is found are drawn.** One is shown as typed only when the word was found in its LaTeX.
- **The page says what can be typed,** with an example of each, before a search and when nothing was found.

---

## 5. Anti-toxic-debt principles (product-wide)

Hard constraints, not nice-to-haves. They shape schema and UI.

- **Never surface accumulating debt.** No "N overdue", no red late badges, no guilt counter,
  no streak-shaming.
- **Positive framing only.** The vocabulary is "**ready for review**" / "**ready today**", not
  "due" / "overdue". The word "due" should not appear in the UI.
- Missed items don't pile up as visible failure; they quietly stay *ready* until you get to them.
- Combined with actual-date anchoring (§3), the app is *structurally incapable* of telling you
  you're behind.

**The sharp test for anything that displays a number: can it go down?** A figure that can
decrease will be read as a report card however warmly it is worded. Monotonic counts (entries
written, reviews done, days studied) are safe. **"You know 340 things" is not** — a bad week
makes it 320 and it becomes a score you can lose. So are retention percentages and accuracy
rates.

**A list is not a score, but a denominator is.** Naming specific things — "here are twelve entries
you wrote in 2026 and still know" — describes the list in front of you, and a count of the items
in that list is a description of the list. What turns the same words into a score is a
**denominator or a comparison over time**: "twelve of your forty entries from 2026" invites the
subtraction, and a bad week makes it nine. The set behind such a list may shrink without the
display becoming a scoreboard, provided nothing on screen says what it shrank from.

Two harder cases, kept because both are things a reasonable person will propose again:

- **Per-box distribution.** Box 1 filling up looks like failure when §3 is working exactly as
  intended. The cost of hiding it is real: it is the one signal that would tell you an entry is
  trying to hold three facts. That diagnosis belongs on the entry, not in a chart.
- **A GitHub-style contribution heatmap.** Retrospective rather than loss-framed, but what it
  communicates loudest is the empty squares, and consecutive runs are legible whether or not the
  UI names them. Rejected on the judgement that it cannot be rendered without becoming a streak,
  not on a finding that it is one.

**No filter reads review history, for now.** "Failed recently" and "box 1" are lists, which the rule
above allows, but each is a list of failures with a name on it, and "ready soon" is a forecast of
work. None is needed to find or practise a subject. Reopen for a real use, one filter at a time.

What may ship instead is **retrospect, not scoreboard**
— a day resurfaced because the calendar came round to
it, not a figure telling you how you're doing. "A year
ago today you wrote this, and here's what you journaled that day."

### Looking back (DECIDED)

A page called "Look back", in the navigation like any other. It is never opened for you, has no badge,
and never shows on the review page. It reads the diary and changes nothing in it.

It is **memory lane**: a path over hills with a stone for every day written on, Puff on the stone of the day
that is shown, and that day on a card in the sky. Until 0.27 everything was on one page under each other,
and it was too much at once to be inviting. So the card shows **one thing at a time**.

- **It opens on one day.** The card has the day's log. A single picture stands beside the words, and a day with one short
  line has it in large letters. What was learned that day is behind a button, "3 things you learned that day",
  each as a line that unfolds in place. A day without a log lists them at once.
- **It does not depend on coming on the right date.** Of the seven days around the date a year ago it
  takes the one with most on it, since the day itself may have been empty or the app closed. With none
  there it goes on to two years ago and further, then to half a year, three months, a month and a week,
  and then to any old day.
- **A day comes back only after half a year,** as long as there are others. So the page is new each time,
  whether someone comes daily or twice a year. Which days were shown is a setting of this computer (§7).
- **Opening an entry from it is not leaving.** The entry has a small "Back to Look back" button, which leads
  to the page as it was left: the same day, what was unfolded, and the place on the page. "Look back" in
  the navigation does the same while that entry shows. From anywhere else it is a new visit.
- **From the day the stones lead on,** to the days written on before and after it. The nearest two have their dates
  under them, and each tells how far away it is and the first line written there when it is pointed at. "Surprise me"
  jumps to any other day. All stones are equally far apart, so a time without writing is never seen as a gap.
- **Puff goes there too:** on foot to a day close by, and on its wings to one further off, within three seconds
  however many years away. The card has changed already, so nobody waits for it. Where the computer is set to show
  less motion, Puff is there at once.
- **The sky follows the clock.** The morning begins at 5, the day at 9, the evening at 17 and the night at 21, each going over
  into the next. The sun comes up on the left at 5, is highest at 12, moves over to the right, and goes down at 21. The moon
  goes the same way from 21 to 5. They keep to the sides, so nothing to read is ever over them. The hours are fixed: the
  app does not know where it is, and will not ask. All of it is made of the theme's colours (§10), and
  text on it is as readable as anywhere.
- **Nothing younger than a week is an old day.** In the first week the page says what will come.
- **"Still with you" shows a few entries that are still known,** one at a time behind a bed of flowers, and
  others at each visit. *Still known* means that
  the latest scheduled answer was a pass, after a wait of a month or longer. This is the only claim about
  memory the app makes. An entry that is failed leaves them and nothing is said about it. How many
  are known is never shown, because that number can go down.
- **At the bottom stand the first day and how many entries and reviews there are since.** They fall only when
  someone deletes an entry or undoes an answer. Practice is not counted as a review. Days studied is
  left out, though it only grows: beside the first day it tells how many days were missed.

**This is a bet, not a finding**. The evidence on
loss-framing and extrinsic motivation supports the
direction, but it is drawn from classrooms and
workplaces rather than solo adult study, and some
people genuinely do well on streaks. This app takes a
side instead of making it configurable, because a
toggle is itself a suggestion — and the person most
likely to switch streaks on is the one this section
exists to protect. Reopen if a real user asks, not preemptively.

---

## 6. Accounts & profiles (local, multi-user)

- **Local profiles only.** Purpose: let several people share one computer, each with their own
  entries and schedule. Not authentication to a server; nothing leaves the machine.
- **Video-game / Netflix model.** Pick a profile like choosing a save slot — no login friction.
  A **default profile** exists so a solo user never has to create or think about one.
- **The first run creates the default profile without asking.** It is named `"Default"`, stored
  in `profile.json` like any profile's name, and shown only once there is a picker.
- Each profile owns its own data (its own Entries + Leitner state + DayLogs). Profiles do not
  see each other's entries.
- **No passwords in MVP.** Optional local password-protection is a deferred nicety and is
  local-only — nothing to do with cloud auth. See §8 for why it stays deferred.
- Profiles and "import a save file" (§7) are the **same machinery**: an imported file either
  becomes a new profile or replaces the current one's contents, and the app asks which — see §7.

---

## 7. Data, backup & restore

Backup must be trivial and restore must be *even easier* — an explicit MVP goal.

- **The data is one folder per profile**, containing the two JSON files described below,
  a `recovery/` folder of the app's own copies, a `damaged/` folder once a damaged file has
  been found, a `pre-upgrade/` folder once a newer version has taken over an older diary, a
  `lock` file that says the diary is open, an `attachments/` folder once an image is added, and a
  `papers/` folder once papers do. A `captured/` folder holds what quick capture wrote until the
  diary takes it in (§9).
  Backup = copy that folder somewhere safe. The app
  helps the user find or produce it — a "reveal my
  data" action, a backup action — rather than making them hunt through app-data folders.
- **Import COPIES, never moves, by default.** Moving would silently delete the user's only
  backup from where they put it. "Move" may exist later only as an explicit, clearly-labelled
  option. Restore must never be able to destroy the source it restored from.
- **"Your data" answers one question first: is the diary backed up? (DECIDED)** The page says so in a few
  words, with the button for a backup under them. Everything else is behind four lines named by what
  someone wants to do, and one opens at a time. The page is mostly met tired or after a mistake, when a
  wall of text is worst. New things for the data go behind one of the lines, not onto the page.
- **MVP scope is import / restore, NOT sync.** Bringing a file in is simple. *Merging* two
  divergent histories (same entry, different box on two machines — which wins?) is a genuine
  tarpit and is deferred (§11).

### File shape: header and payload, in two files

`System.Text.Json` ships in the BCL, so it adds no dependency, and JSON *is* the human-readable
export format §1 promises — two concerns collapsed into one.

A profile's data folder contains:
```
profile.json      the header — small, plaintext forever
payload.json      everything else — entries, review history, DayLogs
attachments/      the images in entries and log posts, once there are any
recovery/         the app's own copies — see Recovering from a damaged file
damaged/          damaged files kept aside — see Recovering from a damaged file
pre-upgrade/      the diary as an older version left it — see A copy before an upgrade
lock              empty; held while the diary is open — see One window per diary
```
The header carries `schemaVersion`, the profile id and name, and an `encryption` field (`"none"`
in MVP). **The payload is one self-contained blob**, which is what "encryption-ready schema"
concretely means: when encryption arrives, `payload.json` becomes ciphertext and the header says
so. The profile picker still works without a password, because it only ever reads the header.

**Two files rather than one, deliberately.** Nesting the payload inside the header document would
force a choice between two bad options: either the payload becomes a JSON-escaped string (so the
file is double-encoded and no longer pleasant to read by eye, breaking §1's human-readable
promise), or encrypting it changes the document's *shape* — which is exactly the schema change
this design exists to avoid. Two files keep both promises: the payload is a normal readable JSON
document today and an opaque blob later, and neither file ever changes shape.

The cost is that atomic write-then-replace covers two files rather than one, on every save. The
header is written with the payload each time, and first, because its `schemaVersion` must
describe the content beside it: a header left at an older version beside newer content would
let an older app call that content damaged, which the recovery rules below forbid. Header first
means a crash between the two can leave the stamp ahead of the content, never behind it, and
ahead only makes an older app refuse the file as newer.

Two rules follow, and both must hold from the first release:

- **Nothing outside the payload may contain user text.** A profile *name* is chosen by the
  user and stays plaintext so the picker can show it — an accepted, stated leak.
  Attachments are the other one: they are files in `attachments/`, not payload content, so
  they stay plaintext even if the payload is ever encrypted. Encrypting them is a separate
  problem with its own answer (they are read on demand, not with the payload), and is
  deliberately not solved here.
- **Nothing may depend on reading part of the payload without reading all of it.** Byte-range
  reads, or a future index sitting outside the payload, would both break the envelope.

### Backup and share are different artifacts

**A backup is everything; a share is entries only.** These are separate artifacts, not one file
with a checkbox.

| | Backup | Share |
|---|---|---|
| Contains | the whole data folder, except the app's own recovery copies | entries and tags only |
| Purpose | your own safety net | handing material to someone studying the same thing |
| Lands as | a profile | entries inside the recipient's current profile |

A share file omits box state and review history deliberately: your box 4 is not your colleague's
box 4, and review history is a record of *your* recall, not a property of the material. Imported
entries therefore enter box 1 with fresh ids and the recipient's creation dates — they are new to
them. (Whether that date should be the recipient's or the sender's is unexamined — §12.)

**A share never contains papers either.** Most are a publisher's copyright, and passing one on is not
this app's to do. What becomes of an entry's source in a share is open (§12).

**The share export must never contain DayLogs, and this is a UI rule as much as a format one.**
Accidentally mailing someone your journal is the worst thing this app could do, and "I unticked
the wrong box" is a real failure mode. Entries-only is what the share button *does*; including
everything is the separately-named backup action, not an option on the same dialog.

**A share may be narrowed before it is sent.** The tag and date filters that serve free practice
(§4) also choose what goes into a share — "my thermodynamics entries from this term". Narrowing
only ever removes entries from a share; it is never a route to adding anything the table above
excludes.

**A share file is read, never written back.** The schema policy below refuses a newer file
because an app saves its own files over themselves, and a share is not one of those: importing
reads it once and creates new entries. So an app meeting a share written by a newer version
imports what it understands and says what it could not — an entry arriving without its tags is a
smaller loss than a refusal, and the sender's copy is untouched either way. A share that is
damaged rather than new is still refused, like any file that will not parse. A non-additive
change to the share format would need its own answer; nothing planned is one.

### A backup is one zip file

**DECIDED.** A folder of loose files is easy to copy half of; one file is moved, mailed to
yourself or dropped on a stick whole. It is an ordinary zip holding the profile's folder as it
is, so any computer can open it and read the JSON inside without this app.

- **Everything in the profile's folder is in it,** whatever later releases add, with four
  exceptions, and one more in automatic backups (papers, below). `recovery/` is left out: those
  copies protect against a mistake on this machine, and thirty old versions of the diary would make
  every backup many times its size. The `lock` file and half-written temporary files are left out
  because they mean nothing anywhere else, and `captured/` because the diary takes what is in it in
  before the backup is made.
  `damaged/` and `pre-upgrade/` are in it, because nothing else holds what they hold.
- **It is checked before it counts.** A backup is read back with the same check a profile faces
  when it opens, and only then given its name, so a file with a backup's name is a whole backup.

### Automatic backups

**The user chooses a folder and the app keeps backups there by itself (DECIDED).** A button only
protects someone who remembers to press it. Off until a folder is chosen, and never asked for.
The app never talks to a network: if the folder belongs to a synced service, that is the
service's doing and the user's choice.

- **Taken when the diary has changed since the last one:** when the app closes, when it opens if
  closing did not manage it, and once a day while it stays open. The app compares the diary with
  the newest backup rather than remembering whether it made one, so a crash, a stick that was
  not plugged in and a deleted backup are all made good the same way. A diary with no entries and
  no daily log is not backed up, since there is nothing to lose.
- **The app writes only inside a folder it makes itself,** `Inse backups`, in the folder the
  user chose (choosing that folder itself means the one it is in), with one folder per diary inside it. One
  from before the app was called Inse keeps its name and stays in use. A new diary on a new computer therefore never
  crowds out the backups of the old one.
- **The newest ten are kept, and the first of each of the last twelve months that has one.** Older
  ones are deleted. This is the second exception to nothing being deleted automatically (below).
- **A chosen folder that is missing is never created.** A stick that is not plugged in would
  otherwise get its backups on the very disk they are meant to outlive.
- **A failed backup is a sentence, not a number.** While the last try failed, the diary says that
  the backup did not work, why, and that the diary itself is saved. It never says how long ago
  the last good one was, because that figure only grows (§5). The date of the newest backup is
  on the "Your data" page for whoever looks for it, also while backups fail.

### Automatic backups keep each paper once

**DECIDED.** A paper hardly ever changes once it is added, and a few hundred of them outweigh the rest of
the diary many times over: at 3 MB each, 200 papers are 600 MB, and in every one of up to 22
automatic backups that is 13 GB.

- **Automatic backups leave `papers/` out of the zip** and copy each paper once into a folder beside
  the zips, in the same place. A paper in there is never deleted by the app.
- **A PDF that another program changed is copied again, beside the first.** The system's viewer can save
  a highlight into the file. Restoring takes the newest copy, and nothing is written over.
- **A backup made with the button holds everything,** papers included. It is the one to carry to
  another computer.
- **Restoring an automatic backup takes the papers from the folder beside it.** If one is missing the
  restore still goes through, names it, and the entries written from it keep their words. Its PDF can
  be chosen again on the paper's page.
- **A copy made before a restore leaves papers out,** because a restore deletes no paper.

### Restore is not the same as import

Both start with a file picker, and the app cannot tell from the file which the user meant. So it
asks, in the user's words rather than the format's:

- **"Restore this backup"** — replaces the current profile's contents.
  The obvious case: you lost data and want your file
  back. Destructive by intent, so it confirms, names
  the profile being replaced, and first copies that
  profile's folder to a pre-restore/ folder beside the
  profiles. Restoring over the wrong profile is one
  misclick away and there is no cloud
  to recover from; the copy is what makes it undoable.
  The copy is a backup like any other, one zip file, so
  undoing a restore is restoring that file.
  Pre-restore copies are kept and never removed
  automatically —  same reasoning as orphaned attachments below: a local-first app with no undo
  should not delete things the user did not point at.
- **"Add as a new profile"** — creates a profile from the file, leaving everything else alone.
  The case where a file arrives from another machine or another person.
- **Importing a share file** offers neither: it adds entries to the current profile, because a
  share file has no profile to be.

Restoring into the current profile never merges. It replaces. Merging is sync (§11).

**What a restore replaces is the diary: the header and the payload.** The archives beside them,
`damaged/` and `pre-upgrade/`, gain whatever the backup holds and lose nothing, and `recovery/`
stays. A restore therefore deletes no file, and a crash in the middle of one leaves either the
old diary or the restored one.

**Going back to one of the app's own recovery copies is a restore too,** with the same question
and the same copy kept first. The app offers every recovery copy that opens, not only the
newest: the newest is right after a damaged file, and wrong after a mistake noticed days later.

### Bringing back one entry

**An entry that is gone can be brought back from any copy (DECIDED),** a recovery copy or a
backup, with its box and its review history as that copy holds them. Everything written since
stays.

- **Every copy of the diary is looked through at once,** so nobody has to know which one an entry is in.
  Each entry is offered once, from the newest copy that holds it. One copy, or a file from elsewhere,
  can be chosen instead. Backups of another diary in the same folder are left out until then:
  everything in them would look deleted.
- **Only entries that are gone are offered.** Bringing back an older version of one that still
  exists would mean choosing between two histories of the same entry, which is merging (§11).
- **Log posts are not offered (§8),** for now. One deleted by mistake comes back only by restoring
  a whole copy.
- **An entry brings its paper back with it,** PDF and all, if the diary has lost that too. A deleted
  paper is not looked for by itself: like a log post, it comes back with a whole copy.
- **No trash can.** A "deleted" marker in the file is one that every list and the ready pool must
  remember to skip, and forgetting once puts deleted entries into review.

### A readable export

**One markdown file per entry (DECIDED):** its title, the day it was written, its tags and its body,
in a new folder where the user chooses. An entry that came from a paper says so in words, with the
paper's name and the page, but no PDF is copied: a folder of notes is easily handed on, and most papers
may not be (above). It is what makes leaving easy for someone who does not
read JSON. It holds no box and no review history, so it is not a backup, and says so where it is
offered. Nothing reads it back in. While the diary's list is filtered (§4), the export can be of
only what it shows, as a second button: exporting everything stays what the first one does.

**The daily log is exported apart (DECIDED),** by a button of its own, into a folder of its own, as one
file for each day. Leaving must be as easy for a journal as for entries, so it can be exported. But a
folder of readable entries is the easiest thing in the app to hand to someone, so no such folder ever
holds the log, and no box to untick decides it.

### The format is written down

**`FORMAT.md` describes every file and key (DECIDED),** so a diary can be read without the app, from
a short script in ten years, say. It is its own file because its reader is someone holding a diary
and not this project. It says what each value is; why is said here.

### Settings are not part of the diary

**What belongs to this computer rather than to a diary lives in `settings.json`, beside the
profiles (DECIDED).** The folder for automatic backups is the first such setting: its path means
nothing on another machine, so it must not travel in a backup. The file holds nothing a diary
needs. The theme and the window's place are kept there too, so every profile on the computer shares
them, whether the bird shows (§10), which folder the app itself is in (§10), how many entries a session holds (§4), how many recovery copies are kept, where each paper was left, because turning a page is no change to a diary (§9), how large each text is shown (§10), and which old days
"Look back" has shown (§5). If it cannot be read the app starts with none set, says so, and leaves the file alone until
the user chooses a setting again.

### One window per diary

**While a diary is open, a second copy of the app says it is already open, and opens nothing
(DECIDED).** Two windows would each hold their own version in memory, and whichever saved last
would silently wipe out the other's changes. The lock is held by the operating system on a file
in the profile's folder and is let go when the app ends, a crash included. A lock that is only a
file existing would outlive a crash and lock the user out of their own diary.

Quick capture (§9) is not a second copy in this sense: it never opens the diary.

### Attachments live beside the file, not inside it

Images are stored as files in an `attachments/` folder **beside** the JSON, not as base64 bytes
inside it. Base64 inflates the bytes by about a third, but the real cost is that the JSON is
rewritten whole on every save — an embedded diagram would be re-serialised every time you edit an
unrelated entry's text. Keeping them out also keeps the main file readable and text diffs sane.
**Decided, not open.**

- **An attachment is referenced by bare filename, never a path — with the original name kept
  as a label.** Attachments are named from a generated id plus the extension for what the file
  holds (`a3f2c9d1b07e.png`) and resolved relative to the data folder at load time. An absolute path
  breaks the moment the folder is copied to another machine, which is the whole backup story;
  the user's original filename breaks the moment two `diagram.png` files meet. So the original
  name is stored alongside the reference as a **label only** — nothing ever resolves through
  it. It exists because `a3f2c9d1b07e.png` tells the user nothing about which image is missing,
  while `benzene-ring.png` does: a missing-file message shows both, recognisable name first.
- **Attachments are never shared between owners.** Every attachment belongs to exactly
  one Entry or one DayLog; pasting the same image twice writes two files with two ids.
  Deduplication would create a hidden edge between a journal post and an Entry, and any
  export that carries an Entry's attachments would then have a route by which a journal
  image leaves the machine — the failure mode this design works hardest to prevent.
  Reference counting is also the thing that makes deletion dangerous, as the next bullet
  declines. Duplicate bytes are the cheaper mistake.
- **Orphans are tolerated, not collected.** Deleting an entry or a DayLog leaves its
  images behind. A stray file is harmless, and a delete path that removes files is a
  delete path that can remove the wrong one. If the folder ever grows uncomfortably, a
  "find unreferenced attachments" action can report them for the user to delete — but
  nothing deletes files automatically. This is a stated non-goal, not an oversight.

- **An image is kept the moment it is added, not when the entry is saved.** A cancelled entry
  therefore leaves a stray file, like a deleted one does.
- **Pasting text that names an image copies the image too,** so an entry made from another's words
  has files of its own.
- **Backups hold the images** and check them like the rest. An automatic backup is also made when an
  image has come back that the newest one lacks. An entry brought back from a backup brings its images.
- **The readable export copies each entry's images beside its text,** under the same names, so any
  markdown program shows them. The daily log's export does the same.

LaTeX and code need no attachments: they are text inside the markdown body, and maths is rendered
live rather than stored as images.

### Review history

Recorded from the first release that persists anything, though nothing reads it until FSRS.
Append-only per entry: `reviewedOn` (`DateOnly`), `outcome` (Pass/Fail), `boxBefore`,
`boxAfter`, `isPractice`. **One exception: undoing the latest answer (§4) removes its event.** A
misclick is not something the user recalled or forgot, so keeping it would make the log false.
Nothing older is ever removed or changed.

`boxBefore`/`boxAfter` are stored rather than recomputed because replaying the log under a
*changed* ladder would reconstruct boxes that were never true — the log records what happened,
not what today's rules imply.

It lives on the persisted entry, not the scheduler, which stays stateless and clock-free. The
App layer appends the event. **History cannot be backfilled**, which is the whole reason it
lands in the thin slice rather than with the feature that first reads it.

### Schema version and migration policy

**`schemaVersion` bumps with every minor and major release (DECIDED)**, whether or not that
release changes the file. A patch never bumps it, since a patch is a bug fix only. It stays its
own integer rather than a copy of the app version, because minors restart at every major and
`schemaVersion` must only ever go up.

- **`schemaVersion` is a single integer** at the top level of `profile.json`, starting at 1 in
  the first release. It is the one key no release may ever rename, move or retype, because it
  is how every older app learns that a file is newer than it: it is read on its own, before
  anything else in the file is judged. A version below 1 was never written and is damage.
- **An app reads every file at or below its own `schemaVersion`.** A property a later release
  added is read as *absent → default* when an older file lacks it, never as an error.
  `System.Text.Json` already does this; the rule is simply that such a property is never marked
  required and its absence never throws.
- **Everything else is required.** A property may be absent only if a file written by an earlier
  release could legitimately lack it. Anything else missing means the file is damaged, not old,
  and it is refused like one that will not parse. So every property the first release writes is
  required, and so is every property of an object that did not exist before — a DayLog without
  its id is damaged, whichever release introduced DayLogs.
- **A key the app does not know is damage, not something to skip.** Skipping it would drop it
  at the next save, which is the silent field-dropping this section forbids. It arrives through
  the one door the version check cannot see: the version lives in `profile.json`, so a
  `payload.json` copied on its own from a newer install arrives unchecked. A key given twice is
  refused for the same reason, since keeping one copy drops the other. The cost falls on
  hand-edits: a key added by hand stops the file opening, and the recovery path below is what
  makes that survivable. A key the app deleted without saying so would be worse, because the
  user would believe it had been kept.
- **Reading old files is a promise from 1.0.0 on (DECIDED).** No release drops it, a major one included. A stranger who
  puts years into a diary has to know that before the first entry. It is written for users in FORMAT.
- **An app refuses every file above its own `schemaVersion`.** It says so and refuses to write,
  rather than loading a partial object and saving it back with the unknown fields dropped.
  Silent field-dropping on save is the one way a local-first app destroys data it was trusted
  with. The message says the file was saved by a newer version and asks the user to update.
  Below it, collapsed like the details on a damaged file (below), sit the version of this app and
  the two format numbers: the file's and the highest this app reads. They are called formats, since
  "version 27" is read as a version of the app. Most users never need them. They are what shows
  that a development build wrote the file, when no newer release exists to update to.
- **Why every release, and not only the ones that change the file.** Both close the hole (§13),
  but bumping only on a format change needs a judgement at every release, and one missed
  judgement reopens it. Bumping every time needs none. The cost is that an older app refuses
  some files it could have read, which only matters when a file moves between versions.
- **A change that is not additive needs migration code.** Renaming, re-typing or repurposing a
  field means an older file no longer reads correctly as *absent → default*, so the newer app
  has to convert it.
  Removing a field counts too: an older file still carries the key, and the rule above would
  refuse it. That code lives in `StudyDiary.Data` behind `IEntryStore` — never in
  Domain, which has no idea files exist.
- **Hand-edited files are expected, and the failure mode depends on what broke.** The format is
  readable on purpose and "reveal my data" is a shipped action, so someone will eventually move,
  rename or delete something. A **missing attachment** renders as a visible placeholder in that
  one entry and nothing else changes — the entry keeps its reference, so restoring the file fixes
  it, and nothing rewrites the payload to "clean up" a reference the user may be about to
  restore. A **payload that will not parse** is the opposite case: the app says so, names the
  file, and **refuses to write**, for the same reason a newer file is refused. Partial load
  followed by a save is how a local-first app destroys the data it was trusted with. A payload
  that parses but describes something impossible — an entry in box 0, one with neither title
  nor body, two entries sharing an id — is refused the same way, because skipping the bad entry
  and loading the rest is exactly that partial load. The app then offers a recovery copy (below).

### A copy before an upgrade

**The first save over an older version's diary keeps a copy of it first (DECIDED).** Every release
bumps `schemaVersion`, so that save locks every older version out. If the new version has a bad
bug, the user must be able to go back with their notes. Recovery copies do not cover this: within
about a week of daily use, pruning has removed every copy in the old format.

- **Taken before the first save, not when the diary opens.** Looking at a diary in a new version
  changes nothing, so there is nothing to go back from yet.
- **Both files, byte for byte, in the profile's `pre-upgrade/` folder,** one folder per upgrade,
  named for when, like a recovery copy. If the copy cannot be made, the save does not happen.
- **Inside the profile, not beside it like `pre-restore/`.** A pre-restore copy has to sit outside
  the folder a restore replaces. This one does not, so it stays with the diary it belongs to and
  goes wherever that folder is copied.
- **Never removed by the app,** and never offered when a file is damaged: recovery copies answer
  that, and are newer.
- **Restoring a recovery copy an older version wrote is an upgrade too,** and keeps that copy.

Going back is done by hand: close the app, copy the two files from `pre-upgrade/` over the two in
the profile's folder, and open the older version. Anything written since the upgrade is not in
them.

### Recovering from a damaged file

**A non-technical user who damages the file must be able to recover without editing JSON
(DECIDED).** Refusing to write (above) is what keeps the data safe, but on its own it is a
lockout: the notes are intact and unreachable, and the only way back is editing JSON by hand. So
the app keeps its own copies and offers one back.

- **Checked once, when a profile opens.** The app reads the files only then and holds everything
  in memory afterwards, so that is the only moment damage can matter. An edit made while the app
  is running is simply overwritten by the next save. No watching, no polling.
- **A file that opens but was changed outside the app is reported, not refused (DECIDED).** When a
  profile opens, the app compares it with its own newest copy and says how many entries are gone,
  new or different. It cannot tell a mistake from an edit made on purpose, so it undoes nothing:
  the copies are still there, and an entry that is gone can be brought back.
- **Recovery copies are the app's own, kept in the profile's `recovery/` folder.** Not hidden —
  a file cannot be hidden from the person who owns the machine, and trying would contradict §1 —
  just out of the way and named for what they are. Each is a byte-for-byte copy of `profile.json`
  and `payload.json` taken together, so a copy of the payload *is* the payload for the two rules
  above: if the payload is ever encrypted, so are its copies. Attachments are not copied; a save
  never rewrites them, and a missing one already has its own answer. Each copy is a folder
  holding the two files, named for when it was taken like a damaged folder
  (`2026-10-08_14-30-12+0200`: the local time, then how far it is from UTC, so the hour that
  comes twice when clocks go back still sorts), and is taken once a save has succeeded, so the newest copy is always
  the last good save.
- **A copy is taken at every save, and two kinds are kept:** the newest twenty-five, and the
  first copy of each of the last seven days the app was used. The newest copy alone means a
  hand-edit loses nothing; twenty-five is more than one review session at the default cap,
  which is twenty saves, because a review saves twice (ARCHITECTURE.md). After a longer session it
  is the day's first copy that reaches back before it. The daily copies
  reach back past a bug that has been writing for a while, which recent copies cannot, since a
  bug copies itself into every copy taken after it starts. Days of use rather than calendar
  days, so someone studying weekly reaches back seven weeks. The numbers are not format: changing
  them changes no file of the diary.
- **The user can keep more of the newest, and never fewer (DECIDED).** "Your data" offers 25, 50 and
  100. A setting that could reach zero would switch recovery off and bring back the lockout above. While
  `settings.json` cannot be read nobody knows what was chosen, so no copy is deleted.
- **A save never replaces the file with one the app cannot read back.** Each new file is read
  back with the same check a profile faces when it opens, before it replaces the old one.
  Failing that check is a bug in the app, not damage, so the app stops and says so in plain words.
  It leads with what is safe, that everything saved
  before is still in the diary file, then that the last change may not have been saved: one
  message meets every bug, and not every bug interrupts a save. Below it, collapsed like the
  details on a damaged file, sit the technical details for a bug report. It does not carry on,
  because what it holds in memory no longer matches the file. A bug that writes an unreadable
  file then costs one change, not everything since it started. The check proves the file
  readable, not right; the older copies are for that.
- **A save that fails for a reason outside the app meets the same message (DECIDED for 0.1.0).**
  A full disk, a denied permission or a file held by another program is neither damage nor a
  bug, but it leaves the file unchanged just as a failed check does, so everything the message
  says stays true. The message says the app ran into a problem, not that it is at fault, and its
  details carry the system's own words, such as "No space left on device", which name the cause.
  Telling these apart from bugs needs each system's error codes, and is deferred (§11).
- **Except for words just written: they stay (0.27.1).** When a new entry, an edit, a log post or a paper
  can't be saved for such a reason, its sheet stays open with every word in it, gives the system's own
  reason, and can be saved again. The words are nowhere else, so closing the app would lose them. The
  change is taken out of memory too, so what the app shows still matches the file.
- **When a profile will not load, the app offers the newest copy that does,** in plain words,
  saying when it was taken so the user knows what may be missing:

  > Your diary couldn't be opened, so nothing has been changed. Inse keeps its own
  > copies, and the most recent one is from today at 14:30. Open that copy instead?
  >
  > The damaged files have been kept at `…`. You can look at them yourself if you want to.

  It leads with *nothing has been changed* because that is true, and it is what someone who has
  just broken something needs to hear first. Declining changes nothing further, and the profile
  stays closed. Below the message, collapsed, sit **details for fixing the file by hand**: which
  file was refused, the line where reading stopped when there is one, where in the file, and the
  reader's own message. Collapsed, because someone who never touched the file has no use for
  them; there, because someone who did can fix a typo in seconds rather than lose their edit to
  a copy. The reader's wording is shown as it is, not translated: it is written for developers
  and changes between .NET versions, so matching on it would break silently. The line is
  counted from 1, as editors count; the reader's message counts from 0 in its own text, and the
  details say so beside it rather than rewrite it.
- **The damaged file is kept, never deleted.** It is copied aside *before* the question is
  asked, so the path in the message is real whichever answer the user gives. They may have
  made deliberate edits worth salvaging, or know someone who can fix it — the same reasoning
  as pre-restore copies. Both files are kept as found, byte for byte, not only the one that
  broke: restoring a copy replaces both, so a hand-edit in the healthy one would otherwise be
  lost. They go into the profile's `damaged/` folder, one folder per time damage is found,
  named for when (`2026-10-07_14-30-12+0200`), and never into `recovery/`: the app may delete
  recovery copies and never these, and separate folders make that a matter of where files
  live. Opening the same damaged diary twice keeps it twice; the copies are small, and every
  message points at a path that is real. With neither file there, as when both were deleted
  by hand while copies remain, nothing is kept, and the message leaves that sentence out
  rather than point at an empty folder.
- **If no copy loads, say so. Never fall back to an empty profile.** Opening an empty diary and
  saving it would replace years of notes with nothing: the partial-load-then-save failure in its
  purest form.
- **Newer is not damaged.** A file whose `schemaVersion` is higher than the app understands gets
  its own message (above) and is never offered a copy — restoring one would silently throw away
  everything the newer version wrote.
  That is why the version is read before anything else is checked:
  a newer file carries keys this app has never seen, and judged by
  the unknown-key rule it would look damaged.
- **The app may delete its own older recovery copies and its own older automatic backups, and
  nothing else.** The two exceptions to nothing being deleted automatically, and narrow on
  purpose: both are files the app made by itself and the user never placed, in folders the app
  made, and one is only removed once newer ones exist. The damaged file, pre-upgrade and
  pre-restore copies, backups the user made with the button, and attachments are never removed by
  the app.

**Recovery copies are not a backup.** They sit on the same disk as the file they protect, so they
cover a mistake in the file or a bug in the app, and nothing about the disk failing. A backup is
the whole folder somewhere else, and the app's job there is to help the user make one. Different
problems, so deliberately different names.

**Taken from the first release that writes a file.** A copy that was never taken cannot be
offered — the same reason review history cannot be backfilled.

---

## 8. Daily diary / journal (optional)

- A **DayLog** is optional free-form writing attached
  to a *calendar day* — **any number per
  day**, per profile. Never mandatory; most days may have none. Multiple posts a day is
  the diary behaviour people actually have, and forcing one blob per day is a constraint
  a user can impose on themselves if they want it.
- **The day is the unit that gets surfaced, not the post.**
  A DayLog carries its own id, a created-day and a
  timestamp for ordering within it; "the log for 3 March" is every DayLog with that created-day,
  in the order written. This is why the review toggle below shows a day rather than a text.
- **A post has no title (DECIDED).** The day is the heading, and the time stands small under each post. A
  title would ask for one more thing before writing a line about the day.
- **A new post belongs to today, and to the day its sheet was opened (DECIDED).** What is begun at
  23:50 and saved after midnight is about the day that ended. There is no writing for an earlier day:
  "what you wrote that day" stays true. Reopen if real use asks for it.
- **A post can be edited and deleted,** and keeps its day. When its words last changed is recorded, as
  for an entry (§2).
- **Only days with something written are listed.** No empty days, no calendar with gaps, no streak: a
  day without a post is not something to look at (§5).
- **The log is a screen of its own beside the diary, and shows one day at a time (DECIDED).** A list of days
  with their texts beside the chosen day's own was too much to look at at once. The page opens on today, and
  round arrows lead to the written day before and after, whose names they say. It is never mixed into the
  diary's list.
  - **What was learned that day is one line under the posts,** such as "Two things you learned that day". The
    entries unfold from it in place.
  - **Today has a box to write in on the page itself.** A few lines need no sheet over the day. A picture, a
    formula or anything else from the tools takes the words along to the writing sheet. An earlier day has no
    box, since nothing is written for it.
  - **All days are a page of their own,** the newest month first and in it a round button for each written day.
    Pointing at one says how it began. The page is only there when asked for.
- **The log can be read back as a book (DECIDED),** apart from any studying: the written days one after another,
  as in a paper diary, two pages at a time and with the whole window to itself. It opens at the day the log was
  on, with a bookmark there, or at its first page.
  - **A month begins on a new page.** A day that fits on a page is never split, and a longer one goes on on the
    next. Everybody's book has the same pages: it grows and shrinks with the window, its text with it.
  - **A page turns,** by the arrows, the mouse wheel or the keys, and a slider under the book leads to any other
    time. Where the system asks for less motion the new pages are there at once.
  - **What was learned on a day is one line there too,** and the entries lie on a slip of paper over the book.
    They are there to be read: nothing is covered, nothing asks for an answer, and no box moves.
  - **Nothing about the reading is recorded,** not that it happened, how far it went or when. An unread
    mark would be a debt (§5). The bookmark is gone when the book is closed.
  - **It never says how many days there are,** or were missed.
  - **"Look back" (§5) picks a day for you; here you choose where to begin.**
- **A DayLog is NOT an Entry** (§2). No review shape, no Leitner state; never reviewed, never in
  the ready pool. Journaling is a separate entity, full stop.
- **A DayLog's body is the same markdown container as an Entry's (§9).** Images, maths
  and code all work in a journal post, because there is one content pipeline and one
  renderer — not a reduced journal format sitting beside the real one.
- **Surfaced during review, optionally.** After you answer or reveal an Entry, an optional
  toggle shows the DayLogs for *that entry's created-day* — "what you journaled the day you
  learned this". Pure read; touches nothing in scheduling.
  - **It is offered only when that day has something,** and it is closed again for every entry, so it
    is there when asked for and never in the way. L opens and closes it. Each post has its time
    beside it.
  - Emergent nicety: reviewing a fact months later can resurface the context and mood of the
    day you first wrote it.

### Privacy

- **Baseline: already private.** Local-only, no cloud, no telemetry means diary text
  **never leaves the machine** over any network. There is nothing to opt out of.
- **Profile separation is a UI convenience, not a privacy boundary.** With no passwords
  in MVP, anyone who can open the app can click another profile and read its DayLogs;
  anyone with OS-level access can read `payload.json` directly. **Say so where it
  matters** — one line of explanatory text when a profile is created, and no lock icons
  or "private" labelling anywhere in the picker. Implying a boundary that doesn't exist
  is worse than not having one.
- **MVP decision (DECIDED): ship local-only privacy, no encryption.** The bet is that the
  overwhelming majority of use is a personal machine, and that a user on a shared one will
  calibrate what they write — provided the app has told them the truth, which is what the
  note above is for. Encryption-at-rest stays deferred (§11) rather than rejected: §7's
  header+payload shape and the two rules stated there are what keep the door open, and they
  hold from the first release for reasons that have nothing to do with encryption. Nothing
  is built for it and nothing is maintained for it.
- **Reopen if a real user asks for it** — the machinery is a BCL feature and a threat model
  to own, not a rewrite.

---

## 9. Content

Markdown is the **container format** everything else sits inside, not a peer of the items below
it. Plain text is valid markdown, so nothing written before markdown lands needs migrating.

| Content | Status | Notes |
|---|---|---|
| **Markdown** | **MVP** | Bold, italic, headings, lists, links, fenced code. |
| Images | **MVP** | Attach and display. Stored beside the file (§7). |
| Maths via LaTeX + live preview | **MVP** | Inline and block maths inside markdown (`$...$`, `$$...$$`), rendered live beside the input. **mhchem (`\ce{H2SO4}`) is a hard selection criterion for the renderer, not a nice-to-have** — choose one without it and chemistry notation is permanently unavailable. |
| LaTeX cheat sheet / **insertion palette** | **MVP** | Searchable panel of common maths and mhchem commands. Clicking a symbol inserts the command at the cursor (`\frac{}{}` with the cursor parked in the first blank). Extends the markdown toolbar rather than adding a second mechanism. Delivers most of a visual editor's value cheaply, and teaches LaTeX by osmosis. |
| Syntax-highlighted code blocks | **MVP** | Fenced markdown code with per-language highlighting, for code and pseudocode entries. |
| Visual (WYSIWYG) maths editor | **Deferred** | A project in itself. The insertion palette is the stepping stone. |
| Papers (PDF) | **Decided** | Read inside the app, with entries made straight from the page. See below. |
| Drawn molecules | **Decided** | Benzene rings and similar: by name, by clicking, or from a SMILES code. See below. |
| Graphs | **Decided** | Curves, polar curves, paths, maps, surfaces and vectors, drawn from their formulas. See below. |
| Physical constants | **Decided** | A panel to look one up and write it with its unit. See below. |

### Formatting is markdown + a toolbar, not WYSIWYG (DECIDED)

Avalonia's rich text editor and its official Markdown control are **paid Pro-tier components
requiring a licence key**, which a free GPL app cannot use; building a rich text engine is the
same size of project as the deferred visual maths editor. A toolbar that wraps the selection in
markdown syntax gives the Word gesture (select, click **B**) with none of that — and it is the
*same* mechanism as the LaTeX insertion palette. One concept serving both.

The toolbar has everything one click away, in groups: bold, italic and heading, then the two lists, then
link, code and image, and then the science: symbols, graph, constants and molecule, from what every science
uses to what one does. Those four say their names, since nobody guesses them from an icon. Where there is no
room for the names, in a narrow window or beside an open panel, the names go and the order stays. An
"Insert" menu was tried in drawings: a shorter bar, and one more click each time.

Each button has a key, named when the pointer rests on it, and pressing bold, italic, heading, a list or
code again takes back what it did. The toolbar stands above the question and the answer, because it works on
both: on the one written in last.

**Nobody has to know markdown to use what it can do.** So the code button opens a list with every
language the app colours, and inside a block it ticks the block's own: another one changes it, and the
same one again takes the block away. Its key does what fits the text without asking.

### How an entry's markdown is read (DECIDED)

- **The title is markdown too,** wherever it is drawn: a question can need code, a formula or
  chemistry as much as its answer does. The diary's list draws it too, only smaller. Its
  running text keeps the title's size, and a heading in it does too.
- **A single line break stays a line break.** Standard markdown makes it a space, which would run
  together every entry written while the body was plain text.
- **No word goes missing.** Whatever the app does not draw, such as HTML or an image on the web, is shown
  as it was typed.
- **Nothing is fetched.** An address in an entry is never contacted by the app. A link opens in the
  user's own browser, only when clicked, and says where it goes before that. Only web and mail
  addresses are links: a click must not start a file on the computer.
- **A link is read as people write one.** The `https://` may be missing, and a link with only one half
  filled in is still one when that half is the address.
- **The app draws entries itself.** Markdig, which has no dependencies of its own, reads the markdown,
  and RaTeX draws the formulas. The ready-made controls for Avalonia were tried and rejected: each brings
  code that loads images from the web, and two of the three could not draw chemistry.
- **Code is coloured when its language is named** after the ``` that opens it, and is plain otherwise.
  The app never guesses one: a wrong guess colours wrongly. Keywords, strings, numbers and comments get
  a colour and nothing else does, because the point is to read the code, not to check it.
- **The app colours code itself too.** Of the libraries tried, TextMateSharp has no MATLAB, and
  ColorCode takes MATLAB's transpose for the start of a string, so `x' * y'` came out half as text.

### How formulas are read (DECIDED)

- **`$…$` is a formula within a line, `$$…$$` one on lines of its own,** as in most markdown apps.
  Chemistry is `\ce{…}` inside either.
- **Text boxes and the list show what was typed.** The app's font would draw `->` as an arrow, and that is
  turned off there.
- **Money stays money.** The formula begins right after its first `$` and ends right before its last,
  on the same line, and no digit follows. So "$5 and $6" is text, and "the $n$th level" has a formula.
  `\$` is always a dollar sign.
- **An unfinished formula takes nothing with it.** Until its closing `$$` is there it is ordinary text,
  and an empty line ends the search for one, as it ends a formula in LaTeX.
- **A formula that cannot be drawn is shown as typed,** marked, with the reason. Never in red.
- **A formula copied out of an entry is LaTeX again.**
- **Formulas take the colour of the text,** so they follow every theme. One that sets a colour itself
  keeps it, except black, which a dark theme would hide.
- **The preview is always there** while writing, title and body as the diary will show them, and typing
  never waits for it.
- **The diary's list draws formulas too,** in the title and in the line under it. It is a list of short
  lines, so a formula there is never taller than two of them: a taller one is drawn smaller. One that
  cannot be drawn is shown as typed, and the entry's page says why.

### The symbol panel (DECIDED)

- **It writes what a person would have typed,** dollar signs and `\ce{…}` included where they are missing.
  So nobody has to know LaTeX, and whoever looks at the text learns some.
- **It goes on from what is there.** In a formula it adds to that formula. A power goes on what stands
  before it, and what is selected fills the first blank.
- **Tab goes to the next blank,** and after the last one out of the formula. Anywhere else Tab does what
  it always does.
- **Symbols are found by ordinary words,** such as "divide" for a fraction, and by their LaTeX. The
  keyboard is enough: Ctrl+M, a word, Enter.
- **A question finds them too,** such as "how do I write an equation system?". It is still a search
  and not a chatbot: it can only answer with symbols that are in the panel, so never with code that is
  wrong.
- **It has as many symbols as the app can draw,** and opens with the everyday ones. The search looks
  through all of them, and a button under the everyday ones shows the rest. Chemistry is there by name
  too: arrows, states, bonds, constants and units. Drawn molecules have a sheet of their own, below.
- **A symbol can be drawn,** for when someone knows its look and not its name. The panel shows the six
  that look most like the drawing, and a click writes one. Single symbols only, never a whole equation:
  that needs a large model, and a small one gives wrong code with confidence. Under the six stands how
  many of the symbols drawing knows, with a way back to the search, which knows them all. Eight would push that
  line out of sight and hardly find more: the right one was among six for 96 of 100 test drawings, and
  among eight for 97.
- **A drawing is compared with example drawings,** and nothing learns from it, keeps it or sends it. The
  examples come from Detexify and Hand TeX under the Open Database License, so they are a file of their
  own with that licence, and not part of what the GPL covers.
- **Something with rows, such as a matrix, gets a line of its own** when the cursor is on an empty one.
- **It is closed until asked for,** then stays as it was left until the app closes.

### Images (DECIDED)

- **Added with a button or by pasting,** a picture or a copied file. PNG, JPEG, GIF, WebP and BMP.
- **A screenshot has a button beside it,** wherever words are written, and works as in quick capture below. It lands
  where the cursor was.
- **While writing, an image is a small tag with its name,** and how many of its parts are hidden, never the
  line of markdown it is saved as. In the text it is one thing: the cursor steps over it, and deleting
  takes all of it.
- **An image stands on a line of its own,** at its own size or as wide as the page. Words typed on
  both sides of it end up above and below.
- **A photo is shown the way the camera was held,** and a picture that says how large it is meant to be is shown
  at that size.
- **Clicking an image does not open it larger.** Zoom makes it larger with the text (§10).
- **A figure with a clear background gets paper under it,** so that black axes stay readable in a dark
  theme. White, or dark under one with light lines and nothing dark in it. The file is not changed.
- **In the title too,** so a question can be about a figure. In review it is then in sight before the
  answer, like the rest of the question.

### Drawn molecules (DECIDED)

- **Nobody has to know chemistry's codes.** A molecule is found by its name, with over a thousand in the app,
  or put together by clicking. Pasting a SMILES code, which Wikipedia gives for most, is the third way and
  never the only one. All three work without the network.
- **To put one together, click the molecule and then pick what to add.** Only then are the pieces shown, and
  only those that go there. The other way round, a tool first and then the place, is how chemistry programs
  do it, and has to be learned.
- **The app keeps the chemistry right.** Hydrogens follow by themselves, and an atom that has no room for
  another bond says so. A molecule the app knows gets its name, however it was made.
- **The entry keeps the code and not a picture,** so the drawing is sharp, follows the theme, and can be read
  by any chemistry program. The app places the atoms each time. One put together by hand can therefore be
  turned another way in the entry than it was in the sheet.
- **While writing, it is a small tag with its name,** as an image is. The preview has a button to change it.
- **Its name is never on the page beside it,** not in review and not for a screen reader, since the name may be
  what is asked. The diary's list names it only when an entry has no words at all. The search finds it by name.
- **Metal complexes stay images,** since they come out in loose pieces. Molecules whose rings bridge each other,
  such as morphine, can be crowded.

### Graphs (DECIDED)

- **A formula is written as people write one:** `2x`, `sin 2x`, `x²`, `√x` and `|x|` all work, and so does a
  comma in a number. A button writes each function for whoever does not know how it is typed, and an empty
  sheet offers ready-made curves to begin with.
- **It is drawn at every key,** and a formula that is not right yet says why in plain words while the others stay.
- **What x to show is chosen, and how high follows by itself.** A curve that goes to infinity shows its middle
  part, and its two sides are not joined.
- **Six kinds in one window,** each a button with its name: curve, polar, path, 2D map, 3D surface and vectors. The
  curve comes first and stays as simple as it was. What was written for one kind is there again on the way back.
- **A letter in a formula gets a slider,** as the `a` in `sin(a x)` does. It is for looking what the letter does
  while writing, and the entry keeps the number it was left at.
- **A surface is turned by dragging it,** or with the arrow keys, wherever it stands, in the diary and in review
  too. It begins as it was left while writing, and turning it elsewhere changes nothing in the entry.
- **Colours come from the theme.** Blue and orange, which colour-blind people can tell apart, when a map or a surface
  has values on both sides of 0, and one colour from pale to strong when it doesn't. A scale says what they mean.
- **Vectors are all as long as each other, and the colour says how strong they are.** Drawn to length, the ones close
  to a charge would cover the rest, and most of the others would be dots.
- **An axis can be logarithmic,** for curves only. The numbers on it stay ordinary numbers. Such an axis has no place
  for 0, so when x begins there or below, ticking the box moves the start above it, and unticking moves it back.
- **Three curves at most,** each with a colour and a kind of line of its own, so nobody has to tell them apart
  by colour alone.
- **The entry keeps the formula and not a picture,** so the graph is sharp, follows the theme and can be changed.
- **While writing, it is a small tag,** as an image is. The preview has a button to change it.
- **One curve does not say its formula,** not in review and not for a screen reader, since the formula may be
  what is asked. With more curves a line under the graph says which is which, or they could not be told apart.
- **No measured points,** and so no error bars and no fits. The programs people measure with do that better, and a
  figure from one is an image.

### Physical constants (DECIDED)

- **Looked up by name, symbol or a question,** such as "mass of the electron", in a panel at the side like the
  symbols. One panel is open at a time.
- **The values are CODATA's of 2022,** which come with the app. Four digits, or all that are known with how
  uncertain the last ones are.
- **A click writes the symbol, the value and the unit** as an ordinary formula, so any program that shows LaTeX
  shows it. In a formula being written it is the value and the unit alone.
- **What is written stays.** A later list of values changes no entry.
- **While writing, it is a small tag with its name,** as an image is. One with other digits, typed by hand, is a
  formula like any other.

### Hidden parts of a figure (DECIDED)

Labels on a phase diagram or the parts of a setup are best recalled where they stand. So any part of
a figure can be hidden, and review covers it until it has been recalled.

- **The user draws a box over each part,** on a figure in the question being written or on one just picked
  from a paper. The figure's file is never changed.
- **A figure with parts hidden is part of the question,** so only a figure there offers to hide some.
  The upper box is then always what is asked and the lower one what is recalled, nobody has to work out
  where a figure "belongs", and it stays in its place on screen when the answer shows. One that is put
  into the answer by hand is shown covered below the question, and goes to the question when its parts
  are changed. Without a question such an entry is not asked (§2).
- **Covers come off one at a time or all together.** A click lifts a cover or puts it back, a key lifts
  the next, and revealing the answer lifts them all. Which were lifted is not recorded.
- **There is one Pass or Fail for the entry,** however many parts are hidden (§2). A figure that keeps
  failing for one label is better split.
- **Where nothing is asked, the parts are only outlined:** on the diary's page and once the answer shows.
- **It is no review shape of its own and nothing new to choose.** A figure with parts hidden and no words
  to ask for them asks "What is hidden here?". For that reason it can be saved from a paper without a word typed:
  choosing what to hide is the thinking that the question box is there for.
- **The parts are written in the text, after the image's name,** in percent of its size, in the place
  markdown has for a caption. So they are copied, undone and exported with the image, hold at any size,
  and can be read without the app. Other markdown programs show the whole figure.

### Quick capture (DECIDED)

Most notes are lost between having the thought and getting to where it is written down. A shortcut
opens a small window over whatever is on screen, for an entry or a post in the daily log. Ctrl+Enter
saves it and the window is gone.

- **It has two tabs, *Entry* and *Daily log*.** An entry has a question, tags and an answer, in the order
  of the writing sheet, and the cursor starts in the question. A first version had one box and left the
  rest for later. In use that gave entries that could not be asked, and a second round of work on each.
- **Any of it may stay empty,** as long as there is a question, some text or a picture. Nothing marks an entry as
  lacking something (§5). A source is added in the diary.
- **What is in one tab stays when the other is saved,** for the next time the window opens. A post belongs to
  the day the window was opened (§8).

- **It works from the first start.** The app sets Ctrl + Alt + N by itself, once, and leaves it when
  something else has those keys. It was first off until turned on, since an app shouldn't take keys
  unasked, but nobody saw the point of turning on what they had just installed. Keys that are removed
  stay away.
- **It is in the menu too,** where a click opens the window and the keys stand below the name. So it is found
  before the keys are known.
- **The window says which keys open it,** and *Change* there takes the next keys pressed. Nobody has to
  know what a command is to use the app.
- **Going back to Ctrl + Alt + N is one button** while other keys are asked for.
- **A screenshot is one button in the window.** The window goes out of the way, the user marks a part of
  the screen, and it comes back with the picture. On Linux it is the desktop's own tool that opens, so
  it works as people know it. A picture can be pasted as well.
- **A picture shows as a picture,** below the words of either tab, with a button to remove it. The line of markdown that
  stands for it appears only once it is an entry.
- **The shortcut is the system's own,** which starts the app with `--capture`. An app that listens for keys
  itself has to run all the time, and on Linux under Wayland it may not listen at all. This works
  whether the diary is open or not, and nothing runs in between.
- **Keys that something else has are not taken,** nor any with fewer than two of Ctrl, Alt and Shift held
  down, which programs need for themselves.
- **A desktop the app can't set it on** gets the command to copy into its keyboard settings. That is every
  Linux desktop but GNOME and those built on it.
- **What is saved is an ordinary entry,** of the day it was written, in box 1, or an ordinary post. There
  is no inbox to empty, which would be one more pile (§5).
- **An open diary shows it when its window is next used,** and a closed one when it opens. What is on the
  page then stays there.
- **Closing the window keeps the words.** They are there the next time, since a slip must not cost them.
- **It stays above other windows,** so that a value can be read off the one behind it.

### Papers (DECIDED)

Reading papers is where much of what a researcher learns comes from, so the diary knows about them.
Settled on mockups before any of it was built.

- **The place is called Papers and takes any PDF,** books and lecture slides too. The name says at once
  what it is for, and the page says the rest.
- **A paper is a PDF, its BibTeX, or both,** with a title. The PDF is copied into the profile's folder,
  so a source keeps working when the downloads folder is emptied. BibTeX is pasted in and read by the
  app; nothing is ever looked up online. The empty box says where to find it, since not everyone who
  reads papers knows.
- **BibTeX is kept as it was pasted,** and authors, journal and year are read from it each time, so what
  is shown and what "Copy BibTeX" gives cannot disagree. Text the app cannot read is kept too, and says
  so. Only the title is the user's own to change.
- **An entry can name its source,** a paper and a page. **In review it appears with the answer, never
  before,** for the reason tags do (§10): where something comes from is a hint.
- **A click on a source opens the PDF at its page,** from the diary and from review, where the session
  waits as it was. A paper without a PDF has only its own page to show.
- **A source is set like a tag.** It is chosen while writing or added later, it is not an edit, and
  nothing asks for one. A diary without papers never mentions it. The page is counted from 1, as the
  reader and other PDF viewers count, not as the journal printed it.
- **Deleting a paper takes nothing that was written from it.** Those entries keep the paper's name and
  the page as plain words, and lose only the link.
- **Your own words come first.** An entry made from a page asks for the question and an answer in your
  own words, with the passage below them. Writing the entry is the first act of learning it, and an app
  that turned a paragraph into an entry with one click would have taken that part away.
- **The passage is the user's choice each time:** included as text, included as a picture, or left out,
  with only the source kept. It is included unless they say otherwise.
- **An entry from a page needs a question or some words of the user's own,** like any other entry. A
  passage alone cannot be saved, except a figure with parts hidden, which is a question.
- **Text is kept as a quote, and reads as it did on the page.** Words broken at the end of a line are
  made whole, and signs that markdown would take for its own are written as plain ones.
- **Equations are kept as pictures.** A PDF holds placed letters and not the equation, so as text a
  fraction comes out as scattered symbols. A click on one that has its own line picks the whole of it.
- **A small formula within a sentence is written so that it means the same,** in the passage's text: "m²"
  and not "m2", and a root with brackets around what stands under its bar. What has no small sign of its
  own in Unicode stays as it was. The search still finds "m2", which is how it is typed.
- **A click picks the whole paragraph,** also when it goes on in the next column or on the next page. The
  entry names the page the paragraph begins on. A manuscript's line numbers are left out of the text.
- **A picture from a page is a little larger than in print,** so that its letters are as large as the
  diary's own, and has the detail for a screen of twice the usual sharpness.
- **Words begun beside a page are kept** when another passage is picked, and until the app closes when
  the paper is closed.
- **A paper takes the whole window, and its pages stay white in every theme.** Figures are made for
  white paper, and turning their colours round changes what they say.
- **A paper reopens where it was left:** the page, the place on it and the zoom. Looking up a source
  does not move that place, until another page is turned to from there.
- **Links and the table of contents in a PDF work,** and after a jump there is a way back. An address on
  the web opens in the browser, only on a click, and only web and mail addresses are links: a PDF comes
  from others, and must not start a file or a program on the computer.
- **A PDF locked with a password asks for it every time.** The password is used to open the file and is
  never saved.
- **A paper can have one summary entry,** and never has to. A button on its page starts an ordinary
  entry with the question already written: *What did "…" show, and do I believe it?* It names the
  paper, because in review the source is out of sight until the answer. The page only has the button
  and does not ask the question itself: shown there, it read as a task to be done.
- **The text of a paper is taken out once,** when it is added, and kept so that it can be searched (§4). It
  is not part of the diary: it lies outside the diary's folder, is in no backup, and is made again when it
  is gone or the PDF changed. The text of a deleted paper is deleted. A paper that cannot be searched
  inside, such as a scan or one locked with a password, is named under the results, or it would seem to
  hold nothing.
- **No reading list.** Nothing marks a paper unread or counts how many are, for §5's reasons.

**The engine is PDFium,** the part of Chrome that draws PDF pages, and not the browser. Its cost is
stated in §13.

---

## 10. UX principles

- **Intuitive like a new video game, not like default Anki.** A first-time user should
  understand the core loop without a manual. Anki's unintuitive defaults are a known, common
  complaint — this is a differentiator. The profile picker (§6) is an application of this.
- **Sensible defaults + progressive disclosure.** Power is available but not in your face.
- Choosing a content type or review shape must never feel like a commitment that changes how
  often an item is shown (§2 invariant).

### The look (DECIDED)

Settled on mockups before any of it was built. Which release brings which part is ROADMAP's.

- **The diary is three panes:** navigation and tags on the left, a compact list grouped by day in
  the middle, the chosen entry on the right, set for reading. A list stays usable at hundreds of
  entries, where one long page or a wall of cards does not. The line between the list and the entry
  can be dragged, for longer titles or for more room to read. While there is nothing to list, the page
  has the room to itself and says how to begin.
- **The navigation is in three groups (DECIDED).** On top is writing: *New entry*, the one coloured button, with
  *Quick capture* below it. *Remember* has review and free practice. *Read* has the diary, the daily log,
  papers, looking back and search. As one list, things to do and places to go stood mixed, and each release made
  it harder to read. Writing has the colour because every entry starts there.
- **Writing is a sheet over the diary.** The text is on the left with its preview beside it, and
  the symbols (§9) in a panel at the side. The question is as high as its text, up to five lines,
  and a dashed line sets it apart from the tags, which are easily taken for it. The line between
  question and answer can be dragged, and so can the one between text and preview. The diary stays
  visible, dimmed, behind the sheet. A new entry that is cancelled keeps its words until the app
  closes: a slip must not cost a page of writing.
- **Review is the diary page with its answer covered.** The date and the question stand at the top
  as they do in the diary, and revealing uncovers the answer in place, so nothing jumps. The cover
  is the same size for every entry: its height must not hint at the answer. Tags come below the
  answer and only with it, because the subject is a hint too. The buttons sit in one small bar at
  the bottom, "done for now" among them. Pass is key 1 and Fail is key 2. Space reveals and keeps
  going, U undoes, C lifts one cover off a figure, and Escape is "done for now". Each key is shown on its button.
- **The filter sits where its result is.** Search is above the list, with the rest of the filter
  folded away behind a button beside it. The navigation names every tag, and a click there or on an
  entry's own tag shows that tag alone. In review a tag is not a button, since a click would leave
  the review.
- **The daily log is one day on a card,** with nothing beside it but the navigation (§8). Its book goes over the
  navigation too.
- **Papers have their own list and page,** in place of the entries. What was written
  from a paper is listed there in the order of its pages.
- **The search over everything is a place too,** with what it found grouped by where it is: entries, papers,
  daily log.
- **Looking back is a place too,** a picture as large as the page with one card on it (§5).
- **Free practice is the review page,** with a line at the top saying that it is practice.
- **Fail is never red.** It is a plain button beside Pass, for §5's reasons.

### Zoom (DECIDED)

A long question with formulas and a figure has to be seen as a whole, and small signs have to be readable.

- **Each text on the writing sheet has its own size:** the question, the answer and the preview. *Zoom all* takes a
  step with the three of them, and each keeps its lead over the others until all are set back to 100%.
- **An entry that is read has one size,** the same in the diary and in a review, since it is the same page.
- **Everything in the text grows,** pictures and formulas too, and the lines are broken anew so that nothing has to be
  scrolled sideways.
- **50% to 300%, in steps,** and a press on the number goes back to 100%.
- **The sizes are remembered,** for the computer and not the diary (§7), because they fit a screen and a pair of eyes.
- **The keys are a browser's:** Ctrl with +, − and 0, and Ctrl with the mouse wheel for the text under it. Alt in place of
  Ctrl takes only the text that is written in.

### Themes, not light and dark (DECIDED)

The user picks one of a set of colour themes, some dark and some light, and the app keeps to it
**whatever the system's setting is**. The light ones come first. A new diary opens in Sage, a light green
that the blue bird stands out against, until another is picked. Following the system would mean choosing
a pair of themes rather than one, and would change the look of the diary at times the user did not choose.

- **A theme is colours and nothing else.** Layout, fonts and sizes are the same in all of them, so
  a new screen is designed once.
- **Every theme is readable:** at least 4.5:1 contrast between any text and what is behind it. A
  theme that cannot meet that is not shipped.
- **Code has three colours of its own,** one set for the dark themes and one for the light. Taken from
  the theme they would not differ from each other in Ink and Paper, which have no other colours.

### The name, the logo and the bird (DECIDED)

The app is called **Inse**, Swedish for realizing something: the moment it makes sense. It is said "in-seh".
The code name stays, and so does the data folder `studydiary`, so that no diary is ever moved for a name.
The logo is the bird as a notebook.

**The bird is Puff.** It is made up rather than a real kind, and drawn with round, simple shapes. It keeps
its colours in every theme, as a logo does, and so do its clothes.

- **It is on every page,** small, still, and standing on something: beside the name in the navigation, on a
  sheet's edge, on the box of quick capture, on the box to write in on today's page, on the log's book. What it holds or does fits the page, such as a pencil where
  you write and glasses where you read.
- **It moves in two places:** on memory lane (§5), where going from day to day is what the page is about, and at the end
  of a review, where it dances. Everywhere else movement would only pull at the eye.
- **It is large only where nothing else is:** on a page that is empty, and when a session is over.
- **It is not there while a question waits,** nor with the answer. Nothing may distract from recalling, and a
  face beside Pass and Fail would seem to judge. The exception is a guide or a tip over the question: it stands on the
  box, as everywhere else, and goes with it.
- **It never nags (§5).** It says nothing, and never mentions missed days or looks disappointed. A
  session that is over looks the same whatever the answers were. Where nothing was asked it is asleep.
- **It is not where something has gone wrong,** such as a diary that can't be opened. A happy bird
  has no place there.
- **It stands on the guides' box, and the words there are the app's,** with no speech bubble. While it is there
  it is nowhere else, so there are never two. On memory lane it stays on the lane, and at the end of a session it is large
  on the page, so there the box goes without.
- **It can be turned off,** once for every page, in the settings.

**It dances for what was reviewed (DECIDED).** Disco for ten entries, and happy feet with a throw of confetti for twenty
and for every ten after that, so that doing more never brings a smaller dance. When nothing is ready any more it is the Puff
dance: the bird dance of every party, then a somersault with its hat in the air, and confetti that falls for as long as it
dances.

- **It dances at a place to stop, never over a question.** With sessions of another size, a stop counts what was passed
  since the last one, so sessions of five dance at every second and those of thirty have happy feet.
- **It counts entries and not right answers.** A review where everything was failed ends with the same dance.
- **No number is shown,** neither of what is done nor of what is left (§5). It is kept only while the review is open, so
  there is nothing to keep up and nothing to lose.
- **The Puff dance is for the whole diary.** The end of a filtered review has disco, or happy feet from twenty on.
- **Free practice has no dance.** It can go round for ever, so a dance there would be for nothing.
- **Nobody waits for it.** Every button and key works meanwhile.
- **It can be turned off,** the dances and the confetti each by itself, beside the outfits. Puff also stands still for whoever
  asked the system for less motion, and without a dance there is no confetti.

**It has clothes (DECIDED).** Twelve outfits for any time and eight for a day, picked in the settings. All are there from
the start: an outfit to be earned would be a reward to chase, and one more thing to be behind with.

- **It dresses for a day by itself,** from three days before it to three days after: New Year (31 December), Valentine's Day,
  Easter Sunday, Midsummer Eve, Halloween, Lucia, Christmas (24 December), and its own birthday, for which the user picks
  the day. Then it wears again what was picked. A birthday goes before a holiday.
- **What the user picks always counts.** Another outfit picked in those days stays on, and dressing by itself can be turned
  off.
- **The clothes are only clothes.** They mean nothing about how a review went, and Puff's own things go before them: with
  its reading glasses on it has no sunglasses.

### The keyboard (DECIDED)

Nobody has to know a key, and nobody has to leave the keyboard.

- **Every key is a button too,** and the button's tooltip says which. A key is never the only way to do
  something.
- **The keys are the ones other programs use:** Ctrl+N for new, Ctrl+F to find, Ctrl+S to save, Ctrl and
  a number for a place in the menu, in the menu's order.
- **The arrow keys choose, and Enter takes.** They go from row to row and from button to button, and sideways
  between the menu, the list and the page. Esc goes back from the page to the list. So one who knows only the
  arrows, Enter and Esc gets everywhere, and the other keys are only faster.
- **What has the keyboard has a ring around it** once a key moved it, and none after a click.
- **What is done with the mouse on a picture has keys too:** marking a paragraph or a figure in a paper, hiding
  parts of a figure, putting a molecule together, turning a surface. Drawing a symbol to find it has none, since
  its name finds it too.
- **Pass and Fail take an arrow first,** or their own keys, so that a second press of Space answers nothing.
- **A key without Ctrl works only where nothing is being typed,** and not in a box of text.
- **The focus follows the work.** A place that opens has it, a sheet that closes gives it back to the list, and
  a question about deleting starts on the answer that keeps.
- **Esc loses no words.** It closes a writing or paper sheet when nothing would be lost, and otherwise
  only moves to *Cancel*, so leaving takes a second key.

### An empty page says what it is for (DECIDED)

A page with nothing on it is the first that a new user sees of it. It says in a line what belongs there, and has the
button that begins it when the menu has none.

### The guides, the tips and Help (DECIDED)

A stranger can use the core loop without a manual, and still not guess that writing, practising and the daily log
belong together, or that a page of a paper can become an entry.

- **They stand over the real app, never a slideshow.** A small box says one thing at a time, a ring goes round the
  button it speaks of, and the box follows what is done. What is written along the way is a real entry in the user's own
  diary, and it can be cancelled.
- **While a guide runs, only what it asks for can be used.** The rest is dimmed, and a click there, or a shortcut, only
  makes the box and the ring stand out for a moment. With everything open, a beginner pressed around and lost the guide.
- **A step goes on when the right thing is pressed or written.** *Next* is only for a line that has nothing to do in it.
- **It is never a trap.** *Skip* or *Stop here* ends it at once. Where what it asks for is out of sight, nothing is held
  back and the box has a *Next*. A tip and a line from Help hold nothing: the app works as usual beside them.
- **Nothing nags.** No guide begins by itself. Only the quick start counts its steps, since it shows how short it is. A chapter that was
  finished has a check mark, and nothing says what is left (§5).
- **The first start asks once,** in a diary with nothing in it: the quick start, the full guide, or looking around alone.
  Leaving the page in any way is an answer.
- **The quick start is a minute and four steps:** write an entry, see it, practise it, meet the daily log. It ends
  with where the rest is.
- **The full guide is in chapters, in any order.** One that was left is picked up where it was. Each ends by saying
  that it was the end.
- **A tip shows once, the first time something is opened,** and only when there is something there for it to speak of. What
  a guide has explained gets no tip. There are few, and one switch turns them all off.
- **Help is a place in the menu,** and F1. It has both guides, every keyboard shortcut, and what the app can do as
  a list to search, each with a button that goes there.
- **One text, one place.** The tips and the chapters take their sentences from Help's list, so that they cannot disagree.
- **The box is in the page's colours the other way round,** so nobody takes it for a part of the page. It keeps
  away from the buttons it speaks of. The ring has a colour of its own, with at least 3:1 against what is behind it.
- **It says "keyboard shortcut", not "key".** Someone who has never used one cannot know what a key is.

### The app menu (DECIDED)

What people download is one file, and nobody should have to know what a menu entry is to have one.

- **The app offers it once, above the diary,** and one click does it. It is never done unasked. After a no
  it does not ask again, and the settings have a switch for it either way.
- **It needs no admin rights,** and leaves nothing behind when it is taken back.
- **The entry follows the app.** A file that was moved, or a newer one that was downloaded, is what the menu
  opens after it has been started once. The app says so when it adds itself, since the file is often still
  among the downloads then.
- **It works the same on every Linux desktop and in Windows' Start menu.**

### Where the program lives (DECIDED)

With no installer, the one file stays where the browser put it, and is thrown out with the other downloads one day.
So the app can move itself.

- **Each new version asks once, on a welcome that comes before anything else,** when it is opened from anywhere but its usual
  folder. It can go there, in place of the older one, or to a folder you choose, and the app closes and opens again. After
  *Leave it where it is* it is quiet until the next version. In its usual folder a new version just opens.
- **The welcome is for someone who doesn't care about folders.** It says where Inse is now and how to open it afterwards, and
  recommends one answer. Paths are in the tooltip and in the settings.
- **The usual folder is the standard one until another is chosen:** `%LOCALAPPDATA%\Programs\Inse` on Windows and
  `~/.local/bin` on Linux, where each system keeps programs that belong to one user. Neither needs admin rights. The
  settings move it to either at any time.
- **It is moved, not copied.** Two of them would be one too many, and nobody would know which is in use. The new one deletes
  the file it came from, and only if the two are the same to the last byte.
- **Nothing that isn't Inse is replaced.** If something else has its name in that folder, it says so and stays where it is.
- **It never closes over unsaved words.** It asks for them to be saved first.
- **On a first start it is one question with the app menu's,** since both are about finding the app again.
- **An older version never offers to take a newer one's place,** once the newer one has been opened there.
- **A copy that was given a data folder of its own doesn't ask.** It was started to try something out, with the program that
  the diary in daily use belongs to.
- **It never looks for new versions.** That would take a connection to the internet, and the app makes none.

### Tags, not decks

A deck is an exclusive container — one card lives in exactly one place — and it is the single
biggest source of friction in Anki's model, forcing an up-front decision about where a thing
belongs and duplication when it belongs in two. A tag set is non-exclusive and costs nothing to
change later. One entry can be `#chemistry` *and* `#exam-january` without existing twice.

Tags must land **early**, because every entry written before tags exist is an untagged entry and
retro-tagging a year of notes never happens. What makes that survivable is that tagging is
available **wherever an entry is** — browsing, editing, or mid-review. Noticing an untagged entry
when it comes round in box 3 and labelling it there costs nothing and needs no decision to sit
down and tidy. The ready pool hands you every entry eventually, so whatever backlog exists drains
through ordinary use rather than through a chore you have to schedule — the same shape as §5's
backlog, which shrinks by being used and is never counted at you.

**A tag is one word.** Tags are typed on one line, separated by spaces or commas, with or without
the `#`, and longer names take a hyphen: `exam-january`. That is what lets several go in at once
with nothing to press between them, and lines pasted there become one. Capitals are kept as
typed, but `#DFT` and `#dft` are the same tag, so a slip of the shift key never splits a subject
in two.

**Tagging is not editing.** Changing an entry's tags leaves the date its words last changed alone
(§2), as it leaves the box and the review history alone. Otherwise labelling old entries would
make all of them look recently rewritten.

**In review, tags appear with the answer, not with the question.** The subject is a hint, and part
of what mixing subjects trains (§4) is seeing for yourself which one a question belongs to.

**Nothing asks for a tag.** An untagged entry looks finished, with no empty slot and no reminder.

---

## 11. Deferred (designed-for, not built)

- FSRS / SM-2 scheduling (behind the scheduler interface).
- Visual WYSIWYG maths editor.
- **Sync / merge** of divergent review histories across machines (conflict resolution).
- **Encryption-at-rest + optional per-profile password.**
- Extra ladder steps if the retention curve wants them (trivial — the ladder is data).
- **Drawn reactions and metal complexes.** Single molecules are drawn (§9), and `\ce{…}` writes reactions.
- **Separate wording for a review answer, a tag or a deletion that can't be saved** (a full disk, a denied
  permission). They meet the message for a bug (§7), and lose nothing that was written.

---

## 12. Open questions

Genuinely open. Items settled elsewhere have been removed rather than left here looking
undecided — if it appears below, no decision exists yet.

- **What happens to review history when the ladder changes.** `boxBefore`/`boxAfter` are stored
  precisely so the log stays true under a changed ladder, but nothing records *which* ladder was
  in effect. Probably fine — FSRS cares about outcomes and dates, not intervals — but unexamined
  rather than decided.
- **Whether Notes should ever allow a pure re-read mode** (currently: recall-first default).
- **Does a share carry its entries' attachments?** §7's table lists a share as "entries and tags
  only" and does not mention images. Omitting them means a shared entry arrives with a broken
  image reference; including them means a share is a folder or an archive rather than a single
  file. Nothing depends on it before shared export ships.
- **What becomes of a source in a share?** The paper itself never travels (§7). Its title and page
  could, as plain text, or the source could be dropped. Nothing depends on it before shared export
  ships.
- **What creation date does a shared entry get?** A share file carries no box state or history, so
  imported entries start fresh — but §7 currently gives them the *recipient's* creation date,
  which means an entry claims to have been written the day it was imported. That silently links it
  to the recipient's DayLogs for that day (§8), which is either a pleasant accident or a small lie
  about your own diary. The alternative — keeping the sender's date — links to DayLogs the
  recipient never wrote. Unexamined; nothing depends on it before shared import ships.

---

## 13. Reversals

Append-only. **Only decisions that changed**, with the date and the reason. Decisions that were
merely *made* live in the section they belong to, once — this log exists so that a reversal is
visible, not so that every choice is restated in two places.

### 2026-07-28 — `initial delay` removed

§3 originally gave new entries a configurable initial delay, carried on `LeitnerLadder`,
defaulting to 1 day and settable to 0 ("review the day I write it").

The defect that killed it: with a delay of 0, an entry created and passed the same day jumps
straight to box 2 and skips the 1-day rung — a creation-time option silently shortening the
ladder. Box 0 was considered as the fix and rejected (§3): it has no coherent fail transition in
either direction. A brief intermediate step, moving the delay off the ladder and into a setting
the App passes in, fixed the type confusion but not the skipped rung.

Removing it entirely makes the rule uniform — you enter a box, you wait that box's interval —
and hands the "review it today" impulse to free practice, where drilling deliberately does not
move boxes. The cost is that a custom first interval is no longer configurable; nothing suggests
anyone wants one.

Reopen only if a real user wants a first interval that differs from box 1's.

### 2026-09-22 — `schemaVersion` bumps with every release

§7 originally bumped `schemaVersion` only when an old app could misread a new file, and left it
alone for additive changes, reading an absent property as its default.

The defect: absent → default protects a newer app reading an older file, and nothing protected
the reverse. An older app met a newer file carrying the same number, loaded it, skipped the keys
it did not know, and dropped them on its next save — every tag on every entry, silently. That is
the field-dropping §7 calls the one way this app destroys data, through a door §7 had left open.

Bumping only when a release changes the file was considered, and would close the hole too. It
was rejected because it needs a judgement at every release, and one missed judgement reopens it.
The cost of bumping every time is that an older app refuses some files it could have read.

Reopen only if those refusals turn out to be a real nuisance.

### 2026-10-01 — Every save writes the header

§7 had a save write the payload alone, and the header only when a profile was created or
renamed, so that both files were rarely in flight at once.

The defect: `schemaVersion` then describes whoever created the profile, not whoever last wrote
its content. A release that adds a field and saves the payload alone leaves the old number in
the header; an older app opens the file as its own, meets the new key, and calls it damage,
offering a recovery copy that throws away everything the newer release wrote. §7 forbids exactly
that. The first release cannot meet it, since only one version exists, which is why it went
unnoticed.

Rewriting the header only when its version is lower than the app's was considered, and would
close the hole too. It was rejected because it is a branch to remember, and one no test can
reach until a second release exists. Writing it every time, first, needs neither. The cost is a
second small write and rename per save.

Reopen only if the extra write turns out to cost something measurable.

### 2026-12-22 — The app may delete its own automatic backups

§7 originally let the app delete its own older recovery copies and nothing else.

The defect: automatic backups keep several versions in a folder the user chose, and with nothing
ever deleted the folder grows until a stick or a synced service is full, at which point backups
stop, which is the failure they exist to prevent.

Never deleting and leaving the cleaning to the user was considered. It was rejected because the
person it asks to tidy a folder of dated files is the one automatic backups are for. The rule
stays narrow: the app deletes only files with a name it gave, only in a folder it made, and only
once newer ones exist. Backups made with the button are the user's, and are never touched.

Reopen if anyone loses a backup they wanted to it.

### 2026-12-22 — The latest review event can be removed

§7 made review history append-only without exception, so an answer counted the moment its button
was pressed.

The defect: Pass and Fail sit side by side, and a misclick could send an entry back to box 1 or
away for a year with no way to say so. The log then also held a recall that never happened, which
is the false record append-only exists to prevent.

Asking before the answer counts was considered, on every entry or only on those with long waits.
It keeps history strictly append-only, and was rejected because a question that is nearly always
answered yes stops being read (§4). Undo removes the one latest event and nothing older. The cost
is that "append-only" now has an exception to remember.

Reopen if wrong answers still get through.

### 2026-12-22 — PDFs are read inside the app

§9 and §11 deferred showing a PDF in the app, because a PDF engine is a heavy dependency, and had
the user open it in their own viewer.

The defect: the wish turned out to be making an entry from a paragraph or a figure while reading, and
that cannot be done from someone else's window. The weight was also assumed and never measured. In a
trial PDFium added 8 MB to the download, drew most pages in under 40 ms, and found the right paragraph
in a two-column paper.

Two others were considered. PdfPig is written in C# and would need no native library, but took 120 ms
or more a page, and its drawing part was still an alpha. Firefox's engine, pdf.js, needs a web
browser inside the app, and on Windows that one sends its maker data nobody can switch off, which §1
forbids.

The cost is upkeep. PDFium opens files written by strangers and regularly has memory bugs fixed, so
every release must take its newest version, and a copy of the app that is never updated keeps an old
one. The ready-made builds come from one volunteer's project rather than from Google. The builds
tried import no network functions, which is checked again whenever the version changes.

Reopen if keeping it current becomes a burden, or if the builds stop.

### 2026-12-22 — There is no archive

§3 had a manual archive action, to take an entry out of review without deleting it.

The defect: its main use was entries from a finished course, and those are exactly what this app
exists to keep. An entry that is remembered soon comes back only once or twice a year, so archiving
would save little time and lose the point.

Reopen if a real user has entries they want kept and never asked about.

### 2026-12-22 — An automatic backup is no longer all in one file

§7 had every backup be one zip holding the whole profile, so that half of one could not be copied.

The defect: with papers in the folder, each automatic backup would hold every paper again (§7 has the
numbers), and a full disk is how backups stop.

Keeping fewer backups was considered, and rejected because it trades away the diary's own history to
make room for files that never change. The cost is that an automatic backup moved by hand without the
folder beside it arrives without its papers. The one made with the button is still whole.

Reopen if anyone loses a paper to it.
