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
  Progression/ Skills (XP curve, perks, unlocks), run XP context
  Items/       Item definitions, inventories (Run Bag / Pouch / Stash), loot tables, pickups, icons
  Player/      Movement, procedural avatar, interaction
  CameraRig/   Isometric follow camera
  Input/       GameInput: keyboard, gamepad and touch -> game intents
  UI/          HUD, virtual joystick, safe area
  Editor/      Project setup (URP, materials, scene) + CI build entry points
```

### Font
The UI uses **Fredoka** (SemiBold instance), licensed under the SIL Open Font License. See `Assets/Resources/Fonts/GameFont-OFL.txt`.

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
| Dodge roll (invincible) | Space / Shift | B / LB | DODGE button |
| Skills | K | Select | SKILLS button |
| Animal ability | Q | RB | ability button (with cooldown dial) |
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

## Animals
You pick an animal on first launch and can switch any time at the **Animal Den** in the hub (south-west). Skills, gear and items stay with you.

| Animal | Playstyle | Strengths / weaknesses | Ability (Q / RB / touch) |
|---|---|---|---|
| Rabbit | Brawler (Combat +25% XP) | +20% move speed, +15% damage, +20% attack speed, shorter dodge cooldown; −10% health | **Pounce:** leap onto the nearest enemy and slam for double damage (6 s) |
| Turtle | Tank miner (Mining +25% XP) | +60% health, −25% damage taken, +35% mining speed; −18% move speed | **Shell Up:** 2.5 s immune, heal 20%, knock enemies away (12 s) |
| Pelican | Treasure hunter (Treasure Hunting +25% XP) | 3× loot pickup range, +35% rare drops, +30% coins; −10% damage | **Gulp:** pull in all loot within 15 m and get a speed burst (14 s) |
| Chicken | Ranged skirmisher (Dungeoneering +25% XP) | Throws eggs (third throw is a spread of three), +10% speed, quick dodge; −20% health, −15% damage | **Egg Bomb:** lob a giant egg for triple damage in a wide area (7 s) |

## Loot & gear (SkyBlock × Terraria)
- **Stats:** Damage, Strength, Crit Chance, Crit Damage, Attack Speed, Health, Defense, Speed, Magic Find, Mining Speed and Mining Fortune. Damage = weapon damage × (1 + Strength/100), and crits deal +(50% + Crit Damage). Defense reduces damage by 100/(100 + Defense).
- **Gear slots:** weapon, helmet, chestplate, boots and 3 charms (accessories). Equipped gear is never lost.
- **Random prefixes (Terraria-style):** every gear drop rolls a prefix. Weapons can be Broken, Dull, Sharp, Keen, Heavy, Quick, Fierce, Deadly, Legendary or Godly. Armour can be Shoddy, Sturdy, Hearty, Swift, Lucky, Fierce, Pure or Ancient. Charms can be Plain, Lucky, Hasty, Warding, Menacing or Arcane. Prefix bonuses scale with rarity, like SkyBlock reforges. **Reforge** at the Forge to reroll (50 / 120 / 260 / 600 / 1500 coins by rarity).
- **Armour sets:** Slime (Bouncy), Miner's (Deep Delver), Golem (Stoneskin) and Crystal (Prismatic). The full set gives a bonus.
- **Drops:** each enemy has its own gear drops at about 0.2–1.5% each. Chests have better odds, and the Gemheart Golem drops the best gear. Voidreaver and Void Talisman drop only on Hard and Nightmare.
- **RARE DROP!** alerts appear for anything under 5% (CRAZY RARE for Epic, INSANE for Legendary) and show your Magic Find bonus. Magic Find boosts every roll under 20%.
- **Tooltips** show base stats plus the prefix bonus, the set bonus or ability, and a "RARE SWORD" style footer.

## Phase 2/3 (in progress)

### Skills
| Skill | Train by | Per level | Unlocks |
|---|---|---|---|
| Combat | Defeating enemies | +3% damage, +0.5% crit | |
| Mining | Breaking deposits | 2% faster mining, +6% chance of extra ore | Iron at 2, Gold at 5 |
| Treasure Hunting | Opening chests | +6% coins, +4% rare-drop chance (in dungeons) | |
| Dungeoneering | Clearing rooms and extracting | +2% XP in all skills, +3% extraction coins | Hard at 3, Nightmare at 6 |

### Run setup (before each dungeon)
- **Focus:** Balanced, Combat (more enemies, few deposits), Mining (4–5 deposits per room, iron and gold show up earlier, fewer enemies) or Treasure (chests in most rooms plus a guarded 3-chest vault). The focused skill gets +50% XP.
- **Difficulty:**
  - **Normal:** 15 coins.
  - **Hard:** 40 coins. Enemies have ×1.6 HP and deal ×1.4 damage, plus one extra per room. +30% drops, ×1.8 coins, ×1.6 XP, and Void Essence drops.
  - **Nightmare:** 90 coins. Enemies have ×2.4 HP and deal ×1.9 damage, plus two extra per room. +70% drops, ×3 coins, ×2.4 XP, and Abyssal Core drops.

### Enemies
Slime, Cave Bat (fast swooper), Glowcap (3-spore volley), Crystal Beetle (sniper) and Stone Golem (slow and tanky, from depth 2).
- **Elite: Gemheart Golem.** It can guard the Crystal Heart (10% / 20% / 35% chance by difficulty). It never staggers, alternates a telegraphed red ground slam with a 5-shard volley, and has a boss health bar. It always drops a Gemheart, and has a 15% base chance to drop **Heartsplitter** (legendary: 52 damage, +20% crit, and the third combo hit releases a crystal shockwave).

### Forge vs Merchant
The **Forge** (west of the hub) now handles gear upgrades. Each track has 4–5 tiers, and the top tiers need Void Essence, Abyssal Cores and the Gemheart. The **Merchant** only buys loot. Weapons such as Heartsplitter are equipped from the bag. Equipped gear is never lost.

### Design decisions
- **Death rule:** lose the Run Bag, keep equipped gear, plus a 1–2 slot secure pouch that is never lost.
- **Camera:** fixed 45° yaw, 42° pitch, 30° FOV perspective, scroll zoom on PC.
- **Platforms:** landscape only on iOS (15.0+). Resizable window on PC.

### Known issues / TODO
- Pinch-to-zoom on mobile is not implemented yet.
- Script `.meta` files aren't committed yet. Unity generates them on first open, so commit them after that.
