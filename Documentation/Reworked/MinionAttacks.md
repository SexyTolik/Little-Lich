# Minion attack animations

Ghoul now explicitly uses the Brigadier's existing claw effect (`enemy-claw` in `WeaponVfxLibrary`), with the same sprite, tint and relative size. No new artwork was generated. Brigadier's definition and prefab were not edited.

All six minion types use `UnitAttackMotion`, including the visual child for prefabs whose animated sprite is on the physics root. Walking/death Animator bindings remain in place. Ordinary attacks now have preparation, strike and recovery. Melee damage occurs halfway through the strike; bow shots release at the end of preparation. T700 retains its existing charged dash and compact rune, with body anticipation/recovery added.

Configure each unit in `Assets/GameAssets/Reworked/Units` under **Attack animation and timing**. `MeleeEffect` can choose Auto, Slash or Claw; Ghoul is explicitly Claw. Auto preserves Brigadier's existing choice.

| Minion asset | Windup | Strike | Recovery |
|---|---:|---:|---:|
| ZombieData | 0.20 | 0.10 | 0.18 |
| SceletonData | 0.12 | 0.07 | 0.10 |
| GhoulData | 0.12 | 0.08 | 0.10 |
| Boomer | 0.22 | 0.10 | 0.18 |
| CoolerSceleton | 0.22 | 0.10 | 0.16 |
| T700 | existing ChargeSeconds | 0.12 | 0.18 |

Original damage, health, speed, attack interval and summon costs are preserved. The weapon lab's interval verification allows the initial zombie windup to finish before measuring time to the second hit; the interval assertions remain unchanged.

Workflow reference: Unity using-unity / character-motion. Runtime animation reuses the existing unit attack state machine and effect pool. No UI, scene, character atlas or player attack changes.

Validation in Unity Play Mode (2026-11-25): **46 minion checks passed**, covering all six types, visible preparation, hit timing, root stability, return to idle, skeleton archer projectile, actual T700 dash, pause/resume, interruption on death/room reset, and Ghoul's matching claw sprite. **122 weapon regression checks passed**. Existing minion combat/summon stats match pre-change snapshots. Brigadier's definition is byte-identical to its pre-change copy.

Reports: `MinionAttacks/verification.txt`, `MinionAttacks/weapon-regression.txt`. Capture: `MinionAttacks/ghoul-slash.png`. Original player profile restored after checks. Builds were not regenerated.
