# LorR-VR Revision Batch Plan

**Purpose:** Split the client Revision List into checkable batches. Do **one batch at a time**. After each batch, the team checks the listed surfaces before the next batch starts.

**Sources:** `Docs/LorR_VR_Revision_List.md` + Comprehensive bible + Flow/Dialogue + Storyboard  
**Rule:** Shared revision items are implemented **once**, then verified on all four modules.  
**Do not start coding a batch until the previous batch is accepted.**  
Visual checklist + copy-paste Cursor prompts: `Docs/LorR_VR_Revision_Checklist.html`

Status below is from a 2027-01-01 code/scene audit (no Play Mode). Re-check in headset before closing a batch.

---

## Needs team decision before the matching batch

These conflict with a bible, or the Revision List does not name the replacement value. Do not guess.

| ID | Revision says | Bible / current build | Ask |
|---|---|---|---|
| D1 | III-07: remove fixed training days and rest days; 4 sessions may be consecutive or non-consecutive | Comprehensive: sessions on separate days; rest days between. Current: P-R-P-R calendar, Rest Day UI, hard block on 5th consecutive play day | Confirm revision wins for calendar/rest locks. Keep “4 Unguided sessions” and Phase III/IV “2 consecutive qualifying days”? |
| D2 | III-02: require Guided only when a phase introduces new mechanics | Flow: Guided is optional and never unlocks. Guided is currently offered on every unlocked phase | Confirm: Guided stays optional, but Phase II+ skips Guided when mechanics did not change? Or Guided becomes required on first intro only? |
| D3 | II-A-09 / II-C-09: remove Guided Practice Set. II-B-16 still mentions Practice Set. II-D-11: shorten Practice Set | Flow Guided flow includes Guided Practice. Current Guided lessons already skip timed Simulation practice | Confirm OP + Ball Drop Guided stay instructional-only. Pen Tracing Practice Set: keep a short retry practice, or treat as Guided line retry? Reaction Light “shorten”: Guided wait only, or Unguided set seconds too? |
| D4 | II-D-11 shorten Practice Set | Bible Unguided Reaction Light sets: 30 / 45 / 60 / 90 s × 3 | Do **not** shorten Unguided bible durations unless the team overrides. |
| D5 | II-A-04, II-B-04, II-C-04: remove hallway | Storyboard uses hallway / spawn room / walk-in | Confirm revision wins for layout. Reaction Light list does **not** say remove hallway. |
| D6 | II-C-13: move Ball Drop away from the basketball ring | Storyboard / bible: half court facing the ring | Confirm the new court look: hide hoop only, or rebuild the space? |
| D7 | III-06: rename “Today” | No replacement label given | Pick the new Calendar button label. |
| D8 | Narrative cutscene after module select | Storyboard cutscenes are layout/flow cues, not full scripts. Do not invent canon dialogue | Confirm cutscene style per module, and whether Guided also plays the story cutscene. |
| D9 | IV Admin Mode for authorized admins | Current: SuperAdmin profile, auto-created, no password | Confirm Admin entry method (hidden button, password, separate scene). |
| D10 | III-07 consecutive or non-consecutive days | Current hard lock: one Unguided session per Manila day | Allow 2+ sessions on the **same** day, or still one session per day? |

Copy-paste readings (already applied in the working list):

- Cutscene line under Pen Tracing / Ball Drop / Reaction Light means **that** module, not Object Placement.
- Reaction Light instruction line means Reaction Light, not Ball Drop.

---

## Shared-once map

Implement once, then verify on Object Placement, Pen Tracing, Ball Drop, and Reaction Light:

| Shared system | Revision IDs |
|---|---|
| User wording, child-simple text, placeholders, simple stats labels | I-03, I-04, I-16, I-17, I-18, II-A-06, II-B-07, II-C-06, II-C-17, II-D-04, II-D-16, III-09 |
| How to Play + Trigger/Grip explanation | I-07, I-08 |
| Skip dialogue, smooth NPC turn, NPC voice | I-05, I-06, II-A-07, II-B-08, II-C-07, II-D-05 |
| Pause / exit / Back to Mode Selection | I-09, I-10, I-11, I-15 |
| Splash + objective distance | I-13, I-14 |
| Side correct/incorrect indicators | I-12, II-B-15, II-D-12 |
| Cutscene → objective/Start | II-A-01..03, II-B-01..03, II-C-01..03, II-D-01..03 |
| Hallway / spawn / NPC near user | II-A-04..05, II-B-04..06, II-C-04..05, II-D-06 |
| Guided step, approach, highlight | II-A-08..12, II-B-11..14, II-C-08..12, II-D-07..10 |
| Results computation | II-A-18, II-B-09, II-B-17, II-C-16, II-D-15, III-08 |

---

## Current build snapshot (audit)

**Already close / keep:** Guided never unlocks. Results Exit already loads Menu. OP / Ball Drop / Reaction Light Guided already skip timed Simulation practice. Reaction Light 9999 HUD is already gone from live scenes. Several Unguided results panels already use short labels.

**Still open (high impact):** How to Play is not a gate. Pause is disabled. No Skip. UI still says Player. Hallways still active. Cutscene is after Objective + walk, not right after Mode Select. OP misses return to the belt. Pen Trace Guided off-path does not reset the line or show a red side cue. Progress dashboard is a stub. Calendar is a separate menu. Rest-day / 5-day consecutive lock still exist. Admin Mode is not a real gated mode.

---

## Batches

### Batch A — Guides only (this drop)

Save the client list into Docs and this batch plan. No game code.

**Check:** `Docs/Revision List.docx`, `Docs/LorR_VR_Revision_List.md`, this file.

### Batch B — Shared wording and placeholders

I-03, I-04, I-16, I-17, plus leftover `test`, `Player`, Moderate/Level HUD labels, simple stats words (I-18 / III-09 / module simple-language lines).

**Check:** Menu profile labels, all 8 sim scenes, results HUDs. No user-facing “Player”. No `m_text: test`.

### Batch C — Fonts and HCI readability

I-01, I-02.

**Check:** Menu, How to Play, results, module objectives. Contrast and size consistent.

### Batch D — How to Play gate + controller explanation

I-07, I-08.

**Check:** A new user cannot open a training sim until general + control instructions are done. Trigger and Grip are named clearly.

### Batch E — NPC talk system (all modules)

I-05, I-06, NPC voice IDs on all four modules. Unguided intros currently typed-only; Guided Phase I already has some VO.

**Check:** Smooth NPC turn, Skip on every NPC line, voice plays. Canon lines stay from Flow + Dialogue.

### Batch F — Pause and exit (all modules)

I-09, I-10, I-11, I-15.

**Check:** Pause on Guided with Resume + Exit. Guided and Unguided can exit. Guided exit saves nothing. End button label is **Back to Mode Selection**. Return is Mode Selection, not Home.

### Batch G — Screen distance

I-13, I-14.

**Check:** Splash and objective/Start panels sit farther and stay readable in VR.

### Batch H — Side indicators (shared + module extras)

I-12, II-B-15 red side cue, II-D-12 stronger correct/incorrect.

**Check:** Wrong action turns the side of the view red. Correct action has a clear side cue. Pen Tracing Guided off-path uses this cue.

### Batch I — Shared entry flow (all four modules)

Cutscene immediately after selecting **that** module → then objective + Start. Narrative, not a tutorial.

Depends on **D8**.

**Check:** Mode Select → story cutscene → objective/Start → sim. No leftover “tutorial demo as the cutscene”. Guided vs Unguided both follow the agreed order.

### Batch J — Hallway, spawn, NPC near user

OP / Pen Tracing / Ball Drop hallway removal and spawn. NPC near user + in FOV. Reaction Light: NPC position/interaction only, unless the team also wants hallway removed there.

Depends on **D5**. Storyboard walk-in is overridden only where the revision says so.

**Check:** Spawn in the training room. NPC visible and close enough to talk. Reaction Light NPC interaction fixed.

### Batch K — Shared Guided teaching (all four modules)

One instruction at a time, advance only after the correct action, start when the user approaches / hand is near, highlight the object to use. OP and Ball Drop stay instructional-only if D3 confirms.

**Check:** Guided on all four modules. Wrong action does not skip ahead. Highlight appears on the current target.

### Batch L — Object Placement mechanics only

II-A-13..17: consistent fruit/veg colors, quieter conveyor, unstuck unguided belt, miss / wrong-box scoring, catch box, thrown items stay on the ground and count as misses.

**Check:** Unguided belt keeps moving. Misses score. Thrown-out / behind items stay down. Colors do not confuse the box rule.

### Batch M — Pen Tracing mechanics only

II-B-09, II-B-10, II-B-15, II-B-16: accuracy math, Guided path validation, off-path reset + NPC retry, Practice Set retry rule.

Depends on **D3** for Practice Set meaning. Depends on Batch H for the red side cue.

**Check:** Off-path Guided resets the current line. Accuracy numbers match the agreed formula. Failed practice/trace is repeated.

### Batch N — Ball Drop space and drop visibility

II-C-13..15. Depends on **D6**. Keep bible drop rules and Ball Drop Phase I Unguided baseline.

**Check:** Hoop/ring no longer confuses the task. Drop point is obvious. Instruction text is simple.

### Batch O — Reaction Light leftovers

II-D-11, II-D-13, II-D-14. Depends on **D3 / D4**. 9999 already looks removed; confirm in Play Mode. Do not change bible Unguided set times unless overridden.

**Check:** No 9999. Instruction text is Reaction Light. Practice wait is shorter only where agreed.

### Batch P — Results computation (all modules)

II-A-18, II-B-17, II-C-16, II-D-15, III-08. Fill Guided results with the same metrics as Unguided. Keep Guidance Summary from Flow. Unlock still Unguided-only.

**Check:** Guided and Unguided panels show real numbers. OP misses included. Pen Trace accuracy shown correctly.

### Batch Q — Progress dashboard and calendar

III-03..07. Depends on **D1, D7, D10**. Snooze currently lives on Today’s schedule, not on the Calendar panel; remove that Snooze too if it is the client’s target.

**Check:** Progress is a dashboard. Calendar is inside it. No Snooze. Today renamed. Rest-day locks follow the agreed D1/D10 rule. Four sessions still required.

### Batch R — Phase locks and Guided-when-needed

III-01, III-02. Depends on **D2**. Locked phases get a lock icon. Guided never unlocks.

**Check:** Phase II–IV locked until Unguided pass. Guided prompt follows the agreed new-mechanics rule.

### Batch S — Admin Mode

IV-01, IV-02. Depends on **D9**.

**Check:** Admin location is obvious for consult/demo. Only authorized admins can enter.

### Batch T — Full flow review

IV-03. Walk Mode Selection → cutscene → objective → Guided/Unguided → results → Back to Mode Selection → Progress, on all four modules.

**Check:** One written pass/fail list. No silent leftover revision IDs.

---

## Suggested check order

A (done in docs) → B → C → D → E → F → G → H → I → J → K → L → M → N → O → P → Q → R → S → T

Batches L–O can swap order after K, but each still needs its own check.

If a later batch reopens an earlier shared system, re-check that shared system on all four modules.
