# Earthquake Response Trainer — Project Tasks

This backlog compares the active Unity project with the attached **Earthquake Response Trainer Order of Events and Fail Conditions** PDF. The PDF supplies the intended experience and acceptance requirements; the task priorities and implementation observations below are this project review.

## Current implementation snapshot

- `Assets/Scenes/SampleScene.unity` is the only enabled build scene.
- The three phase timers, the 20 second aftershock wait, kit pickup/use tracking, phone use tracking, player health, and manager-driven haptics exist in code and are referenced by the active scene.
- The phase sequence is `BEFORE` → `DURING` → `AFTER`; the active scene uses 30 s, 60 s, and 60 s, with the aftershock at 20 s for 5 s. These match the attached PDF defaults.
- The manager's `safeZones` array now contains a trigger volume positioned beneath the living-room coffee table; its in-editor position and fit have not been visually checked yet.
- The active scene now has a safe zone. Displacement trackers and the player body touch marker are added at runtime by the trainer; their collision behavior still needs headset validation.
- The player has a trigger sphere and kinematic rigidbody for impact detection. The manager subscribes to death at runtime, and the health bar callback now targets the Slider's `value` setter. Damage tuning still needs playtesting.
- The trainer now opens on an explore-first menu with Start and Stop controls; XR ray interaction and the in-headset layout still need validation.
- The emergency kit and phone send phase-aware confirmation text when activated; physical XR input still needs a playthrough.
- The earthquake component references an AudioSource; its sound and the haptic setup still need an in-headset check.
- This task list is now in the project; a setup README has not been added yet.

## Tasks

### P0 — Make the core scenario playable

- [x] **Wire an under-furniture safe location in `SampleScene`.** Added a head-level `SafeZone` volume at the existing coffee table and assigned it to `EarthquakeTrainerManager.safeZones`. A separate interior-wall zone and visual calibration remain open. **Acceptance:** validate volume placement in Unity; hiding beneath the coffee table passes, while standing in an exposed area fails after the grace period.
- [x] **Wire displaced-object contact failures.** At quake start, the trainer now adds `DisplacedObject` to movable rigidbodies, excluding task objects and player touch colliders. It adds `PlayerTouchCollider` to the existing head/body health hitbox. **Acceptance:** validate on the headset that displaced props fail on contact after the quake, while undisturbed props and task items do not.
- [x] **Make the before-phase safe-location objective observable.** The manager now records entry into a protected safe-zone during BEFORE and fails if the player does not reach one before time expires. **Acceptance:** verify this flow in Unity with the kit and the coffee-table zone.
- [x] **Wire the health display and failure response.** Confirmed the head trigger sphere/kinematic rigidbody and manager death subscription; fixed the health event to call the Slider's `set_value`. **Acceptance:** still needs a playthrough confirming impacts deplete the visible bar to zero and produce the failure state; tune damage if required.
- [x] **Add an explore-first start/stop page.** The scenario no longer auto-starts. A small start panel lets the player explore before beginning, and a Stop button reloads to the ready page to reset the run. **Acceptance:** verify controller-ray clicks and the panel's visibility/placement in headset.
- [ ] **Run the end-to-end phase flow in headset.** Static review confirms the BEFORE → DURING → AFTER order and the active scene's 30 s / 60 s / 60 s timers with a 20 s wait and 5 s aftershock. Check early completion after both after-tasks and fail/stop/restart behavior. **Acceptance:** actions are accepted only in the intended phase and visible instructions/timers match the PDF during a complete playthrough.

### P1 — Complete required interactions and feedback

- [x] **Add task interaction feedback.** The manager now displays confirmation text when the kit is picked up/used and when the phone is checked; `TaskObject` events initialize safely. **Acceptance:** validate the messages and XR activate input in headset.
- [ ] **Verify emergency kit and phone interactions in headset.** Confirm activate input marks the held object used, the kit resets for the after phase, phone activation before the aftershock fails, and omitting either action fails. **Acceptance:** both actions register once at the correct time and missing either produces the specified failure.
- [ ] **Validate displaced-object timing.** The PDF says to stay away from broken/displaced objects after the earthquake; current code evaluates displacement after the main quake and fails on touched objects from then on. Confirm this timing and contact coverage match the intended rule. **Acceptance:** player contact during the correct post-quake window fails with clear feedback.
- [ ] **Finish sound design.** Quake audio is now silenced outside shaking and plays during the main quake and aftershock; falling dust and small debris are emitted during both events. Task-object event hooks remain empty, so phase, object-hit, and kit/phone cues still need review. **Acceptance:** key events have clear, comfortable, non-masking audio cues.
- [ ] **Validate haptic feedback on target hardware.** The manager references two `HapticImpulsePlayer` components and sends quake pulses. Confirm controller mapping, strength, duration, and behavior for quake and hit feedback on the target headset. **Acceptance:** haptics work on supported devices and degrade safely when unavailable.
- [ ] **Add a player model/body embodiment.** The PDF explicitly requests a player model. Add a body representation that follows the XR origin without obstructing view or interactions. **Acceptance:** the player can see a correctly aligned body/hands in the experience.

### P2 — Release readiness

- [ ] **Run a complete scenario playthrough and tune thresholds.** Visually calibrate the new coffee-table safe zone, then check crouch height, displacement thresholds, hit speed/damage, movement tolerance, and quake intensity with a real headset. **Acceptance:** each documented fail condition is reproducible and ordinary tracking jitter does not cause false failures.
- [ ] **Confirm target build configuration.** Verify the configured XR loader, input bindings, and active build scene on the intended headset/platform. **Acceptance:** a clean target build launches directly into the trainer and supports grab, activate, tracking, audio, and haptics.
- [x] **Document setup and reset behavior.** Added a README covering the active scene, Mac simulator controls, expected phase flow, playtest checklist, and reset behavior. **Acceptance:** headset-only physics and haptic checks remain explicitly identified as hardware validation.

## Requirement coverage from the attached PDF

| PDF requirement | Current review |
| --- | --- |
| BEFORE: 30 seconds; grab emergency kit; find safe location | Timer, kit tracking, safe-zone entry tracking, and an assigned under-furniture zone exist; scene placement still needs calibration. |
| DURING: 1 minute; avoid unstable heavy objects/windows; hide or drop-cover-hold; wait | Timer and protection logic exist with an assigned safe zone. Avoidance is communicated in instructions but not separately detected. |
| DURING failures: health reaches zero; fail to protect; move/stand during quake | Health trigger and manager death subscription exist; the health bar Slider callback is wired; runtime impact behavior still needs validation. |
| AFTER: 1 minute; wait 20 seconds for aftershock; use kit; check phone; avoid displaced objects | Timer, aftershock, kit/phone tracking exist; movable rigidbodies receive displacement trackers at quake start. |
| AFTER failures: move too soon; omit kit/phone; touch displaced objects | Movement/task omissions are implemented; displaced-object contact is wired through runtime trackers and the player body marker, pending headset validation. |
| Additional: player model, sound design, haptic feedback | Model not found in active scene; quake AudioSource and haptic references exist; full feedback design and device validation remain. |

