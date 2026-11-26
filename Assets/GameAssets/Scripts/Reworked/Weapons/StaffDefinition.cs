using System;
using UnityEngine;
namespace LittleLich.Reworked
{
    [CreateAssetMenu(menuName="Little Lich/Reworked/Staff")]
    public sealed class StaffDefinition : ScriptableObject
    {
        public string Id, DisplayName;
        public Sprite Sprite;
        public SpellDefinition Spell;
        public WeaponAttackDefinition Primary, Secondary;
        [TextArea(2, 5)] public string Description;
        public WeaponPassiveParameters Passives = new WeaponPassiveParameters();
        public int Price;
        public float MeleeDamage = 5, MeleeCooldown = .3f, MeleeRange = 2, Knockback = 10;
    }

    [Serializable]
    public sealed class WeaponPassiveParameters
    {
        public float ManaRegenBonus;
        public float MaxManaMultiplier = 1;
        [Range(0, 1)] public float SkeletonLifeSteal, MinionLifeSteal;
        public float MinionRegenFraction;
        public float MinionDamageMultiplier = 1, MinionAttackIntervalMultiplier = 1;
        [Range(0, 1)] public float ArmorBreakChance, SummonDiscount, PlayerDamageReduction, MinionDamageReduction;
        public bool ZombieSlow;
    }
}
