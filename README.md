# Dungeon Skills

A low-poly isometric RPG roguelite for iOS and Windows. Dungeons are the main loop: pay to enter, mine, fight and loot, then extract to keep what you found. Skills, crafting and gear are inspired by Hypixel SkyBlock, MU Immortal and IdleOn.

- **Engine:** Unity 6000.6.12f1, Universal Render Pipeline, C#
- **Builds:** every push to `main` builds a Windows `.zip` and attaches it to a [GitHub Release](../../releases). To build the iPhone `.ipa` too (unsigned, for SideStore), go to **Actions → Build → Run workflow** and tick **ios**.

## Project layout

```
Assets/Scripts/
  Core/        Bootstrap + GameRoot: the game builds itself from code at startup
  Visual/      Palette texture, flat-shaded MeshBuilder, reusable PropFactory
  World/       Lighting/environment, hub + training grounds builders, boundaries
  Combat/      Health/damage, projectiles, hit flash, hit-stop, shard bursts
  Enemies/     EnemyDefinition data, shared AI, models, spawner, training dummy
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
| 1 | Project setup, CI builds (Windows + iOS) | Done |
| 2 | Player movement, isometric camera, touch + keyboard input | Done |
| 3 | Hub greybox (portal, stash, merchant, forge) | Done (props work, interactions show placeholder messages) |
| 4 | Combat: attack, dodge, health, 2 enemy types | Done (in testing) |
| 5 | Inventory: Run Bag + Stash | Not started |
| 6 | First dungeon: modular room kit + seeded layout | Not started |
| 7 | Mining nodes, chests, loot drops with rarity | Not started |
| 8 | Entry cost, extraction point, death rule | Not started |
| 9 | Sell loot, buy upgrade (close the loop) | Not started |
| 10 | Save/load, tuning, device testing | Not started |

### Controls
| | PC | Gamepad | Touch |
|---|---|---|---|
| Move | WASD / arrows | Left stick | Floating joystick (left side) |
| Attack (3-hit combo) | Left click / J (aims at mouse) | X / RT | ATTACK button (auto-aim) |
| Dodge roll (invincible) | Space / Shift / K | B / LB | DODGE button |
| Use | E | A | USE button |
| Zoom | Mouse wheel / +- | | |

### Combat notes
- Enemies glow red while winding up an attack. Hitting them during the windup interrupts it.
- **Slime:** hops toward you and lunges. **Crystal Beetle:** keeps its distance and fires crystal shards you can dodge through.
- The Training Grounds (east of the hub, across the bridge) have dummies and respawning enemies.
- If you get knocked out, you respawn at the hub. Health regenerates when you haven't been hit for 5 seconds.

### Design decisions
- **Death rule:** lose the Run Bag, keep equipped gear, plus a 1–2 slot secure pouch that is never lost.
- **Camera:** fixed 45° yaw, 42° pitch, 30° FOV perspective, scroll zoom on PC.
- **Platforms:** landscape only on iOS (15.0+). Resizable window on PC.

### Known issues / TODO
- Pinch-to-zoom on mobile is not implemented yet.
- Walls that fade when they block the camera are needed for dungeons (milestone 6).
- Script `.meta` files aren't committed yet. Unity generates them on first open, so commit them after that.
