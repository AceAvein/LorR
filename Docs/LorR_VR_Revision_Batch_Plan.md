# LorR-VR Revision Batch Plan

**Purpose:** Split the client Revision List into checkable batches. Do **one batch at a time**. After each batch, the team checks the listed surfaces before the next batch starts.

**Sources:** `Docs/LorR_VR_Revision_List.md` + Comprehensive bible + Flow/Dialogue + Storyboard  
**Rule:** Shared revision items are implemented **once**, then verified on all four modules.  
**Do not start coding a batch until the previous batch is accepted.**  
Visual checklist + copy-paste Cursor prompts: `Docs/LorR_VR_Revision_Checklist.html`

Status below is from a 2027-01-02 code/scene audit (no Play Mode). Re-check in headset before closing a batch.

---

## Team override (2027-01-02)

If the Revision List conflicts with the Comprehensive bible, Flow + Dialogue, or storyboard, follow the **Revision List**. Still keep metrics, Trigger/Grip mapping, canon Dr. Alex lines, unlock gating, and fade-to-results. Do not invent a label or method the Revision List never named.

## Decisions

Resolved from the Revision List + the override above:

| ID | Decision |
|---|---|
| D1 | Follow III-07: remove fixed training days and rest days. Keep 4 sessions. Keep Phase III/IV “2 consecutive qualifying days” because the revision did not remove that rule. |
| D2 | Follow III-02: require Guided only when a phase introduces new mechanics. Skip Guided when the next phase is the same mechanic, only faster. Guided still never unlocks. |
| D3 | Follow the module lines: OP + Ball Drop Guided = instructional only, no Practice Set. Pen Tracing keeps Practice Set retry (II-B-16). Reaction Light shortens Guided Practice wait only. |
| D4 | Keep Unguided Reaction Light 30 / 45 / 60 / 90 s × 3. The revision did not change those times. |
| D5 | Remove hallway on OP, Pen Tracing, Ball Drop. Do not remove Reaction Light hallway. |
| D6 | Remove the basketball ring / hoop from Ball Drop. Do not rebuild the whole space. Keep bible drop rules and Ball Drop Phase I Unguided baseline. |
| D8 | Simulation only: after selecting that module, story cutscene, then objective + Start. Use storyboard cutscene cues. Do not invent canon dialogue. Do not change Guided opening cutscene. |

Still open, because the Revision List does not name the replacement:

| ID | Batch | Ask |
|---|---|---|
| D7 | Q | What is the new Calendar **Today** label? |
| D9 | S | Admin Mode entry: hidden button, password, or separate scene? |
| D10 | Q | Allow 2+ sessions on the **same** day, or still one session per day? III-07 only says consecutive or non-consecutive **days**. |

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

**Still open (high impact):** How to Play is not a gate. Progress dashboard is a stub. Calendar is a separate menu. Rest-day / 5-day consecutive lock still exist. Admin Mode is not a real gated mode.

**Done in build (re-checked 2027-01-02, scene/code audit):** Batch B wording. Pause + Skip + User labels. Splash/objective pose. Eye vignette. OP miss/bin/conveyor. Guided + Unguided results fill. Batch I: Simulation story cutscene then objective/Start. Guided opening cutscene left unchanged. Batch J: OP / Pen Tracing / Ball Drop hallway walls off in the scene; spawn at the training stance; NPC near the user. Reaction Light keeps the hallway; NPC and dialogue circle are in reach. Batch K: Guided approach/hand-near, highlight, one action at a time on all 4 modules. Batch M: Pen Tracing accuracy, Guided path follow, off-path reset + NPC retry, Practice Set retry. Batch N: Ball Drop hoop removed; drop-point cues; look-up / non-dominant catch objective. Batch O: Guided skips the Unguided Practice Set wait; Unguided stays 30/45/60/90s; 9999 gone; Reaction Light objective text. Headset Play Mode still needed before closing those batches with the team.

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

D8 is resolved: cutscene after selecting that module, then objective + Start.

**Done in build:** Simulation opening is a narrative story cutscene, not a tutorial, then objective + Start. Guided opening cutscene is left unchanged.

**Check:** Mode Select Simulation opens the Simulation scene. Then narrative story cutscene, not tutorial, then objective/Start. Do not change Guided scenes or Guided opening.

### Batch J — Hallway, spawn, NPC near user

OP / Pen Tracing / Ball Drop hallway removal and spawn. NPC near user + in FOV. Reaction Light: NPC position/interaction only, unless the team also wants hallway removed there.

D5 is resolved: remove hallway on OP, Pen Tracing, Ball Drop. Keep Reaction Light hallway.

**Done in build:** OP, Pen Tracing, and Ball Drop scenes have hallway walls, door, and signage turned off, including outside Play Mode. Floor and lights stay. User starts at the training stance with Dr. Rivera nearby and in view. Reaction Light hallway stays. Reaction Light starts at the lobby spawn; NPC and Dialogue circle move into reach.

**Check:** Spawn in the training room. NPC visible and close enough to talk. Reaction Light NPC interaction fixed. Reaction Light hallway still present.

### Batch K — Shared Guided teaching (all four modules)

One instruction at a time, advance only after the correct action, start when the user approaches / hand is near, highlight the object to use. OP and Ball Drop stay instructional-only. Pen Tracing keeps Practice Set retry.

**Done in build:** All four Guided lessons wait for the correct action, start interactive steps after approach + non-dominant hand near, and highlight the current object. OP and Ball Drop still have no Practice Set.

**Check:** Guided on all four modules. Wrong action does not skip ahead. Highlight appears on the current target.

### Batch L — Object Placement mechanics only

II-A-13..17: consistent fruit/veg colors, quieter conveyor, unstuck unguided belt, miss / wrong-box scoring, catch box, thrown items stay on the ground and count as misses.

**Check:** Unguided belt keeps moving. Misses score. Thrown-out / behind items stay down. Colors do not confuse the box rule.

### Batch M — Pen Tracing mechanics only

II-B-09, II-B-10, II-B-15, II-B-16: accuracy math, Guided path validation, off-path reset + NPC retry, Practice Set retry rule.

D3 is resolved: keep Pen Tracing Practice Set retry, plus II-B-15 line reset. Depends on Batch H for the red side cue.

**Done in build:** Accuracy compares traced vs designated path in mm. Guided follow stays on the visible line. Off-path Guided holds the red cue, resets the current line, NPC retry + observe. Failed Practice Set traces repeat.

**Check:** Off-path Guided resets the current line. Accuracy numbers match the agreed formula. Failed practice/trace is repeated.

### Batch N — Ball Drop space and drop visibility

II-C-13..15. D6 is resolved: remove the basketball ring / hoop. Do not rebuild the whole space. Keep bible drop rules and Ball Drop Phase I Unguided baseline.

**Done in build:** Hoop is inactive in Guided and Simulation Ball Drop. Court and hangers stay. Live drop points show a cyan cue and short drop line. Objective tells the user to look up at the drop points and catch with the non-dominant hand. Phase I Unguided baseline stays 30 balls at 1.0 m/s.

**Check:** Hoop/ring no longer confuses the task. Drop point is obvious. Instruction text is simple.

### Batch O — Reaction Light leftovers

II-D-11, II-D-13, II-D-14. D3 / D4 are resolved: shorten Guided Practice wait only. Keep Unguided 30 / 45 / 60 / 90 s. 9999 already looks removed; confirm in Play Mode.

**Done in build:** Guided does not start the Unguided timed Practice Set. Unguided stays 3 × 30 / 45 / 60 / 90 s. ResultLabel is Ready. Objective is Reaction Light poke text.

**Check:** No 9999. Instruction text is Reaction Light. Practice wait is shorter only where agreed.

### Batch P — Results computation (all modules)

II-A-18, II-B-17, II-C-16, II-D-15, III-08. Fill Guided results with the same metrics as Unguided. Keep Guidance Summary from Flow. Unlock still Unguided-only.

**Check:** Guided and Unguided panels show real numbers. OP misses included. Pen Trace accuracy shown correctly.

### Batch Q — Progress dashboard and calendar

III-03..07. D1 is resolved. Still depends on **D7** and **D10**. Snooze currently lives on Today’s schedule, not on the Calendar panel; remove that Snooze too if it is the client’s target.

**Check:** Progress is a dashboard. Calendar is inside it. No Snooze. Today renamed. Rest-day locks follow the agreed D1/D10 rule. Four sessions still required.

### Batch R — Phase locks and Guided-when-needed

III-01, III-02. D2 is resolved: lock icons on locked phases; require Guided only when a phase introduces new mechanics. Guided never unlocks.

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
