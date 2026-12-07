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
  Dungeon/     Dungeon definitions, seeded layout generator, modular room builder, run tracking
  Mining/      Ore deposits, pickaxe mining, treasure chests
  Items/       Item definitions, inventories (Run Bag / Pouch / Stash), loot tables, pickups, icons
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
| 4 | Combat: attack, dodge, health, 2 enemy types | Done |
| 5 | Inventory: Run Bag + Stash | Done |
| 6 | First dungeon: modular room kit + seeded layout | Done |
| 7 | Mining nodes, chests, loot drops with rarity | Done |
| 8 | Entry cost, extraction point, death rule | Done |
| 9 | Sell loot, buy upgrade (close the loop) | Done (in testing) |
| 10 | Save/load, tuning, device testing | Done (in testing) |

### Controls
| | PC | Gamepad | Touch |
|---|---|---|---|
| Move | WASD / arrows | Left stick | Floating joystick (left side) |
| Attack (3-hit combo) | Left click / J (aims at mouse) | X / RT | ATTACK button (auto-aim) |
| Dodge roll (invincible) | Space / Shift / K | B / LB | DODGE button |
| Use | E | A | USE button |
| Bag | I / Tab | Y | BAG button (top right) |
| Zoom | Mouse wheel / +- | | |

### Combat notes
- Enemies glow red while winding up an attack. Hitting them during the windup interrupts it.
- **Slime:** hops toward you and lunges. **Crystal Beetle:** keeps its distance and fires crystal shards you can dodge through.
- The Training Grounds (east of the hub, across the bridge) have dummies and respawning enemies.
- If you get knocked out, you respawn at the hub. Health regenerates when you haven't been hit for 5 seconds.

### Inventory
- **Run Bag (12 slots):** what you're carrying. In a dungeon it's lost if you're knocked out before extracting.
- **Secure Pouch (2 slots):** never lost.
- **Stash (40 slots):** at the hub chest. Tap an item to move it between bag and stash, or use Deposit All.
- Loot flies to you automatically when you walk near it. Rare and better items have a coloured light beam.
- Items so far: Slime Gel, Slime Core, Crystal Shard, Prismatic Shard, Copper Ore, Iron Ore, Gold Nugget. They'll be crafting materials in Phase 2.

### Dungeons
- **Crystal Mines:** enter through the hub portal. Each run generates 7–9 rooms from a random seed, including branches, a couple of loops, and the deepest room as the Crystal Heart.
- **Room kit:** every room has the same 14 m footprint on an 18 m grid, joined by short corridors. Combat rooms, crystal rooms and the end room have different props and enemy counts. Enemy count scales with depth.
- **Camera-friendly walls:** north and east walls are full height, while south and west walls are cut to knee height, so walls never hide the player.
- **Minimap** (top right) shows explored rooms and the doors leading to unexplored ones.
- **Entry:** costs 15 coins. You start with 50.
- **Extraction:** clear the Crystal Heart to open a golden extraction portal. Step through it to keep everything.
- **Leaving early:** the start portal still works, but every Run Bag stack is cut in half (single items are lost), along with half the coins you found.
- **Knocked out:** you lose your whole Run Bag and the coins you found. The Secure Pouch is always kept.
- Coins found in a run show as **+X** next to your coins until you extract. Items already in your bag when you enter are at risk too.

### Mining & chests
- Press **Use** next to a deposit and the player swings a pickaxe until it breaks. Moving, attacking, dodging or getting hit stops mining.
- **Copper Deposit** (3 hits): copper ore. **Iron Deposit** (4 hits, depth 2+): iron ore. **Gold Vein** (5 hits, depth 3+, rare): gold nuggets. **Crystal Cluster** (3 hits, mostly in crystal rooms): crystal shards, with a chance of prismatic.
- **Chests:** wooden chests appear in about a third of rooms. The Crystal Heart always has an ornate chest with guaranteed rare loot.

### Merchant & upgrades
- **Selling:** tap any item in your bag, pouch or stash, then choose Sell 1 or Sell all.
- **Upgrades:** permanent tiers bought with coins plus materials. Materials come from the Stash first, then the bag.

| Track | Tier 1 | Tier 2 | Tier 3 |
|---|---|---|---|
| Sword (damage 12) | Copper Sword: 17 dmg, 40c + 8 copper ore | Iron Sword: 24 dmg, 120c + 8 iron ore + 3 crystal shards | Prismatic Blade: 34 dmg, 300c + 6 iron + 4 gold + 2 prismatic |
| Pickaxe (0.55 s/swing) | Copper: 0.45 s, 30c + 6 copper ore | Iron: 0.36 s, 100c + 6 iron + 4 crystal shards | Gilded: 0.28 s, 250c + 3 gold + 1 prismatic |
| Armour (100 HP) | Slime-Leather Vest: 130 HP, 40c + 10 slime gel | Crystal-Studded Vest: 165 HP, 120c + 2 slime cores + 6 crystal shards | Iron Plate: 210 HP, 260c + 10 iron + 3 slime cores |

### Saving
- Coins, stash, bag, pouch and upgrade tiers save automatically about a second after any change, and when the app is paused or closed.
- Save file: `save.json` in Unity's persistent data folder (Windows: `%USERPROFILE%\AppData\LocalLow\chucklefart34\Dungeon Skills`).
- Closing the game mid-dungeon counts as leaving early on the next launch.

### Design decisions
- **Death rule:** lose the Run Bag, keep equipped gear, plus a 1–2 slot secure pouch that is never lost.
- **Camera:** fixed 45° yaw, 42° pitch, 30° FOV perspective, scroll zoom on PC.
- **Platforms:** landscape only on iOS (15.0+). Resizable window on PC.

### Known issues / TODO
- Pinch-to-zoom on mobile is not implemented yet.
- Script `.meta` files aren't committed yet. Unity generates them on first open, so commit them after that.
