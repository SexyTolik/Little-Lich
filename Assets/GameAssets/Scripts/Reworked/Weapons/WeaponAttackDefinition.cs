using UnityEngine;

namespace LittleLich.Reworked
{
    public enum WeaponAttackKind
    {
        Strike, Sweep, LifeStealThrust, Lightning, ChainLightning, Annihilate,
        ConversionRune, GoldenBird, HealArmy, Scarab, ScarabVolley,
        OrbitSword, DashCrater, PoisonBall, PoisonVolley, CursedBall, MetalPipe, ObsidianBolt, ObsidianRing
    }

    [CreateAssetMenu(menuName = "Little Lich/Reworked/Weapon attack")]
    public sealed class WeaponAttackDefinition : ScriptableObject
    {
        public string DisplayName;
        public WeaponAttackKind Kind;
        [Min(0)] public float Damage = 5;
        [Min(.05f)] public float Cooldown = .5f;
        [Min(0)] public float ManaCost;
        [Range(0, 1)] public float MaxManaCostFraction;
        [Min(.1f)] public float Range = 8;
        [Min(.1f), Tooltip("Effect radius in world units. For a conversion rune, controls the mine's contact radius and visible size.")] public float Radius = 2;
        [Min(.1f)] public float ProjectileSpeed = 10;
        [Min(.1f), Tooltip("Effect lifetime in game seconds. For a conversion rune, how long the planted mine remains before disappearing.")] public float Duration = 3;
        [Range(0, 1)] public float LifeSteal;
        [Min(1)] public int Count = 1;
        public Color Tint = Color.white;
        public Sprite ProjectileSprite;
        public float Cost(Vitals vitals) => MaxManaCostFraction > 0 ? vitals.MaxMana * MaxManaCostFraction : ManaCost;
    }
}
