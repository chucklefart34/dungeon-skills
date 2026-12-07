# Dungeon Skills

A low-poly isometric RPG roguelite for iOS and Windows. Dungeons are the main loop: pay to enter, mine, fight and loot, then extract to keep what you found. Skills, crafting and gear are inspired by Hypixel SkyBlock, MU Immortal and IdleOn.

- **Engine:** Unity 6000.6.12f1, Universal Render Pipeline, C#
- **Builds:** every push to `main` builds a Windows `.zip` and an unsigned iOS `.ipa` (for sideloading with SideStore) and attaches both to a [GitHub Release](../../releases).

## Project layout

```
Assets/Scripts/
  Core/        Bootstrap + GameRoot: the game builds itself from code at startup
  Visual/      Palette texture, flat-shaded MeshBuilder, reusable PropFactory
  World/       Lighting/environment, hub builder
  Player/      Movement, procedural avatar, interaction
  CameraRig/   Isometric follow camera
  Input/       GameInput: keyboard, gamepad and touch -> game intents
  UI/          HUD, virtual joystick, safe area
  Editor/      Project setup (URP, materials, scene) + CI build entry points
```

### Art pipeline
All models use one shared palette texture: each face's UVs point at a colour cell. One material for nearly everything keeps draw calls low on mobile and the style consistent. Models are generated in code for now. Blender models can replace any `PropFactory` mesh later by UV-mapping to the same palette.

### Opening locally
Clone the repo and open the folder in Unity Hub with 6000.6.12f1. On first open, `ProjectSetup` creates the URP pipeline, materials and `Assets/Scenes/Main.unity`. Open that scene and press Play. You can rerun setup from the menu: **Dungeon Skills > Run Project Setup**.

## Status

### Phase 1: Playable foundation
| # | Milestone | Status |
|---|-----------|--------|
| 1 | Project setup, CI builds (Windows + iOS) | Done (awaiting first green build) |
| 2 | Player movement, isometric camera, touch + keyboard input | Done (awaiting first green build) |
| 3 | Hub greybox (portal, stash, merchant, forge) | Done (props work, interactions show placeholder messages) |
| 4 | Combat: attack, dodge, health, 2 enemy types | Not started |
| 5 | Inventory: Run Bag + Stash | Not started |
| 6 | First dungeon: modular room kit + seeded layout | Not started |
| 7 | Mining nodes, chests, loot drops with rarity | Not started |
| 8 | Entry cost, extraction point, death rule | Not started |
| 9 | Sell loot, buy upgrade (close the loop) | Not started |
| 10 | Save/load, tuning, device testing | Not started |

### Design decisions
- **Death rule:** lose the Run Bag, keep equipped gear, plus a 1–2 slot secure pouch that is never lost.
- **Camera:** fixed 45° yaw, 42° pitch, 30° FOV perspective, scroll zoom on PC.
- **Platforms:** landscape only on iOS (15.0+). Resizable window on PC.

### Known issues / TODO
- Pinch-to-zoom on mobile is not implemented yet.
- Walls that fade when they block the camera are needed for dungeons (milestone 6).
- Script `.meta` files aren't committed yet. Unity generates them on first open, so commit them after that.
