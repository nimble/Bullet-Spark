# Bullet Spark

**Skyline Relay** gives you 90 seconds above the clouds with a pulse gauntlet. Break as many hovering drones as you can before time runs out or your shield fails.

This is a single-player, offline Unity prototype with one arena. No multiplayer or installable phone build is included. Unity Play Mode and physical device testing are still pending.

## Play in the Unity Editor

1. Clone this repository or download and extract the ZIP. Install [Unity 6.3 LTS, 6000.3.11f1](https://unity.com/releases/editor/whats-new/6000.3.11f1), the version in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).
2. In [Unity Hub](https://docs.unity.com/en-us/hub/project-manage), select **Projects → Add → Add project from disk**. Choose the folder containing `Assets`, `Packages` and `ProjectSettings`, not the `Assets` folder itself.
3. Open the project and let Unity restore packages. Open [Relay.unity](Assets/BulletSpark/Scenes/Relay.unity) in the Project window, set the Game view to landscape and press **Play**. The game builds the arena at runtime.
4. Focus the Game view and press **Enter** or click **START RUN**.

## Controls

| Action | Phone or tablet (landscape) | Desktop |
| --- | --- | --- |
| Move | Drag on the left | W A S D |
| Look | Drag on the right | Mouse |
| Pulse | Hold **FIRE**. Drag while holding to look by default. | Hold left mouse button |
| Pause | Tap the pause button | Esc |
| Start, resume or retry | Tap **START RUN**, **RESUME** or **RETRY** | Enter |

Use **LOOK − / +** for camera sensitivity and **SFX** to toggle sound on the title or pause screen. **FIRE DRAG** switches between **LOOK** (the default) and **FIXED**. Fixed stops the finger holding FIRE from turning the camera, but another finger can still drag on the right to look. The setting is saved on the device and doesn't affect mouse controls.

- **Score:** Three hits break a drone for 100 points. Break another within four seconds to earn 200, then 300, up to **500 per drone**.
- **Charge:** Release the pulse control to recharge. Empty the meter and the gauntlet locks briefly while it recharges.
- **Shield:** Recovery starts after four seconds without damage.

## Development

The project uses the Built-In Render Pipeline and [Input System 1.17.0](Packages/manifest.json).

- **Round rules:** Tune the timer, chain window and energy costs in [RunState.cs](Assets/BulletSpark/Scripts/RunState.cs).
- **Arena and models:** Edit the shape lists for the [arena](Assets/BulletSpark/Relay.txt), [drone](Assets/BulletSpark/Drone.txt) or [gauntlet](Assets/BulletSpark/Gauntlet.txt). [Forms.cs](Assets/BulletSpark/Scripts/Forms.cs) builds meshes from these lists when the scene starts. Keep blocking shapes axis-aligned: their box colliders do not rotate.

With the .NET 8 SDK installed, run the isolated round rules tests from the repository root:

```sh
dotnet run --project Tests/Rules.csproj
```

The initial [rules suite](Tests/RunStateTests.cs) passed on .NET 8 for the clock, energy, scoring, shield and replay. It does not load the Unity scene. See [Device QA](Docs/Device-QA.md) for Android and iOS build steps and hands-on checks.

## Design reference

The mobile FPS pacing and touch controls take inspiration from *Bullet Force* ([iOS](https://apps.apple.com/ca/app/bullet-force/id1009134067), [Android](https://play.google.com/store/apps/details?id=com.blayzegames.iosfps)). Bullet Spark uses its own code, arena and visual design.
