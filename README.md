# Earthquake Response Trainer

## Open and run

1. Open this project with Unity **6000.6.8f1**.
2. Open `Assets/Scenes/SampleScene.unity`. It is the enabled build scene.
3. Enter Play Mode and focus the **Game** view. The opening panel lets you explore before selecting **START TRAINING**.

The scene includes the XR Device Simulator and the XR Interaction Toolkit sample input bindings, so a headset is not required for a basic desktop walkthrough.

## Mac keyboard and mouse controls

- **WASD** supplies simulated thumbstick input when the corresponding axis mode is enabled. Use the left controller's primary axis for continuous movement.
- **1** toggles WASD input for the primary 2D axis; **2** toggles it for the secondary 2D axis; **3** toggles WASD input for direct device position translation.
- **Right mouse button + mouse movement** manipulates the selected simulated device. Press **R** to switch between translation and rotation. The scroll wheel can translate along the device's forward/back axis in translation mode.
- **Left mouse button** simulates the controller trigger/activate input.
- **Middle mouse button** resets the selected device's position or rotation, depending on the current mouse mode, and toggles cursor lock.

Direct device-position translation moves the simulated tracked device itself. Use controller thumbstick movement when checking whether the rig collides with the floor and apartment geometry.

## Scenario flow

- **Before — 30 seconds:** collect the emergency kit and enter a safe location.
- **During — 60 seconds:** get protected within the initial grace period, then remain protected through the shaking.
- **After — 60 seconds:** stay in place for the aftershock, which begins after 20 seconds and lasts 5 seconds. Then use the kit and check the phone.

The current trainer also fails on health reaching zero, missing phase objectives, moving before the aftershock ends, or touching an object recorded as displaced. After success or failure, the result is shown and the scene reloads after 6 seconds. **STOP DRILL** reloads immediately to the ready page.

## MacBook playtest checklist

1. Explore before starting; verify the opening panel does not start the earthquake automatically.
2. Start the drill, collect the kit, and enter the coffee-table safe zone before the 30-second timer expires.
3. During the quake, verify the phase label and countdown, then remain in the safe zone until the 60-second phase ends.
4. In the after phase, wait through the 20-second delay and 5-second aftershock; confirm that movement or task activation before it ends fails the run.
5. After the aftershock, activate the kit and phone; confirm both actions complete the run.
6. Use **STOP DRILL** during a run and confirm the scene returns to the ready page.

Desktop simulation is suitable for phase timing, UI, and basic interaction checks. Safe-zone calibration, impact damage, displaced-object contact coverage, body alignment, and haptic output still need validation with the target headset and controllers.
