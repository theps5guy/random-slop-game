# Horror Tag VR

A Unity/Meta Quest VR multiplayer horror prototype built in five development sections.

## Start here

Read **[README_START_HERE.md](README_START_HERE.md)** first. Then follow the section guides in order:

1. [Section 1 — Foundation and arm-swing locomotion](README_START_HERE.md)
2. [Section 2 — Photon multiplayer and horror interactions](README_SECTION2.md)
3. [Section 3 — Monster AI and NavMesh setup](README_SECTION3.md)
4. [Section 4 — Progression, settings, cosmetics and local safety controls](README_SECTION4.md)
5. [Section 5 — Additional modes, map profiles and Quest performance baseline](README_SECTION5.md)

## Unity scripts

All C# source files are now organized under `Assets/Scripts`:

- `Core` — saved comfort settings, horror intensity, shared game events
- `Movement` — VR arm-swing locomotion and surface types
- `Net` — Photon PUN2 matchmaking, avatars, player state and rounds
- `Horror` — flashlight, doors, objectives, pickups, hiding, exits and events
- `AI` — monster profiles, monster brain, NavMesh behavior, procedural motion and tension audio
- `Meta` — local progression, settings menu, cosmetics and local player safety hooks
- `Modes` — Infection, Tag, Hide & Seek and Social mode rules
- `Maps` — map profiles, atmosphere and matchmaking UI bridge
- `Performance` — conservative Quest performance defaults

## Important project status

This repository contains source scripts and setup guides, **not a complete ready-to-build Unity project**. It does not yet include Unity scenes, prefabs, 3D models, animations, audio assets, a configured Photon App ID, or baked NavMeshes.

The scripts have been authored and reviewed for integration, but they have **not been compiled in Unity or tested on a Quest headset**. The next step is to import them into your Unity 2022.3 LTS project, install the packages listed in the guides, and resolve the first Unity Console errors before building the scenes and maps.

## Current technical choices

- Unity 2022.3 LTS
- Meta Quest Android build target
- Photon PUN2, matching the existing networking code
- Unity AI Navigation / NavMesh for monster ground navigation
- Original game assets and map layouts; do not copy another game's protected characters or maps

## Before any public release

The current progression is stored locally and is not cheat-proof. Cosmetic selection is local-only. Block hides an avatar locally; mute/report are integration hooks, not a live moderation service. Voice chat, account-backed friends, trusted moderation, parental controls, secure cloud progression, privacy/legal review, age rating, and store compliance still require implementation and testing.

Keep the game age-appropriate, make horror intensity adjustable, and keep monetization cosmetic-only and transparent.
