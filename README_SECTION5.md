# Horror Tag VR — Section 5 of 5
## Additional maps, modes, and Quest performance baseline

This section adds the reusable systems for more maps and non-horror modes. It continues to use **Photon PUN2**, matching Section 2 and Section 4.

## Included scripts

| Script | Purpose |
|---|---|
| `Modes/GameModeManager.cs` | Master-authoritative Infection, Tag, and Hide & Seek rules; Social mode status |
| `Modes/ModeTagTrigger.cs` | Hand-trigger tagging for the non-horror modes |
| `Maps/MapProfile.cs` | ScriptableObject describing a map, its scene, atmosphere, and supported modes |
| `Maps/MapSceneSetup.cs` | Applies each map's fog and ambient-light settings |
| `Maps/MapMatchButton.cs` | Canvas button bridge to the existing PUN2 matchmaking |
| `Performance/QuestPerformanceBootstrap.cs` | Conservative 72 Hz Quest baseline and physics settings |

## Important: what this section does and does not generate

These scripts are the systems layer. They do **not** magically create finished Forest, Underground, School, or City art assets. Those maps still need Unity scenes, geometry, collision, lighting, props, audio, spawn points, and NavMesh surfaces. Use original assets and layouts; do not copy another game's maps or characters.

Recommended scene names:
- `Facility` — Abandoned Facility (Section 3)
- `Forest` — Whispering Forest
- `Underground` — Echo Tunnels
- `School` — Closed School
- `City` — Empty Downtown

## Installation

1. Copy `Assets/Scripts/Modes`, `Assets/Scripts/Maps`, and `Assets/Scripts/Performance` into your project's `Assets/Scripts` folder.
2. For each non-horror map scene, add a GameObject named `GameModeManager`. Add a **PhotonView** and the `GameModeManager` component to it. Set the round duration and start delay.
3. For Horror scenes, keep the existing `RoundManager`. Do not use the non-horror manager to run the Horror escape mode.
4. For Infection, Tag, and Hide & Seek scenes, disable/remove the `RoundManager` from that scene. `GameModeManager` disables it automatically at runtime, but removing it avoids duplicate scene setup.
5. On the local PlayerRig's left and right hand anchors, add `ModeTagTrigger` (one per hand). Assign the matching hand Transform to `Local Hand`; set Contact Radius around 0.18 m. The updated script checks synchronized avatar head/hand positions directly, so you do not need colliders on avatar meshes.
6. Create a `MapProfile` asset: **Assets > Create > HorrorTag > Map Profile**. Set its scene name exactly as shown in Build Settings, theme, atmosphere, and available modes.
7. Add `MapSceneSetup` to each map scene and assign its profile. Add the scene to **File > Build Settings**.
8. Optional menu: add `MapMatchButton` to a UI object, assign a profile and mode, and connect a Unity Button to `QuickMatch` or `CreatePrivate`.
9. Add one `QuestPerformanceBootstrap` to the Lobby scene. It persists only if you put it on the same GameObject as your persistent network bootstrap; otherwise add one per scene.

## Mode rules

- **Horror:** existing Section 2/3 objective, monster, and escape rules.
- **Infection:** one player starts infected. Infected players tag others; everyone becomes infected for an infected-team win. If time runs out first, survivors win.
- **Tag:** one player starts as IT. A successful tag transfers IT to the tagged player. The player who is IT when time expires loses.
- **Hide & Seek:** one seeker starts. Tagged hiders join the seeker team. If everyone is found, seekers win; if time expires, remaining hiders win.
- **Social:** no tag round timer; players can explore and hang out. This is not a voice-chat or moderation implementation.

Tag requests are sent to the Master Client, which checks the sender, current mode/team, and distance between networked head positions. This is a basic prototype rule, not a cheat-proof competitive anti-cheat system.

## Map build checklist

Every playable map scene needs:
- [ ] A PlayerSpawner with multiple spawn points.
- [ ] Correct floor, wall, and climbable-surface colliders.
- [ ] A SafeZone around the spawn/lobby area.
- [ ] Horror mode: RoundManager, ObjectiveManager, ExitZone(s), and the required horror props.
- [ ] Horror mode: NavMeshSurface baked for the walkable monster area, plus MonsterBrain and a MonsterProfile once the missing AI script is added.
- [ ] Non-horror mode: GameModeManager with PhotonView.
- [ ] MapSceneSetup with the correct MapProfile.
- [ ] Audio zones and spatial ambience.
- [ ] Lighting tested in headset; keep dark areas navigable and comfortable.
- [ ] Add scene to Build Settings and set its exact name in the matchmaking pad/profile.

## Quest performance baseline

- Start at 72 Hz for Quest 2/3/3S, then test higher refresh rates only if the scene holds frame time reliably.
- Prefer baked lighting, simple colliders, occlusion culling where useful, and object pooling for repeated effects.
- Avoid lots of realtime shadow-casting lights, transparent particles, expensive post-processing, and many moving rigidbodies.
- Profile on the actual headset using Unity Profiler/OVR Metrics Tool. Do not decide performance from the Editor Game view alone.
- Keep movement and collision responsive; never reduce physics quality so far that hands tunnel through walls.

## Honest limitations and next fixes

- These systems are **written but not compiled or tested in Unity or on Quest**.
- The current repository's Section 3 folder does not contain `MonsterBrain.cs`, even though `ProceduralMotion.cs` and `TensionAudio.cs` reference it. Horror mode is not complete until that missing AI controller is added and wired to the NavMesh.
- Social mode currently supplies the mode identity and a no-round behavior; friends lists, voice chat, room moderation, and parental controls require their own account/backend services.
- The map profiles and lighting setup do not replace creating the actual 3D maps.
- Photon PUN2 is in maintenance mode and its free concurrent-player limit is constrained. This section intentionally stays compatible with your existing code; a future migration should be planned before a public launch.

## Test checklist

- [ ] Horror quick match still loads the selected map and uses RoundManager.
- [ ] Infection starts with one infected player and spreads by hand tag.
- [ ] Tag passes IT after a valid hand tag.
- [ ] Hide & Seek converts tagged hiders into seekers.
- [ ] Social room does not start a timed round.
- [ ] Two clients see consistent mode status and round result.
- [ ] Players cannot tag from across the map; the master checks synchronized hand-to-avatar contact.
- [ ] All map scenes load on Quest and maintain the target frame rate.
