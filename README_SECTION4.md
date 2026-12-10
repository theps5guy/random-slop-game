# Horror Tag VR — Section 4 of 5
## Progression, settings, cosmetics, and player safety

This section adds a first playable version of progression and menus that connects to the existing Section 1–3 scripts. It uses **Photon PUN2**, matching the actual Section 2 implementation.

## Included scripts

| Script | Purpose |
|---|---|
| `Meta/PlayerProfile.cs` | Local XP, level, coins, evidence collection, cosmetic unlocks and equipped item |
| `Meta/ProgressionManager.cs` | Awards XP for pickups and completed rounds; awards coins for escaping |
| `Meta/SettingsMenu.cs` | Connects Unity UI controls to existing comfort and horror settings |
| `Meta/LocalPlayerSafety.cs` | Local block controls plus mute/report integration events |
| `Meta/CosmeticCatalog.cs` | ScriptableObject catalog of earned-currency cosmetics |
| `Meta/CosmeticShop.cs` | Buy and equip simple cosmetic tints using earned coins |

## Installation

1. Copy the `Assets/Scripts/Meta` folder into your Unity project's `Assets/Scripts` folder.
2. Make an empty GameObject named `ProgressionManager` in the Lobby scene and add the `ProgressionManager` component.
3. Make another persistent GameObject named `LocalPlayerSafety` in the Lobby and add the `LocalPlayerSafety` component.
4. Add `SettingsMenu` to a Canvas. Assign the dropdowns, sliders, and toggle in the Inspector.
   - Turn dropdown order: Snap Turn, Smooth Turn, Off.
   - Horror dropdown order: Gentle, Normal, Intense.
   - Snap angle: 15–90.
   - Smooth speed: 30–240.
   - Jump strength: 0.6–1.3.
5. Create a Cosmetic Catalog: **Assets > Create > HorrorTag > Cosmetic Catalog**. Add cosmetic entries with unique IDs, display names, coin prices, and tint colors.
6. Add `CosmeticShop` to your shop panel. Assign the catalog, button array, label array, balance label, and status label. Connect your Buy, Equip, and Clear buttons to the matching public methods.
7. Wire player-list buttons to `SetBlocked(actorNumber, true/false)`, `SetMuted(actorNumber, true/false)`, and `SubmitReport(actorNumber, reason)`. Call `RefreshAll()` after rebuilding the player list if you need to re-apply this room's local block visibility.

## Important integration limits

- **Persistence:** profile data uses local PlayerPrefs for this first playable version. It is not secure against cheating and does not sync between devices. A live game must validate XP, currency, purchases, and unlocks on a trusted backend.
- **Cosmetics:** the current tint is applied locally only. Network-visible cosmetics need server-validated selection and a shared cosmetic catalog.
- **Mute:** this section exposes `MuteRequested` so a voice system can implement actual per-player muting. The current project has no voice-chat package connected, so this does not mute voice by itself.
- **Report:** `ReportRequested` is an integration event only. It does not send a report to moderators. A trusted moderation service, review workflow, and privacy policy are required before public release.
- **Block:** hides the selected player's avatar on this device. It does not prevent matchmaking or guarantee that the blocked player cannot join the same room.
- **Vignette:** the existing `ComfortSettings.Vignette` preference is saved and exposed in the menu. A visual vignette renderer still needs to be added and tuned on-device.
- **Daily/weekly challenges, friends, voice moderation, and parental controls:** not represented as complete services here. They need reliable server/account integration rather than local-only buttons.

## Reward defaults

- Fuse: 10 XP
- Keycard: 15 XP
- Battery: 5 XP
- New evidence item: 20 XP
- Escaping a round: 100 XP and 40 coins
- Failed round: 20 XP

These are Inspector values on `ProgressionManager` and can be tuned.

## Testing checklist

- [ ] Collect a fuse and confirm XP increases.
- [ ] Collect a new evidence ID and confirm it is recorded only once.
- [ ] Escape a round and confirm XP and coins increase.
- [ ] Close and reopen the app; confirm local profile values persist.
- [ ] Change turn mode, snap angle, jump strength, and horror intensity; confirm values persist.
- [ ] Buy a cosmetic with earned coins and equip it.
- [ ] Block another player and confirm their avatar is hidden locally.
- [ ] Confirm the UI clearly explains that mute/report are not connected until a voice/moderation service is installed.

## Compatibility notes

Section 2 uses `Photon.Pun` and `Photon.Realtime`; this section does not introduce another networking SDK. The scripts rely on the existing `ItemPickup.LocalCollected`, `RoundManager.RoundEnded`, `PlayerState.All`, and `NetworkAvatar.SetVisible` APIs.

**Not compiled or tested in Unity or on Quest.** Import the scripts, check the Unity Console, then test each checklist item in Editor and on-device.