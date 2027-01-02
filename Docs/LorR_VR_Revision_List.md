# LorR-VR Revision List

**Source:** `Docs/Revision List.docx` (client file dated 2027-01-01; same wording as the 2026-12-20 PDF)  
**Status:** Client product revision checklist. Use with the three bibles.

When this list changes a **product / UX / flow / layout / scheduling** item, follow this list for that item.  
**Team override (2027-01-02):** if this list conflicts with the Comprehensive bible, Flow + Dialogue, or storyboard, follow this list.  
Training metrics, phase params, and controller mapping still follow the Comprehensive bible unless this list explicitly changes them.  
Canon spoken Dr. Alex lines still follow `LorR_VR_Flow_and_Dialogue.pdf` (new front section only).  
Unlock gating stays: Phase I always available; Phase II–IV unlock only from Unguided performance; Guided never unlocks.

If this list does not name a replacement value or method, stop and ask. Recorded decisions are in `Docs/LorR_VR_Revision_Batch_Plan.md`.

## Copy-paste notes (corrected reading)

Keep the original Word wording below. Apply these readings in implementation:

| Original Word wording | Correct reading |
|---|---|
| Pen Tracing / Ball Drop / Reaction Light: “Show the cutscene immediately after selecting the **Object Placement** module from Mode Selection.” | After selecting **that** module. |
| Reaction Light: “Add clear instructional text explaining how to perform the **Ball Drop** activity.” | Explaining how to perform the **Reaction Light** activity. |

## How to apply shared items

If the same requirement appears in General and again under a module, implement it **once** as a shared system, then verify it on all four modules.

Shared items:

- Simple terminology in instructions, statistics, and results
- NPC speaking voice / audio
- Guided = one instruction at a time; advance only after the correct action
- Start Guided instructions when the user approaches the item / hand is near
- Highlight interactive objects
- Narrative cutscene after selecting **that** module; objective + Start after the cutscene
- NPC near the user for dialogue + voice-over
- Guided + Unguided result computation
- Side-screen correct / incorrect indicators

Module-only items stay in that module’s batch.

---

## I. General revisions

- **I-01.** Fix font colors to follow HCI principles and improve readability.
- **I-02.** Fix font sizes, text formatting, and consistency throughout the application.
- **I-03.** Make all instructions and interface texts simple enough for a child to understand.
- **I-04.** Replace the term "Player" with "User" throughout the application.
- **I-05.** Make NPC character rotation smooth instead of frame-by-frame.
- **I-06.** Add a Skip button to every NPC dialogue.
- **I-07.** Ensure users complete the general instructions and control instructions in the How to Play module before accessing the training simulations.
- **I-08.** Clearly explain the controller functions, including trigger and grip controls. *(kung ano ipepress sa controller)*
- **I-09.** Add a Pause menu to all guided simulations with Resume and Exit options.
- **I-10.** Ensure users can exit both guided and unguided simulations. *(pag nag-exit sa guided, no record will be saved)*
- **I-11.** When exiting a simulation, return the user to Mode Selection instead of the Home screen.
- **I-12.** Add clear visual indicators on the side of the screen to communicate correct and incorrect actions. *(parang Damage Vignette sa games; pupula ang side if mali)*
- **I-13.** Fix the splash screen positioning and increase its distance from the user.
- **I-14.** Move the objective/start screen farther from the user for better visibility.
- **I-15.** Make the exit button label (sa dulo ng simulation) **"Back to Mode Selection"** instead of "Exit" or "Home".
- **I-16.** Fix all dialogue box text, instructions, and other unclear or incorrect texts.
- **I-17.** Remove all remaining placeholder texts and values.
- **I-18.** Reduce unnecessary technical terminology, especially in statistics and results. Use simple, user-friendly terms.

## II. Training simulations

### A. Object Placement drill

- **II-A-01.** Add a short narrative cutscene before the simulation begins. The cutscene should introduce the story and should not function as a tutorial.
- **II-A-02.** Show the cutscene immediately after selecting the Object Placement module from Mode Selection.
- **II-A-03.** Display the objective and Start button after the cutscene.
- **II-A-04.** Remove the hallway and spawn the user directly in front of the conveyor.
- **II-A-05.** Position the NPC near the user so that instructions can be delivered through dialogue and voice-over.
- **II-A-06.** Reduce unnecessary technical terminology, especially in statistics and results. Use simple, user-friendly terms.
- **II-A-07.** Add speaking voice/audio to the NPC.
- **II-A-08.** Make the guided mode a step-by-step instructional experience rather than a simulated practice session.
- **II-A-09.** Remove the Practice Set. Keep only the instructional portion to make the guided experience shorter. *(parang literal tinuturuan step by step kung paano)*
- **II-A-10.** Provide instructions one step at a time. The NPC should only proceed to the next instruction once the user completes the correct action.
- **II-A-11.** Start the instructions when the user approaches the item and positions their hand near it.
- **II-A-12.** Highlight interactive objects, such as the green button and items that need to be selected, to guide the user.
- **II-A-13.** Maintain consistent fruit and vegetable colors to avoid confusing the user.
- **II-A-14.** Reduce the conveyor's audio volume.
- **II-A-15.** Fix the issue where vegetables get stuck on the conveyor in unguided mode.
- **II-A-16.** Ensure vegetables that are missed or placed in another box are counted as missed points instead of remaining stuck on the conveyor. *(Ma’am: objects must not stop on the conveyor; add an extra box to catch objects the user did not take.)*
- **II-A-17.** If a fruit or vegetable is thrown outside the designated box, leave it on the ground instead of returning it to the conveyor. *(missed score kapag binato sa likod)*
- **II-A-18.** Add the appropriate computation of results for both guided and unguided training sessions.

### B. Pen Tracing

- **II-B-01.** Add a short narrative cutscene before the simulation, following the same approach as Object Placement.
- **II-B-02.** Show the cutscene immediately after selecting the Object Placement module from Mode Selection. *(copy-paste; read as Pen Tracing)*
- **II-B-03.** Display the objective and Start button after the cutscene.
- **II-B-04.** Remove the hallway at mag-spawn na sa room kasama si NPC.
- **II-B-05.** Fix the NPC's positioning and place it appropriately within the user's field of view.
- **II-B-06.** Position the NPC near the user so that instructions can be delivered through dialogue and voice-over.
- **II-B-07.** Reduce unnecessary technical terminology, especially in statistics and results. Use simple, user-friendly terms.
- **II-B-08.** Add speaking voice/audio to the NPC.
- **II-B-09.** Fix the accuracy computation of the Pen Tracing tool.
- **II-B-10.** Improve the guided Pen Tracing validation to properly identify whether the user follows the designated path.
- **II-B-11.** Make the guided mode a step-by-step instructional experience rather than a simulated practice session.
- **II-B-12.** Provide instructions one step at a time. The NPC should only proceed to the next instruction once the user completes the correct action.
- **II-B-13.** Start the instructions when the user approaches the item and positions their hand near it.
- **II-B-14.** Highlight interactive objects and items that need to be selected, to guide the user.
- **II-B-15.** When the user goes outside the designated line in guided mode:
  - Display a red indicator on the side of the screen.
  - Reset the tracing progress to the beginning of the current line.
  - Have the NPC explain that the attempt was incorrect and encourage the user to try again.
  - The NPC should observe the user while providing feedback.
- **II-B-16.** Ensure incorrect tracing attempts in the Practice Set require the user to repeat the task.
- **II-B-17.** Add the appropriate computation of results for both guided and unguided training sessions.

### C. Ball Drop Reflex drill

- **II-C-01.** Add a short narrative cutscene before the simulation.
- **II-C-02.** Show the cutscene immediately after selecting the Object Placement module from Mode Selection. *(copy-paste; read as Ball Drop)*
- **II-C-03.** Display the objective and Start button after the cutscene.
- **II-C-04.** Remove the hallway and position the NPC near the user.
- **II-C-05.** Position the NPC near the user so that instructions can be delivered through dialogue and voice-over.
- **II-C-06.** Reduce unnecessary technical terminology, especially in statistics and results. Use simple, user-friendly terms.
- **II-C-07.** Add speaking voice/audio to the NPC.
- **II-C-08.** Make the guided mode a step-by-step instructional experience rather than a simulated practice session.
- **II-C-09.** Remove the Practice Set. Keep only the instructional portion to make the guided experience shorter. *(parang literal tinuturuan step by step kung paano)*
- **II-C-10.** Provide instructions one step at a time. The NPC should only proceed to the next instruction once the user completes the correct action.
- **II-C-11.** Start the instructions when the user approaches the item and positions their hand near it.
- **II-C-12.** Highlight interactive objects and items that need to be selected, to guide the user.
- **II-C-13.** Change the positioning of the environment away from the basketball ring to avoid confusion.
- **II-C-14.** Make the ball drop location clearly visible to the user.
- **II-C-15.** Add clear instructional text explaining how to perform the Ball Drop activity.
- **II-C-16.** Add the appropriate computation of results for both guided and unguided training sessions.
- **II-C-17.** Ensure all instructions and feedback use simple, non-technical terminology.

### D. Reaction Light Burst drill

- **II-D-01.** Add a short narrative cutscene before the simulation.
- **II-D-02.** Show the cutscene immediately after selecting the Object Placement module from Mode Selection. *(copy-paste; read as Reaction Light)*
- **II-D-03.** Display the objective and Start button after the cutscene.
- **II-D-04.** Reduce unnecessary technical terminology, especially in statistics and results. Use simple, user-friendly terms.
- **II-D-05.** Add speaking voice/audio to the NPC.
- **II-D-06.** Fix the NPC positioning and interaction issues.
- **II-D-07.** Make the guided mode a step-by-step instructional experience rather than a simulated practice session.
- **II-D-08.** Provide instructions one step at a time. The NPC should only proceed to the next instruction once the user completes the correct action.
- **II-D-09.** Start the instructions when the user approaches the item and positions their hand near it.
- **II-D-10.** Highlight interactive objects and items that need to be selected, to guide the user.
- **II-D-11.** Shorten the Practice Set duration to avoid unnecessary waiting.
- **II-D-12.** Add more noticeable visual indicators to distinguish correct and incorrect actions.
- **II-D-13.** Remove the 9999 placeholder value.
- **II-D-14.** Add clear instructional text explaining how to perform the Ball Drop activity. *(copy-paste; read as Reaction Light)*
- **II-D-15.** Add the appropriate computation of results for both guided and unguided training sessions.
- **II-D-16.** Ensure all instructions and feedback use simple, non-technical terminology.

## III. Progression, calendar, and results

- **III-01.** Add locked icons to phases that are not yet accessible.
- **III-02.** Only require guided training when introducing a new phase or new mechanics. Avoid repeating guided instructions for familiar activities. *(Kung Phase I at Phase II pareho lang, at pinabilis lang ang Phase II, hindi na kailangan ang Guided ng Phase II.)*
- **III-03.** Move the Calendar inside the Progress menu.
- **III-04.** Redesign the Progress menu into a dashboard that displays the user's overall training progress, with the Calendar accessible within the same menu.
- **III-05.** Remove the Snooze button from the Calendar.
- **III-06.** Rename the "Today" button to a more appropriate label.
- **III-07.** Remove fixed training days and rest days. Users should be allowed to complete four sessions on consecutive or non-consecutive days, as long as they fulfill the required four sessions.
- **III-08.** Provide proper result computations for guided and unguided training sessions.
- **III-09.** Ensure the results and statistics use simple terminology that users can easily understand.

## IV. Other / administrative

- **IV-01.** Clarify the location and accessibility of the Admin Mode for consultation and demo purposes.
- **IV-02.** Verify that the Admin Mode is properly implemented and accessible to authorized administrators.
- **IV-03.** Review the overall system flow, particularly the transitions between Mode Selection, cutscenes, objectives, guided and unguided simulations, and Progress menu.

---

## Item count

| Section | Items |
|---|---|
| I General | 18 |
| II-A Object Placement | 18 |
| II-B Pen Tracing | 17 (+ 4 off-path bullets) |
| II-C Ball Drop | 17 |
| II-D Reaction Light | 16 |
| III Progression / calendar / results | 9 |
| IV Admin / flow | 3 |
| **Total numbered items** | **98** |

Batch order and current-build gaps: `Docs/LorR_VR_Revision_Batch_Plan.md`.  
Visual checklist with one Cursor prompt per letter: `Docs/LorR_VR_Revision_Checklist.html`.
