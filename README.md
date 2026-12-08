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
| Skills | K | Select | SKILLS tile |
| Full stats | C | | STATS tile |
| Forge rhythm lanes | D F J K / arrows | D-pad / face buttons | tap the lanes |
| Animal ability | Q | RB | ability button (with cooldown dial) |
| Use | E | A | USE button |
| Bag | I / Tab | Y | BAG tile (top right) |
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

### Merchant
- **Selling:** tap any item in your bag, pouch or stash, then choose Sell 1 or Sell all.

### Forge (crafting + rhythm minigame)
- Pick a recipe in one of four tabs: **Weapons** (Wooden → Copper → Iron → Prismatic → Voidsteel), **Armour** (Slime, Miner's, Golem and Crystal sets), **Charms** and **Tools** (Old → Copper → Iron → Gilded → Voidsteel pickaxe). Coins and materials come from the Stash first, then the bag, and are paid up front.
- Then you forge it: notes fall down four lanes and you hit them on the anvil line. **Perfect** is ±60 ms (100%) and **Good** is ±120 ms (60%). Presses with no note nearby cost accuracy, so mashing doesn't work.
- Every chart is generated from a fresh random seed (tempo, rhythm, lanes and chords), so it can't be memorised. Rarer items get more notes (14 → 34), faster scrolling and chords.
- Accuracy sets the **star rating**: 2★ at 45%, 3★ at 65%, 4★ at 82%, 5★ at 95%. Closing the minigame early gives 1★.
- **Reforge** tab: reroll the prefix on equipped gear. Stars are kept.
- Saves from before this update convert each bought upgrade tier into the matching crafted item at 3★.

## Loot & gear (SkyBlock × Terraria)
- **Stats:** Damage, Strength, Crit Chance, Crit Damage, Attack Speed, Health, Defense, Speed, Magic Find, Mining Speed and Mining Fortune. Damage = weapon damage × (1 + Strength/100), and crits deal +(50% + Crit Damage). Defense reduces damage by 100/(100 + Defense).
- **Gear slots:** weapon, helmet, chestplate, boots, 3 charms (accessories) and a pickaxe. Equipped gear is never lost. Base health is 100, fists deal 10 damage, and mining takes 0.6 s / (1 + Mining Speed%) per swing (60% slower without a pickaxe). New characters start with a Wooden Sword and an Old Pickaxe.
- **Star ratings (1–5★):** gear base stats are multiplied by ×0.75 / ×0.88 / ×1.00 / ×1.15 / ×1.30. Crafted gear earns its stars in the Forge minigame. Dropped gear rolls them randomly: 1★ 40%, 2★ 30%, 3★ 18%, 4★ 9%, 5★ 3%. A 5★ drop triggers a PERFECT DROP alert. Stars show on slots, tooltips and the pickup feed.
- **Random prefixes (Terraria-style):** every gear drop rolls a prefix. Weapons can be Broken, Dull, Sharp, Keen, Heavy, Quick, Fierce, Deadly, Legendary or Godly. Armour can be Shoddy, Sturdy, Hearty, Swift, Lucky, Fierce, Pure or Ancient. Charms can be Plain, Lucky, Hasty, Warding, Menacing or Arcane. Prefix bonuses scale with rarity, like SkyBlock reforges. **Reforge** at the Forge to reroll (50 / 120 / 260 / 600 / 1500 coins by rarity).
- **Armour sets:** Slime (Bouncy), Miner's (Deep Delver), Golem (Stoneskin) and Crystal (Prismatic). The full set gives a bonus.
- **Drops:** each enemy has its own gear drops at about 0.2–1.5% each. Chests have better odds, and the Gemheart Golem drops the best gear. Voidreaver and Void Talisman drop only on Hard and Nightmare.
- **RARE DROP!** alerts appear for anything under 5% (CRAZY RARE for Epic, INSANE for Legendary) and show your Magic Find bonus. Magic Find boosts every roll under 20%.
- **Tooltips** show stars, base stats (after stars) plus the prefix bonus, the set bonus or ability, and a "RARE SWORD" style footer. On PC they also pop up when you hover a slot.
- **Training Grounds** enemies give XP and exactly 1 coin each, but never drop items. A Normal run is free when you can't afford the entry cost, so you can't get stuck broke.

## Phase 2/3 (in progress)

### Skills
Skills cap at **level 50**. XP to the next level is 60 + 45 × level^1.75.

| Skill | Train by | Per level | Unlocks |
|---|---|---|---|
| Combat | Defeating enemies | +2% damage, +0.3% crit | |
| Mining | Breaking deposits | 1% faster mining (max 50%), +4% chance of extra ore | Iron at 3, Gold at 8, Glacite at 14, Aurora at 20 |
| Treasure Hunting | Opening chests | +4% coins, +2.5% rare-drop chance (in dungeons) | |
| Dungeoneering | Clearing rooms and extracting | +1.5% XP in all skills, +2% extraction coins | Hard at 5, Frozen Depths at 8, Nightmare at 12, +1 max Heat every 4 levels |

### Run setup (before each dungeon)
- **Focus:** Balanced, Combat (more enemies, few deposits), Mining (4–5 deposits per room, iron and gold show up earlier, fewer enemies) or Treasure (chests in most rooms plus a guarded 3-chest vault). The focused skill gets +50% XP.
- **Difficulty:**
  - **Normal:** 15 coins.
  - **Hard:** 40 coins. Enemies have ×1.6 HP and deal ×1.4 damage, plus one extra per room. +30% drops, ×1.8 coins, ×1.6 XP, and Void Essence drops.
  - **Nightmare:** 90 coins. Enemies have ×2.4 HP and deal ×1.9 damage, plus two extra per room. +70% drops, ×3 coins, ×2.4 XP, and Abyssal Core drops.

### Enemies
Slime, Cave Bat (fast swooper), Glowcap (3-spore volley), Crystal Beetle (sniper) and Stone Golem (slow and tanky, from depth 2).
- **Elite: Gemheart Golem.** It can guard the Crystal Heart (10% / 20% / 35% chance by difficulty). It never staggers, alternates a telegraphed red ground slam with a 5-shard volley, and has a boss health bar. It always drops a Gemheart, and has a 15% base chance to drop **Heartsplitter** (legendary: 52 damage, +20% crit, and the third combo hit releases a crystal shockwave).

### Frozen Depths (second dungeon)
Pick the dungeon at the top of the run setup screen. The Frozen Depths unlock at **Dungeoneering 8**. Rooms are 8–11 icy caves with blue fog, and ×2.2 coins and ×2 XP on top of difficulty and Heat.
- **Enemies:** Frost Slime, Ice Bat, Snow Wolf (fast lunges), Frost Sprite (3-icicle volleys) and Ice Golem (heavy). **Elite: Glacier Titan**: 2,600 HP, a 7-icicle volley and a wide slam. It always drops a Frozen Heart, and can drop Titan's Maul, the Frozen Heart Amulet, Glacier Titan armour or a Titan Egg.
- **Ores:** Iron, **Glacite** (Mining 14), **Aurora Veins** (Mining 20) and Ice Clusters.
- **Gear:** Frostguard, Wolfpelt, Aurora and Glacier Titan sets. Weapons are Icicle Dagger, Wolfclaw, Frostbite Saber, Glacial Greataxe, Titan's Maul and Aurora Blade. There are also new charms and the Glacite and Aurora pickaxes.
- **Frostbite** (new weapon ability): melee hits slow enemies by 40% for 2 seconds.

### Drops, stacks and the Apex
- Item stacks hold **1,000**.
- Dungeons drop far fewer items: non-guaranteed material drops from enemies and chests are ×0.35, and gear/egg drops are ×0.6. Guaranteed drops and ore nodes are unaffected.
- **Frozen Depths is exceptionally hard:** enemies have ×3.5 health and ×2.5 damage (on top of difficulty and Heat), but give ×3 coins and XP.
- **The Apex** is the Frozen Depths on **Nightmare at Heat 10**. Enemies get another ×4 health and ×3 damage, so it's built to be close to impossible even in the best gear. Every kill there drops an **Apex Core** (worth 5,000 coins) and 2,500–5,000 coins before multipliers. Kills also have a 2% chance each for **Absolute Zero** (150 damage greatsword) and the **Apex Crown** (charm). Extracting pays ×5 run coins.

### Collections & Bestiary (B)
- **Collections:** every material you pick up counts. Each material has 5 tiers (rarer materials need fewer). Every tier gives a permanent stat bonus tied to that material (copper gives Mining Speed, iron gives Defense, gold gives Magic Find...) plus coins.
- Rare Forge recipes need collection **I** of their first material. Epic and Legendary recipes need **II**.
- **Bestiary:** dungeon kills per enemy. Tiers are 10/50/200/1000/5000 kills (elites 1/5/20/60/150), and each tier gives +1 Strength and +3 Health. Tier I reveals the enemy's full drop table with exact chances.

### Pets (P)
Rare **pet eggs** drop from enemies, ores, chests, Heat 5+ runs, the Glacier Titan and Gold scratch cards. Hatch them in the Pets menu and equip one. It follows you, earns 50% of all the skill XP you gain, and gives stats that grow up to level 50. A duplicate egg feeds the pet you already have.

| Pet | Egg from | Bonus |
|---|---|---|
| Slimey | Slimes, Frost Slimes | Health, Defense |
| Flapjack | Bats | Speed, Attack Speed |
| Pebble | Ores (Crystal, Glacite, Aurora), Ice Golems | Mining Speed, Fortune |
| Goldie | Ornate chests, Gold scratch cards | Magic Find, Crit Chance |
| Frostpaw | Frozen Depths chests | Crit Damage, Speed |
| Cinders | Heat 5+ runs | Strength, Crit Damage |
| Tiny Titan | Glacier Titan | Defense, Health, Strength |

### Arcade (hub, south-east)
- **Gem Clicker:** click the gem for chips. Buy producers (Miner Mole up to Void Engine), Golden Touch (×2 clicks) and Overclock (×1.5 everything). Producers keep running while the Arcade is closed, and run at half speed for up to 8 hours while the game is closed.
- **Scratch-offs:** Bronze (250), Silver (10K) and Gold (400K) cards. Scratch the 3×3 grid, and three matching symbols pay ×2 to ×100. Three eggs on a Gold card win a Golden Egg.
- **Exchange:** 2,000 chips = 1 coin, or keep chips for upgrades and cards.
- **Rebirth:** after 10M chips earned in one life, reset the Arcade for Prestige Shards (+10% production each, forever).

### Heat (risk vs reward)
An extra dial on the run setup screen, on top of difficulty. Each Heat level adds one **random curse** and boosts rewards: loot ×(1 + 0.12/level), rare chance ×(1 + 0.15/level), coins ×(1 + 0.15/level), XP ×(1 + 0.1/level). It also adds 8 coins per level to the entry cost. Max Heat is 1, plus 1 every 4 Dungeoneering levels (Heat 10 at level 36). You see the curses before you enter, and can reroll them for 10 coins per Heat level. Raising Heat keeps the curses you already have and adds one.
- **Curses:** Swarming (+1 enemy per room), Brutal (+20% enemy damage), Thick-skinned (+25% enemy health), Fragile (-15% max health), Weakened (-10% damage), Frenzied (enemies 25% faster), Sluggish (-12% move speed), Clumsy (+60% dodge cooldown), Withering (no regen), Elite Surge (+30% elite chance), Volatile (enemies explode after dying), Darkness (thick fog) and Bloodthirst (enemies heal when they hit you). The first five can stack up to 3 times.
- **Heat drops:** Heat 1+ adds Cinder Shards plus Cinder armour, Ember Fang and Ember Heart. Heat 5+ adds Infernal Embers and Cinderblade. Heat 8+ adds Hellstone, Hellfire Edge and Hellfire Sigil. Infernal gear is crafted from these.
- Your best extracted Heat is saved.

### Item list (105 items)
- **Weapons (28):** crafted and dropped, including daggers, greatswords, rapiers, axes, spears, gauntlets and scythes. New weapon abilities: **Lifesteal** (heal 6% of melee damage), **Burn** (fire damage over time) and **Execute** (+75% damage to enemies under 30% health), alongside Heartsplitter's Shockwave.
- **Armour sets (11):** Slime, Miner's, Golem, Crystal, Bat Leather, Glowcap, Carapace, Gilded, Cinder, Voidwalker and Infernal. Each has a full-set bonus.
- **Charms (20)**, **pickaxes (7)** and **materials (17)**, including Beetle Carapace and the Heat materials.
- Every enemy has extra gear drops. Chests and Hard/Nightmare runs have new loot too (Voidwalker armour, Abyssal Reaper, Abyssal Eye).

### Stats screen (C)
Every stat with an icon and where it comes from: base, gear, prefixes, set, skills and animal. It also shows average hit, crit hit, estimated DPS, damage reduction, effective health, swing and mining times, loot range, rare and coin multipliers, every skill's perks, the animal's multipliers, worn gear with stars, and the current run's modifiers.

### Polish
- Synthesised sound effects (no audio files): swings, hits, crits, hurt, enemy deaths, pickups, coins, rare drops, level ups, mining, chests, abilities, explosions, portals, extraction, UI clicks and open/close, and the forge notes. No music yet.
- UI: rounded panels with soft shadows, a header icon on every window, procedural icons for stats, skills and menus, buttons that react to hover and press, windows that pop in, an icon pickup feed, a player plate with an animal badge and a heart that beats faster at low health, and icon menu tiles (Bag / Skills / Stats).
- Feel: the camera looks slightly ahead of where you're moving, and enemies pop in when they spawn.

### Design decisions
- **Death rule:** lose the Run Bag, keep equipped gear, plus a 1–2 slot secure pouch that is never lost.
- **Camera:** fixed 45° yaw, 42° pitch, 30° FOV perspective, scroll zoom on PC.
- **Platforms:** landscape only on iOS (15.0+). Resizable window on PC.

### Known issues / TODO
- Pinch-to-zoom on mobile is not implemented yet.
- Script `.meta` files aren't committed yet. Unity generates them on first open, so commit them after that.
