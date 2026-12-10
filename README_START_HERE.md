# Horror Tag VR: Section 1 of 5 (Foundation + Movement)

## The 5-section plan
| # | Section | Contents |
|---|---------|----------|
| 1 | **Foundation (this one)** | Engine, architecture, setup, arm movement, comfort + horror-intensity settings |
| 2 | Multiplayer + horror mechanics | Photon rooms/matchmaking, private rooms, flashlight, doors, hiding, keycards, generators, objectives |
| 3 | Monsters + Map 1 | Monster AI (patrol/investigate/chase/search), Abandoned Facility layout + escape sequence |
| 4 | Progression, shop, safety | XP, challenges, collection book, cosmetics shop, reporting/blocking/mute, parental protections |
| 5 | More maps + other modes | Forest, Underground, School, City, Infection, Tag, Hide and Seek, Social lobby, optimization |

## Engine choice
- **Unity 2022.3 LTS** (URP, Android/IL2CPP/ARM64). Most Quest games and Gorilla Tag-style games use it, and it has the most tutorials and the best Quest tooling.
- **Meta XR Core SDK** for headset, controllers, and (later) store purchases.
- **Photon PUN2** for multiplayer, matching the actual Section 2–5 code. PUN2 is in maintenance mode, so plan a migration before a large public release.
- **Unity NavMesh (AI Navigation package)** for monster pathfinding (Section 3).

## Architecture
```
PlayerRig (Rigidbody, GorillaLocomotion, TurnController)
 ├─ OVRCameraRig            (Meta SDK prefab, Tracking Origin = Floor Level)
 │   └─ TrackingSpace: CenterEyeAnchor (head), LeftHandAnchor, RightHandAnchor
 └─ BodyCollider            (auto-created by script)

Core/      ComfortSettings, HorrorIntensity, TurnController   (saved options every system reads)
Movement/  GorillaLocomotion, SurfaceTag                      (arm movement + surface types)
```
Later sections add: Net/ (Photon), Horror/ (flashlight, doors, objectives), AI/ (monsters), Meta/ (progression, shop), Maps/.

## Setup (step by step)
1. Install **Unity Hub**, then **Unity 2022.3 LTS** with **Android Build Support** (include OpenJDK and Android SDK).
2. Create a new project from the **3D (URP)** template. Name it `HorrorTag`.
3. **File > Build Settings**: switch to **Android**. In Player Settings set Scripting Backend **IL2CPP**, Target Architecture **ARM64**, Graphics API **Vulkan**, Minimum API Level **29**.
4. **Window > Package Manager**: install **Meta XR Core SDK** (search "Meta XR" in Unity Asset Store > My Assets, or the Meta registry). Run **Meta > Tools > Project Setup Tool** and click **Fix All**.
5. Copy the `Assets/Scripts` folder from this download into your project's `Assets` folder.
6. **Create layers** (Edit > Project Settings > Tags and Layers): `Player` (note its number, default script value is 8) and `Surface`.
7. Make the rig: create an empty object `PlayerRig`. Drag the **OVRCameraRig** prefab in as its child. Add components to `PlayerRig`: **Rigidbody**, **GorillaLocomotion**, **TurnController**.
8. In `GorillaLocomotion` drag in: **Head** = `CenterEyeAnchor`, **Left Hand** = `LeftHandAnchor`, **Right Hand** = `RightHandAnchor`. Set **Player Layer** to your Player layer number. Set **Surface Mask** to every layer *except* Player.
9. Make a test scene: a big floor cube, a few walls, a tall climbable box, and a gap to jump. Put them on the `Surface` layer. Optionally add `SurfaceTag` and pick a type.
10. Plug in the Quest (Developer Mode on), **File > Build And Run**.

## How to test (do this before Section 2)
- [ ] Push down on the floor with both hands: you rise/move forward.
- [ ] Swing arms: you move across the floor.
- [ ] Let go while pushing: you jump and fly with momentum.
- [ ] Push off a wall; hold a hand on a wall/box edge and pull yourself up (climbing).
- [ ] You cannot walk through walls with your body.
- [ ] Right stick turns you (snap by default). No turning left/right drift.
- [ ] Comfortable at 72 Hz+, no judder.

**Tuning knobs** (on `GorillaLocomotion`): `jumpMultiplier` (stronger/weaker jumps), `maxJumpSpeed`, `handRadius`, `releaseDistance` (if hands feel too sticky, lower it; too slippery, raise it).

## Status tracker
**Written across Sections 1–5 (code written, NOT yet compiled or run):**
- Section 1: arm-swing locomotion, body collision, snap/smooth turning, surface tags, saved comfort and horror settings.
- Section 2: Photon PUN2 matchmaking, player avatars/state, flashlight, doors, pickups, generators, hiding, objectives, exits, and round flow.
- Section 3: NavMesh monster AI, patrol/investigate/chase/search, hiding-spot checks, safe zones, procedural motion, and tension audio.
- Section 4: local XP/levels/coins, settings UI bridge, earnable cosmetic catalog/shop, and local block/mute/report integration hooks.
- Section 5: Infection, Tag, Hide & Seek, Social mode identity, map profiles/atmosphere, matchmaking UI bridge, and Quest performance defaults.
- All scripts are organized under `Assets/Scripts` in the repository.

**Honest limits:**
- I cannot run Unity or a Quest. This code is **untested on a headset**. Expect to tune the feel and fix small compile errors. Send me any console error text and I'll fix it.
- Not in Section 1: vignette visuals (flag exists, effect is in Section 4 with the settings menu), hand visuals/models, bare-hand tracking (Gorilla Tag-style games use controllers; I recommend skipping hand tracking), settings menu UI.
- Walking physically into a wall in real life can push your head past it (body collider follows the head). A fade-out safety is planned for Section 2.

**Still required:** create the actual Unity scenes, prefabs, maps, monster/player models, animations, audio, NavMeshes, and UI; configure Meta XR and Photon; then compile and test on Quest. Sections 2–5 have code and setup guides, but they are not verified builds.

## Things to know before you launch
- **Age:** Meta's Quest accounts and store rules limit young users (check Meta's current policy; as I understand it under-10 accounts aren't allowed). Your real audience on Quest is likely 10+, so check the Horizon Store age-rating requirements early.
- **Monetization:** Your rules (no loot boxes, clear prices, parental protections) fit Meta's policies. Purchases go through Meta's in-app purchase system, built in Section 4.
- **Originality:** All names, monsters, and maps will be original, no Gorilla Tag/Gilla/Big Scary assets.
