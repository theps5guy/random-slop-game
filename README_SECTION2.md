# Horror Tag VR: Section 2 of 5 (Multiplayer + Horror Mechanics)

**Do Section 1's setup and movement test first.** Everything below builds on that rig.
All scripts live in `Assets/Scripts/` (new folders: `Net/` and `Horror/`; `Core/` and `Movement/` got updates).

## Important change: PUN2 instead of Fusion
Section 1 said Photon Fusion. I switched to **Photon PUN2** because it's simpler for beginners, it's what most Gorilla Tag-style games use, and I know its API well enough to write it without being able to test. Tradeoff: Photon has put PUN into maintenance mode (it works and is supported, but gets no new features), and the free plan allows **20 players online at once**. All networking is in `Net/` and the `[PunRPC]` calls, so it can be moved to Fusion later if you grow.

## What's new
| Script | What it does |
|---|---|
| `Net/GameNetwork` | Connect, quick match, private rooms (4-letter code), leave. Auto-generated safe names. |
| `Net/MatchmakingPad` + `CodeDial` | Walk-up pads in the Lobby (no menus needed): Quick Match, Create Private, Join Private (4 letter dials). |
| `Net/PlayerSpawner` | Puts you at a spawn point and creates your avatar. |
| `Net/NetworkAvatar` | Syncs head + hands. Shares hand-slap sounds so you hear teammates' footsteps in the distance. |
| `Net/PlayerState` | Hidden / downed status. Downed players get up after 25 s, sooner if a teammate presses trigger on them. |
| `Net/RoundManager` | Wait, countdown, 15-min round, win/lose, returns everyone to the Lobby. |
| `Horror/Flashlight` | Left X button toggles. 4 min battery, flickers when low. Others see your beam. |
| `Horror/Door` | Open/close, keycard and power locks, slams, red/green lock light. |
| `Horror/ItemPickup` | Keycard L1/L2, Fuse, Battery (personal), Evidence (team + saved ID). |
| `Horror/Generator` | Spend team fuses to power a group (0 fuses = plain switch). Loud: attracts monsters. |
| `Horror/PoweredLight` | Lights follow power, flicker, blackout. |
| `Horror/HidingSpot` | Lockers etc. Frozen, invisible, flashlight off. First-come, first-served. |
| `Horror/ExitZone` | Escape area. Team wins when exit is unlocked and all non-downed players are inside. |
| `Horror/ObjectiveManager` | Team progress (keys, fuses, power, evidence) stored in room properties. |
| `Horror/RandomEventDirector` | Fair scare events: flicker, distant noise, door slam, blackout. |
| `Horror/SurfaceAudio`, `WristHUD`, `IInteractable`/`HandInteractor` | Surface sounds, wrist display, hand "use" system. |
| `Core/GameEvents` | `NoiseSystem` (monsters will listen in Section 3) and `LightEvents`. |

**Child-safety design so far:** players can't type names (generated), room codes have no vowels (can't spell words), and quick match only pairs players who picked the same scariness, so Gentle players stay in Gentle rooms. Room scariness controls monster speed/senses and event frequency for everyone; your personal setting controls your own light brightness and loud sounds.

## Setup (step by step)
1. **Install PUN2:** Unity Asset Store > search "PUN 2 - FREE" > Add to My Assets > Package Manager > Import. Let the PUN Wizard open; skip email, close it.
2. **Photon account:** make a free account at photonengine.com > Create New App > type **PUN** > copy the **App ID**. In Unity: **Window > Photon Unity Networking > Highlight Server Settings**, paste into **App Id PUN**.
3. **TextMeshPro:** Window > TextMeshPro > Import TMP Essential Resources.
4. **Layers:** add `Interactable` (keep `Player` and `Surface` from Section 1).
5. **Copy the new `Assets/Scripts` folder over your old one** (it replaces `GorillaLocomotion`, `HorrorIntensity`).
6. **On PlayerRig** add: `HandInteractor` (Left Hand = LeftHandAnchor, Right Hand = RightHandAnchor, Interact Mask = Interactable only).
7. **Build the avatar prefab:** create `NetworkedAvatar` in `Assets/Resources/`:
   - Root: **PhotonView** (Synchronization: Unreliable; in **Observed Components** add `NetworkAvatar` and `Flashlight`), plus `NetworkAvatar`, `PlayerState`, `Flashlight`.
   - Children: `Head` (sphere 0.25), `LeftHand` (sphere 0.1), `RightHand` (sphere 0.1). **Remove their colliders.**
   - Under `LeftHand` add a **Spot Light** pointing forward (range ~12, angle ~50). Assign it to `Flashlight > Spot`.
   - Add a child `ReviveZone`: Sphere Collider, **Is Trigger**, radius 0.4, layer `Interactable`.
   - On `NetworkAvatar` assign Head/Left/Right Visual, tick the head sphere in **Hide For Owner**, and list all renderers in **All Renderers**.
8. **Lobby scene:** add `GameNetwork` (tick **Offline Test Mode** to test alone), `PlayerRig`, a floor, a `PlayerSpawner` (set Spawn Points), `SurfaceAudio`. Make a pad (cube, Collider on `Interactable`) with `MatchmakingPad` set to **QuickMatch**, Map Scene = your map's exact scene name. Optional: a **CreatePrivate** pad with a TMP text for the code, and a **JoinPrivate** pad with 4 `CodeDial` cubes.
9. **Test map scene** (`TestMap`): `PlayerSpawner`, `RoundManager` (assign Exit Zone), `ObjectiveManager`, `RandomEventDirector`, `SurfaceAudio`, and a few of each prop:
   - **Door** (hinge pivot!), **ItemPickup** x3 (Fuse, Fuse, Keycard1), **Generator** (group `main`, fuses 2), **HidingSpot**, **ExitZone**, a few **PoweredLight**.
   - Every networked prop needs a **PhotonView** (added automatically) and a Collider on `Interactable` (except ExitZone/Generators needing one too).
10. **File > Build Settings:** add **Lobby** first, then your map scene(s).
11. **WristHUD (optional):** World Space Canvas (scale 0.001) under LeftHandAnchor with a TMP text; assign to `WristHUD`.

## Testing
**Solo (no internet):** tick Offline Test Mode, press the QuickMatch pad. You should load the map, spawn, see the wrist timer.

**Two players:** build to the Quest, and run the Unity Editor (or a second Quest) at the same time.
- [ ] Both players appear, heads and hands follow real movement.
- [ ] Left X toggles the flashlight; the other player sees the beam; battery drops.
- [ ] A door opens for both; locked door stays shut until Keycard1 is collected; red/green light changes.
- [ ] Both grab fuses (fuse count shows on the wrist). Generator with 2 fuses turns on, lights come on, doors with that group unlock.
- [ ] Hiding: you vanish for the other player; they can't enter the same locker.
- [ ] Walk into ExitZone together after power is on: **Escaped**, then back to Lobby.
- [ ] Private room: create on one device, join with the 4 dials on the other.
- [ ] Gentle vs Intense players don't match in quick match.

## Status tracker
**Written (NOT compiled or run; I can't open Unity):** everything above.

**Needs YOUR assets (I can't make or test them):**
- Audio clips: door sounds, footsteps per surface, generator, distant noises. Free CC0 sources: freesound.org, kenney.nl, pixabay.com (check each license).
- 3D models: avatar looks (spheres for now), doors, lockers, props. Section 3 uses simple blocked-out geometry for Map 1.

**Not in Section 2 (planned):**
- Monsters, NavMesh, door/locker interaction by monsters (Section 3). `NoiseSystem`, `Door.ServerSet`, `HidingSpot.ServerEject`, `PlayerState.Down()` are ready for them.
- Voice chat (Photon Voice + moderation), friends-only rooms (Meta Platform SDK), reporting/blocking/muting (Section 4).
- Real menus and settings screen (Section 4).

**Known limits:**
- If the Master Client leaves mid-round, ExitZone's "who's inside" list resets for the new master. Players already inside should step out and back in.
- Round timing assumes all players finish loading within 20 s.
- PUN's free plan caps at 20 players online at once.
- Expect small compile errors on first import. Copy the exact Unity Console text to me and I'll fix them.

**Next (Section 3):** monster AI (patrol, hear noise, investigate, chase, lose track, check lockers) and Map 1, the Abandoned Facility.
