# Enemy attacks

New artwork generated with the built-in image generation tool, copied into `Assets/GameAssets/Reworked/Presentation/VFX/Enemies`. Exact final prompts below. The first character-like charge variant was discarded.

Enemy animations layer procedural windup, strike and recovery over existing idle/walk sprites. No character atlas, walking/death animation or UI prefab is regenerated.

Melee damage is applied halfway through `AttackStrike`, after `AttackWindup`. The attack direction is fixed during windup. A visual child is created for sprites originally rendered on the collider root; their existing Animator continues driving the source sprite (including death), while only the child moves/leans. Pause retains the exact current body/weapon pose.

| Enemy | Windup | Strike | Recovery |
|---|---:|---:|---:|
| Villager | 0.24 | 0.10 | 0.22 |
| Miner | 0.32 | 0.12 | 0.25 |
| Knight | 0.42 | 0.14 | 0.28 |
| Brigadier | 0.36 | 0.12 | 0.26 |
| Archer | 0.22 | 0.10 | 0.20 |
| Elite Archer | 0.30 | 0.12 | 0.24 |
| Blue Mage | 0.35 | 0.12 | 0.25 |
| Red Mage | existing ChargeSeconds | 0.12 | 0.30 |

Timing and motion are editable on each `UnitDefinition` under **Attack animation and timing** in `Assets/GameAssets/Reworked/Units`. Special charge duration stays in `ChargeSeconds`. `AttackDelay` continues to control attack cadence; Range/Damage/health/speed are preserved. New melee hits lock direction at windup, recheck range/facing/cover at the strike, and can be dodged. Minion ordinary attack timing is retained.

Ranged enemies prepare a shot; Blue Mage builds a small fireball and interrupts casting to retreat when threatened. Red Mage retains minion-first chain targeting, with a compact glyph and warm lightning/impact flashes. T700 retains its normalized compact rune marker.

Enemy effect sprites/sizes are entries `enemy-fireball`, `enemy-arrow`, `enemy-claw`, `enemy-charge` in `Presentation/Resources/WeaponVfxLibrary.asset`. Existing burst pool and room ownership are reused.

## Verification

Unity Play Mode, 2026-11-25: **83 enemy checks passed**, covering all eight enemy types, anticipation/strike/recovery poses, one hit per swing, collision-root stability, dodge by distance/facing/cover, pause/resume, interruption on death/disable/room reset, projectile art/counts, elite +/-45-degree volley, blue-mage retreat, minion-first diminishing chain lightning, and compact red-mage/T700 charge markers. **122 weapon/minion regression checks passed**. Existing serialized enemy combat stats match their pre-change snapshots.

Reports: `EnemyAttacks/verification.txt`, `EnemyAttacks/weapon-regression.txt`. Gameplay captures: `EnemyAttacks/knight-windup.png`, `knight-strike.png`, `archer-volley.png`, `blue-mage-fireball.png`, `red-mage-charge.png`. Original player profile restored after checks. Web/PC builds were not regenerated.

Workflow references read: Unity `using-unity`, `craft-game-floors` (`vfx.md`, `character-motion.md`), `unity-cli`, local `game-state`. APIs consulted: [Transform.localPosition](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Transform-localPosition.html), [Time.time](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Time-time.html). Rendering remains Built-in.

## Exact prompts (built-in mode)

### EnemyFireball

Single transparent-background production sprite for Little Lich, dark fantasy 2D pixel art with tiny 16-32 pixel characters. Coarse 48-pixel grid appearance, sharp square pixel clusters, limited palette, deep plum outline, no blur, no smooth gradients, no text, no frame, no sprite sheet. Centered subject fills 80% of image. A blazing fireball projectile flying RIGHT: bright cream-hot angular core, orange and crimson flames trailing LEFT, a few chunky amber sparks. No skull, no character.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Enemies/EnemyFireball.png`

### EnemyArrow

Single transparent-background production sprite for Little Lich, dark fantasy 2D pixel art with tiny 16-32 pixel characters. Coarse 48-pixel grid appearance, sharp square pixel clusters, limited palette, deep plum outline, no blur, no smooth gradients, no text, no frame, no sprite sheet. Centered subject fills 80% of image. A horizontal medieval arrow projectile pointing RIGHT: sharp silver triangular broadhead on RIGHT, brown wooden shaft and pale feather fletching on LEFT, thin amber motion streak trailing LEFT. Strong silhouette readable at tiny size.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Enemies/EnemyArrow.png`

### EnemyClaw

Single transparent-background production sprite for Little Lich, dark fantasy 2D pixel art with tiny 16-32 pixel characters. Coarse 48-pixel grid appearance, sharp square pixel clusters, limited palette, deep plum outline, no blur, no smooth gradients, no text, no frame, no sprite sheet. Centered subject fills 80% of image. A close combat claw swipe effect: THREE parallel curved diagonal slashes, warm ivory sharp cores, crimson-orange edges, a few detached red sparks, deep violet outline. No hand or creature. Slashes curve toward RIGHT.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Enemies/EnemyClaw.png`

### EnemyCharge

Exactly ONE isolated pixel-art LIGHTNING BOLT ICON, centered on transparent background. A simple large ivory zigzag bolt with a narrow red and amber outline and three tiny square sparks. The entire image is ONLY a bolt symbol. No people, no mage, no lich, no skeleton, no skull, no hands, no staff, no crown, no scenery, no text, no frame, no circle. Looks like a crisp hand-drawn 24x32 pixel game VFX glyph, square pixel clusters, 5 flat colors, absolutely no glow blur. Single symbol fills 75% of square canvas.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Enemies/EnemyCharge.png`
