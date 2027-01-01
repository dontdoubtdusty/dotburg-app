# Dotburg board

## Doing

## Needs testing
- **Dotburg in the browser** [Web]: 0.101.3, at dontdoubtdusty.com/games/dotburg/play/. Only hidden browsers on the PC tried it so far.
  - [ ] On your phone: you can read it, and tapping a house shows who lives there
  - [ ] In Firefox, the Messenger sounds play clean (fixed in 0.101.2: they were chopped and too fast), and the speaker button stops them
  - [ ] Close the page, come back the next day: the same town
  - [ ] An iPhone or Safari, if someone has one
  - [ ] Say if the folder `GitHub\Dotburg Web Trial` (the three trial layouts) can go
  - Known: a hitch of about 0.1 s now and then, cause not looked for.
  - Known: a long town name ("Hollowhaven") does not fit the taskbar on a 360 pixel wide phone, so `web/check.js` fails now and then (the name is random). Sound has 2 or 3 gaps of 3 to 13 ms in 12 s, maybe a faint tick.
- **Checkup fixes** [High]: 0.100.1, the whole checkup list, and the council election crash (0.100.2).
  - [ ] Look at the new pictures (`screenshots/check/new`) and say yes, so they become the approved set
  - [ ] Portraits still look sharp in the Messenger (the file is 40% smaller)
  - [ ] New wording to approve: "Ada loses a seat on the council of Wrenfield, and nobody is free to take it."
- **Health page and plain attack news** [High]: 0.100.0, half of Rework 1. Open the leader's page, Health tab.
  - [ ] You can tell in a few seconds how they are and what is wrong
  - [ ] Point at a line: its spot on the figure lights up (only checked with a pretend mouse)
  - [ ] Tamsin and Alice each read one age everywhere (72 and 42 on 2026-12-31)
  - [ ] New wording to approve: "Poisoned, and the physician could not save them." and "Survived the crossbow, but lost too much blood."
- **Hone: the dot-man page** [Hone]: Plan step 1. Built in 0.95 to 0.96.2. Waiting for the owner to use it, then a hone from the list in the plan.
  - [ ] Keep the tab when switching dot-men
  - [ ] Links in InspectSummary and leader story lines
  - [ ] Clicks checked live by hand
- **Hone: town overview Story and Faces** [Hone]: Plan step 2. Built in 0.98.0. Waiting for the owner to use it; the owner may change the drafted chapter titles. Design-pass items (name who died, food panic depth and dryness, day 0 to 1, the owner's window size) are in the plan.
- **Messenger 3a: hearsay out** [Build]: Built in 0.99.0. Tips show true amounts with who told it and when. Not checked: the tips live by hand. Noticed: a sister at war can still read "cordial".

## Up next
- **Rework 1: big moments** [High, Build]: Approved 2026-12-31. What, how and checks: `claude/next-session.md`.
  - [ ] Pennant on the building, stays until clicked
  - [ ] Headline under the town, names the new leader
  - [ ] Short story page with "The full story"
  - [ ] Owner lives with it for a few days
- **Rework 2: since you last looked** [Build]: The two or three things that mattered, without opening a panel. After the owner has lived with rework 1.
- **Rework 3: house signs** [Build]: Herbs for sickness, a black ribbon after a death, a washing line for a new dotlet. Moved up from the picture pass.
- **Pop out video over fullscreen** [Low]: Not tested here (2026-12-26). Our other games hid the pop out YouTube video in fullscreen until their window was made one pixel taller than the monitor (Birb Engine 0.32.1). Dotburg uses raylib's `ToggleBorderlessWindowed` (`Program.cs`) instead, so it may have the same problem. Now, in a normal window, the video stays visible.
- **Playtest with the crew** [Playtest]: Not playtested by the personas yet (2026-12-09). Run the seven in `claude/kit/playtest/` at the root ("playtest as <persona>"); reports to `claude/playtests/`. The soaks already cover most of Stress Test. Start with Lost Larry and Refund Randy, then Min-Max Max, Chaos Chick, Contrast Connie, Jimmy Reddit.
- **Messenger 3b: news strip and the Book** [High, Build]: Plan step 3b. A strip under the town picture (newest line with its source; click or ^ opens News), a News tab beside Story, Faces and Record, the window renamed "<town> Book". Contacts, chats, friends and blocked lists, the ringleader, small talk and typing quirks go; real-event news and sister letters stay.
  - [ ] News strip under the picture
  - [ ] News tab beside Story, Faces, Record
  - [ ] Window renamed "<town> Book"
  - [ ] Contacts, chats, ringleader, small talk and quirks removed
  - [ ] Old saves drop chat history and still load
- **Messenger 3c: the look** [Build]: Plan step 3c. Pixel emoticons drawn by Claude (happy, sad, angry, worried, love, grief, surprise, a bird, an original green ogre) replace the 66 MSN ones; pixel display pictures instead of photos; the XP frame stays, the inside takes the town colours and flat icons.
- **Catch-up within a minute (C8)** [Build]: Part of plan step 3: a check-in shows what happened since I last looked within a minute, with no scrolling, also after plain background running. Includes the overview's "since you last looked" mark and line. Toasts and sounds only for major news; toasts must not stack over the picture.
- **Bigger town and the picture pass** [Build]: Plan step 4. First settle the clash with the pitch (the town lives in a corner of the screen), then size and window fit with the owner, then build. Display only.
  - [ ] Settle size, scale and window fit
  - [ ] Every house its own
  - [ ] Worn paths
  - [ ] Readable fires
- **First release to friends** [Release]: Plan step 5. `Release Dotburg.bat`; publish only when the owner says.

## Ideas
- **Question: newcomers arrive in a wave** [Design question]: Growth held back by food piles up and is spent at once when food recovers. Options: spend one step per tick, or cap the pool. Owner to decide.
- **Question: sister trade agreements repeat** [Design question]: The same pair of sisters signs a trade agreement every few days (four times in 18 days in the real save): the roll has no memory. A fix (remember pacts, or a lapse line) is a design change.
- **Question: what is not readable by a click** [Design question]: Dryness, curfew and youth brigade, council accuracy, food panic depth. Owner picked food panic depth and dryness for the overview hone.
