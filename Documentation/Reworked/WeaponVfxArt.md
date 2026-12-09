# Weapon attack VFX

Current visual revision (2026-12-02): all 17 weapon/enemy attack sprites now follow the accepted room art style. Active PNGs are in `Assets/GameAssets/Reworked/GFX/Sprites/VFX/Weapons` and `Assets/GameAssets/Reworked/GFX/Sprites/VFX/Enemies`. See [Style-v2/README.md](VFX/Style-v2/README.md) for the updated gallery, exact imagegen prompt and Edit Mode verification. The sections below document the original 2026-11-25 generation and checks; those gameplay checks were not rerun for the style revision.

13 transparent pixel sprites generated with the built-in image generation tool (no CLI/API fallback). Originals copied into `Assets/GameAssets/Reworked/Presentation/VFX/Sprites`.

Visual configuration: `Assets/GameAssets/Reworked/Presentation/Resources/WeaponVfxLibrary.asset`. Entries provide sprite, cosmetic world size and burst lifetime. Mine gameplay lifetime remains the attack's Duration; collision radius, damage, costs, cooldowns and speed are unchanged.

Palette follows the existing game: dark violet outlines, pale cores, amethyst curses/obsidian, emerald poison/healing and amber golden magic. Point filtering, no mipmaps, uncompressed64px (rune128px).

## Integration and editing

- Projectile art is selected through `WeaponVfxLibrary` by attack kind. The three legacy staffs use the spectral orb; their old animator cannot overwrite it.
- Melee uses a short directional crescent, lightning uses a colored jagged beam with a pale core, Annihilate has a larger impact, Arthur retains its actual sword with a trail, Stone Sword adds cracked ground, and Cursed Ball uses violet explosion particles.
- `WorldSize` controls projectile/ground-spike size. Melee, crater and mine size follow gameplay Range/Radius. `Lifetime` controls transient slash/impact/shockwave/healing bursts. Mine lifetime remains `RuneConversion.Duration`.
- Short bursts reuse a bounded pool (64 active maximum); room cleanup clears both active effects and cached objects. Existing shared feedback particles remain shared. Existing projectile/line lifecycles are retained.
- Room cleanup now stops active damage-number and crumble tweens before removing their targets, avoiding callbacks into destroyed objects.
- No balance assets, UI layouts, weapon item icons, portal art or save data are intentionally changed.

Workflow references read: Unity `using-unity`, `craft-game-floors` and its `vfx.md`, `unity-cli`, and local `game-object-pool` skill. The project uses Built-in rendering, so no URP renderer changes were made. API references: [Unity 6000.3 ObjectPool](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Pool.ObjectPool_1.html), [TextureImporter](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporter.html).

## Exact prompts (built-in image generation)

Validation in Unity Play Mode (2026-11-25): **122 combat checks passed**, plus **58 VFX checks passed** across all 15 weapons, imported art, mine trigger radius, pause, object reuse and room cleanup. Reports and gameplay captures are in `Documentation/Reworked/VFX`. Visual gallery: `VFX/sprite-gallery.png`. Original profile restored after verification. Web/PC builds were not regenerated for this art update.

### SpectralOrb

Production game asset for Little Lich dark fantasy pixel art action game with tiny 16-32px characters. Single sprite centered, fills 80% of square canvas. Deliberately coarse 48x48 pixel grid appearance, crisp square pixel clusters, limited 8-color palette, no antialiasing, no smooth gradients, no blurry bloom. Transparent background, no shadow plane, no text, no labels, no frame, no sprite sheet. One isolated projectile sprite, a teal spectral skull orb with pale mint core, purple dark outline and a short flickering tail trailing LEFT; projectile flies RIGHT.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/SpectralOrb.png`

### PoisonOrb

Production game asset for Little Lich dark fantasy pixel art action game with tiny 16-32px characters. Single sprite centered, fills 80% of square canvas. Deliberately coarse 48x48 pixel grid appearance, crisp square pixel clusters, limited 8-color palette, no antialiasing, no smooth gradients, no blurry bloom. Transparent background, no shadow plane, no text, no labels, no frame, no sprite sheet. One isolated projectile sprite, a toxic emerald green orb containing a simple ominous skull face, lime bright core, dark violet outline, short bubbling tail trailing LEFT; flies RIGHT.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/PoisonOrb.png`

### CursedOrb

Production game asset for Little Lich dark fantasy pixel art action game with tiny 16-32px characters. Single sprite centered, fills 80% of square canvas. Deliberately coarse 48x48 pixel grid appearance, crisp square pixel clusters, limited 8-color palette, no antialiasing, no smooth gradients, no blurry bloom. Transparent background, no shadow plane, no text, no labels, no frame, no sprite sheet. One isolated projectile sprite, an ominous violet cursed skull orb, ivory lilac face and amethyst flames with short tail trailing LEFT; flies RIGHT.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/CursedOrb.png`

### Slash

Single centered transparent-background game sprite for a dark fantasy pixel art action game. Coarse 48x48 pixel-grid appearance, crisp square clusters, limited 8-color palette, deep plum outline, no smooth gradients or blurry glow, no text, no frame, no sprite sheet. Subject fills 80% of square image. A sweeping weapon slash crescent arc opening LEFT with sharp outer edge on RIGHT; ivory silver core, lavender edge, a few detached spark shards. No weapon.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/Slash.png`

### GoldenBird

Single centered transparent-background game sprite for a dark fantasy pixel art action game. Coarse 48x48 pixel-grid appearance, crisp square clusters, limited 8-color palette, deep plum outline, no smooth gradients or blurry glow, no text, no frame, no sprite sheet. Subject fills 80% of square image. A tiny golden spectral raven in side view flying RIGHT, angular spread wing, amber silhouette, pale yellow core, short gold trail to LEFT.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/GoldenBird.png`

### Scarab

Single centered transparent-background game sprite for a dark fantasy pixel art action game. Coarse 48x48 pixel-grid appearance, crisp square clusters, limited 8-color palette, deep plum outline, no smooth gradients or blurry glow, no text, no frame, no sprite sheet. Subject fills 80% of square image. A jade and gold scarab beetle in top view pointing RIGHT, six little legs, emerald carapace, gold markings.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/Scarab.png`

### ObsidianBolt

Single centered transparent-background game sprite for a dark fantasy pixel art action game. Coarse 48x48 pixel-grid appearance, crisp square clusters, limited 8-color palette, deep plum outline, no smooth gradients or blurry glow, no text, no frame, no sprite sheet. Subject fills 80% of square image. A jagged obsidian crystal spearhead pointing RIGHT, sharp black-purple shard, amethyst facets and bright lilac cracks, short violet energy tail to LEFT.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/ObsidianBolt.png`

### ObsidianSpike

Production game asset for Little Lich dark fantasy pixel art action game with tiny 16-32px characters. Single sprite centered, fills 80% of square canvas. Deliberately coarse 48x48 pixel grid appearance, crisp square pixel clusters, limited 8-color palette, no antialiasing, no smooth gradients, no blurry bloom. Transparent background, no shadow plane, no text, no labels, no frame, no sprite sheet. One isolated ground attack sprite: cluster of three jagged obsidian crystal spikes erupting UP from a small cracked dark base, violet facets, lilac edge highlights, tallest central shard.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/ObsidianSpike.png`

### MetalPipe

Production game asset for Little Lich dark fantasy pixel art action game with tiny 16-32px characters. Single sprite centered, fills 80% of square canvas. Deliberately coarse 48x48 pixel grid appearance, crisp square pixel clusters, limited 8-color palette, no antialiasing, no smooth gradients, no blurry bloom. Transparent background, no shadow plane, no text, no labels, no frame, no sprite sheet. One isolated weapon projectile sprite: battered iron pipe lying HORIZONTAL, socket opening on RIGHT, steel blue highlights, dark outline and small copper rust patches. No trail.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/MetalPipe.png`

### ConversionRune

Production game asset for Little Lich dark fantasy pixel art action game with tiny 16-32px characters. Single sprite centered, fills 80% of square canvas. Deliberately coarse 48x48 pixel grid appearance, crisp square pixel clusters, limited 8-color palette, no antialiasing, no smooth gradients, no blurry bloom. Transparent background, no shadow plane, no text, no labels, no frame, no sprite sheet. One isolated magical ground sigil sprite: flat circular necromancer seal, intricate angular violet runes around a central skull and four diamond points, vivid lilac and pale ivory engraved lines, hollow transparent center and gaps; viewed directly from above.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/ConversionRune.png`

### Impact

Production game asset for Little Lich dark fantasy pixel art action game with tiny 16-32px characters. Single sprite centered, fills 80% of square canvas. Deliberately coarse 48x48 pixel grid appearance, crisp square pixel clusters, limited 8-color palette, no antialiasing, no smooth gradients, no blurry bloom. Transparent background, no shadow plane, no text, no labels, no frame, no sprite sheet. One isolated hit effect sprite: compact asymmetric starburst of ivory sparks with lavender edges and dark purple outline, a few chunky detached shards, strong readable silhouette, no circle.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/Impact.png`

### Shockwave

Production game asset for Little Lich dark fantasy pixel art action game with tiny 16-32px characters. Single sprite centered, fills 80% of square canvas. Deliberately coarse 48x48 pixel grid appearance, crisp square pixel clusters, limited 8-color palette, no antialiasing, no smooth gradients, no blurry bloom. Transparent background, no shadow plane, no text, no labels, no frame, no sprite sheet. One isolated ground impact VFX sprite: broken oval ring of angular cracked grey slate fragments, small pale lavender magic fissures, hollow transparent center; top down perspective. No landscape.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/Shockwave.png`

### Healing

Production game asset for Little Lich dark fantasy pixel art action game with tiny 16-32px characters. Single sprite centered, fills 80% of square canvas. Deliberately coarse 48x48 pixel grid appearance, crisp square pixel clusters, limited 8-color palette, no antialiasing, no smooth gradients, no blurry bloom. Transparent background, no shadow plane, no text, no labels, no frame, no sprite sheet. One isolated healing VFX sprite: small mint green spectral flame shaped like two curling leaves around one pale luminous diamond, a few upward square sparkles, dark teal outline. No circle.

Saved: `Assets/GameAssets/Reworked/Presentation/VFX/Sprites/Healing.png`
