# Horror Tag VR — Section 3 of 5
## Monster AI and Abandoned Facility setup

This section completes the missing AI controller used by `ProceduralMotion` and `TensionAudio`. The original Section 3 files are currently at the `Assets/Scripts` root in this repository; `MonsterBrain.cs` is in `Assets/Scripts/AI`. Unity compiles scripts across these folders normally.

## Included AI scripts

| Script | Purpose |
|---|---|
| `MonsterProfile.cs` | Per-monster movement, senses, fairness, searching, and ability settings |
| `AI/MonsterBrain.cs` | Master-client AI state machine: patrol, hear noise, investigate, chase, search, check lockers, recover |
| `ProceduralMotion.cs` | Lightweight procedural body/limb movement |
| `SafeZone.cs` | Keeps monsters from targeting players in protected spawn areas |
| `TensionAudio.cs` | Local heartbeat/drone intensity and gentle controller haptics |

## Required Unity packages

1. Use the same Unity 2022.3 LTS project and Photon PUN2 setup from Sections 1 and 2.
2. In **Window > Package Manager**, install **AI Navigation** (Unity package, `com.unity.ai.navigation`) so the NavMeshSurface component is available.
3. Confirm the map scene is included in Build Settings and contains the Section 2 `RoundManager`, `PlayerSpawner`, and horror systems.

## Add the first monster

1. In the Facility scene, create an empty root GameObject named `FacilityMonster`.
2. Add a **PhotonView**. Leave it as a scene object; do not instantiate a second copy on every client.
3. Add a **NavMeshAgent** and `MonsterBrain`.
4. In the PhotonView Inspector, add `MonsterBrain` to **Observed Components**. The scene object must be present in the same scene on every client and have a valid scene PhotonView ID.
5. Create a profile using **Assets > Create > HorrorTag > Monster Profile** and assign it to `MonsterBrain > Profile`.
6. Add child mesh/model objects for the monster. Optionally add `ProceduralMotion` and assign the brain, body, and limb transforms.
7. Add an AudioSource and assign optional investigation, chase, recovery, and locker-warning clips. Leave clips empty for silent testing.
8. Create a few empty waypoint objects around walkable corridors and assign them to `Patrol Points`. If you leave this empty, the monster chooses random NavMesh points around its spawn position.

## Bake the NavMesh

1. Create an empty object named `Navigation` and add **NavMeshSurface**.
2. Set its Collect Objects mode to **All** (or the map geometry layer), and use the intended walkable area.
3. Make sure floors have colliders and are included in the NavMesh bake.
4. Click **Bake** in the NavMeshSurface Inspector.
5. Confirm the monster's starting position is on the blue NavMesh and its Agent radius/height fit through the corridors.
6. Do not bake inaccessible ceilings, walls, or decorative props as walkable surfaces.

## Safe zone and hiding spots

- Add `SafeZone` to a spawn-room object with a BoxCollider set to **Is Trigger**. Its bounds define the protected area.
- Each locker/closet needs the existing Section 2 `HidingSpot` component, a PhotonView, an inside floor point, and an exit floor point.
- Keep the monster NavMesh outside the safe zone if possible. The AI also checks the safe-zone bounds before selecting or catching a player.
- The monster may check an occupied hiding spot during a search. It pauses first to give a clear warning; witnessed hiding is more likely to be discovered than an unobserved hiding spot.

## How the AI behaves

- **Patrol:** walks between assigned points or chooses random NavMesh points.
- **Investigate:** turns toward and walks to noises from hand slaps, doors, and generators. Loud noises travel farther.
- **Chase:** sees players in its field of view or at close range. If the profile is configured to be drawn to light, the longer sight range requires the player's flashlight to be on.
- **Search:** goes to the last known position and checks the area and nearby occupied hiding spots.
- **Recover:** pauses after catching a player. Caught players are temporarily downed and automatically get back up; teammates can help them sooner.
- **Fairness:** players in SafeZones, hidden players, downed players, temporarily immune players, and players climbing well above the monster cannot be caught.

## Important networking setup

- The Master Client runs the AI and sends monster state/transform updates through the monster's PhotonView.
- Add `MonsterBrain` to the PhotonView's **Observed Components** list. If this is missing, remote clients will not receive the synchronized monster state.
- Use one scene-placed monster per map for the first test. Do not create a separate local monster on every player.
- Keep the monster scene object and its PhotonView ID consistent in every build.
- The Master Client should be the authority for doors and player down-state changes. The AI calls the existing `Door.ServerSet`, `HidingSpot.ServerEject`, and `PlayerState.Down` methods.

## First test

1. Use a small test map with one floor, two walls, a NavMesh, one safe zone, one hiding spot, and one monster.
2. Start in Gentle horror mode first.
3. Confirm the monster stays idle during the lobby/countdown and begins patrolling once `RoundManager` enters Playing.
4. Make a noise near it and confirm it investigates.
5. Walk into its view, then break line of sight and move away. Confirm it searches the last known area instead of tracking you forever.
6. Hide in a locker and confirm it approaches/checks the locker with a warning pause.
7. Let it catch you and confirm the downed state, then automatic recovery.
8. Test with two clients. Confirm both see the same monster position and state.
9. Test Master Client leaving only after the basic two-client test works; scene PhotonView authority handoff can vary with the scene's PUN setup.

## Status and limitations

- The AI controller is now present in the repository and its code is designed to use the actual Section 2 APIs.
- **It has not been compiled or run in Unity, and has not been tested on Quest.** NavMesh baking, Photon scene-view synchronization, and real VR movement must be tested in the editor/headset.
- This is a first playable AI, not a finished adaptive director. Monster navigation cannot solve every custom climbing route; it uses Unity NavMesh ground paths.
- Monster art, animation clips, sound effects, map geometry, and lighting are still assets/setup work, not generated by these scripts.
- The AI uses simple fairness rules and should be tuned with real playtests. Keep the Gentle profile slower and less perceptive, and avoid loud/flash-heavy effects.
