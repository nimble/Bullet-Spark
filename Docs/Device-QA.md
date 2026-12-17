# Skyline Relay: device checks

Use this checklist on each new build. Empty boxes are checks to perform, not passing results.

## Build locally

Install the target modules for the project's editor version in Unity Hub. First [run the scene in the Editor](../README.md#play-in-the-unity-editor) and check the Console for import or script errors.

In **File → Build Profiles**, [add a profile](https://docs.unity3d.com/6000.3/Documentation/Manual/create-build-profile.html) for Android or iOS and select **Switch Profile**. Verify that the first enabled [scene](https://docs.unity3d.com/6000.3/Documentation/Manual/build-profile-scene-list.html) is `Assets/BulletSpark/Scenes/Relay.unity`. Enable **Development Build** for diagnostics. Keep build outputs and signing credentials out of source control.

The [player settings](../ProjectSettings/ProjectSettings.asset) target Android API 26 or newer (ARM64, IL2CPP) and iOS 15.0 or newer. These are project settings, not tested compatibility claims. Replace the placeholder identifier `com.bulletspark.relay` with one you control before distribution.

### Android

1. Install [Android Build Support, Android SDK & NDK Tools and OpenJDK](https://docs.unity3d.com/6000.3/Documentation/Manual/android-install-dependencies.html).
2. Connect the test phone by USB, enable [USB debugging](https://developer.android.com/studio/run/device) and authorize your development computer on the phone.
3. For a test APK, leave **Export Project** and **Build App Bundle (Google Play)** off. Choose the phone under **Run Device** and select [Build and Run](https://docs.unity3d.com/6000.3/Documentation/Manual/android-BuildProcess.html). Use debug signing for local testing.

### iPhone or iPad

1. For a local build, use a Mac with [iOS Build Support and Xcode](https://docs.unity3d.com/6000.3/Documentation/Manual/ios-environment-setup.html). Set a unique bundle identifier in iOS Player Settings.
2. Select [Build](https://docs.unity3d.com/6000.3/Documentation/Manual/iphone-BuildProcess.html) and choose a new, empty output folder. Open the generated Xcode project.
3. Under **Signing & Capabilities**, select your team and configure automatic signing. Choose your connected device as the run destination, enable Developer Mode if prompted, then [run from Xcode](https://developer.apple.com/documentation/xcode/running-your-app-on-simulated-or-physical-devices).

## Run on hardware

- [ ] Launch in airplane mode. Rotate between both landscape orientations. Confirm the HUD and controls stay clear of notches and home indicators.
- [ ] Move and drag **FIRE** simultaneously. Lift each thumb separately, then swap the order. Neither movement nor pulses should stick.
- [ ] With **FIRE DRAG: LOOK**, drag the FIRE button and confirm the camera turns while pulsing. Switch to **FIXED** from the pause screen. Confirm FIRE still pulses without moving the camera, a separate right-side swipe still looks, and a quick release and re-press doesn't leave FIRE stuck. Relaunch to check Fixed is saved, then switch back to Look. Desktop mouse aim should work in both modes.
- [ ] Walk into walls and around corners. Check for clipping, getting stuck or leaving the arena.
- [ ] Break a drone in three hits, then another within four seconds. Expect 300 total points. Wait over four seconds and check the next drone earns 100. Confirm charge and shield recover as described in the [controls](../README.md#controls).
- [ ] Pause mid-round. Wait ten seconds. Confirm the clock and shield stay put, adjust audio and sensitivity, then resume. Repeat with the app backgrounded during a two-thumb gesture.
- [ ] Test both endings: **TIME UP** after 90 seconds and **SIGNAL LOST** at zero shield. Check the score, drone count and hit percentage. Retry and confirm a fresh score, timer and shield.
- [ ] Set a personal best, close the app and relaunch. Check the best score is still there and a weaker run does not overwrite it.
- [ ] Run five rounds on a phone and a tablet if available. Check the start and end of the session for frame drops, memory growth, heat, input lag and repeated errors.

Record the commit, editor version, device model, OS and build type. For failures, include the action that triggered the issue, expected and observed behavior, and a short log or screen recording with personal details removed.
