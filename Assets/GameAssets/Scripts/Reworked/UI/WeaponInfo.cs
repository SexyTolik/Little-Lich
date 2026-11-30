using System.Collections.Generic;
using UnityEngine;

namespace LittleLich.Reworked
{
    // Presentation uses the same definitions and modifiers as combat. No sample balance values.
    public static class WeaponInfo
    {
        public static string AttackName(StaffDefinition weapon, bool secondary)
        {
            if (!weapon) return string.Empty;
            var attack = secondary ? weapon.Secondary : weapon.Primary;
            return ReworkedText.Get(attack ? "attack." + attack.Kind : secondary ? "attack.DeathBall" : "attack.Strike");
        }

        public static float Cost(StaffDefinition weapon, UnitActor player, bool secondary)
        {
            if (!weapon) return 0;
            var attack = secondary ? weapon.Secondary : weapon.Primary;
            if (!attack) return secondary && weapon.Spell ? weapon.Spell.ManaCost : 0;
            float maxMana = player.BaseMana * player.Progression.Modifiers.Mana * weapon.Passives.MaxManaMultiplier;
            return attack.MaxManaCostFraction > 0 ? maxMana * attack.MaxManaCostFraction : attack.ManaCost;
        }

        public static float Damage(StaffDefinition weapon, UnitActor player, bool secondary)
        {
            if (!weapon) return 0;
            var attack = secondary ? weapon.Secondary : weapon.Primary;
            float damage = attack ? attack.Damage : secondary ? weapon.Spell ? weapon.Spell.Damage : 0 : weapon.MeleeDamage;
            return damage * player.Progression.Modifiers.Damage * player.Session.Run.WeaponDamage * player.EnvironmentDamage;
        }

        public static string Summary(StaffDefinition weapon, UnitActor player, bool secondary)
        {
            string name = AttackName(weapon, secondary);
            return secondary ? ReworkedText.Format("hud.secondary", name, Cost(weapon, player, true)) :
                ReworkedText.Format("hud.primary", name, Damage(weapon, player, false), Cost(weapon, player, false));
        }

        public static string Details(StaffDefinition weapon, UnitActor player, bool secondary)
        {
            if (!weapon) return string.Empty;
            var attack = secondary ? weapon.Secondary : weapon.Primary;
            var lines = new List<string> { "<color=#F2C26B>" + AttackName(weapon, secondary) + "</color>" };
            if (attack && attack.Kind == WeaponAttackKind.Annihilate) lines.Add(ReworkedText.Get("attack.execute"));
            else if (attack && attack.Kind == WeaponAttackKind.HealArmy) lines.Add(ReworkedText.Get("attack.heal"));
            else if (Damage(weapon, player, secondary) > 0) lines.Add(ReworkedText.Format("info.damage", Damage(weapon, player, secondary)));
            string cost = ReworkedText.Format("info.mana", Cost(weapon, player, secondary));
            if (attack && attack.MaxManaCostFraction > 0) cost += ReworkedText.Format("info.maxManaFraction", attack.MaxManaCostFraction * 100);
            lines.Add(cost);
            float cooldown = attack ? attack.Cooldown : secondary && weapon.Spell ? weapon.Spell.Cooldown : weapon.MeleeCooldown;
            lines.Add(ReworkedText.Format("info.cooldown", cooldown * player.Session.Run.WeaponCooldown));
            if (attack && attack.Kind == WeaponAttackKind.ConversionRune)
                lines.Add(ReworkedText.Format("info.lifetime", attack.Duration));
            if (attack && attack.Count > 1) lines.Add(ReworkedText.Format("info.count", attack.Count));
            if (attack && attack.LifeSteal > 0) lines.Add(ReworkedText.Format("passive.lifesteal", attack.LifeSteal * 100));
            return string.Join("\n", lines);
        }

        public static string Passives(StaffDefinition weapon)
        {
            if (!weapon) return string.Empty;
            var p = weapon.Passives;
            var lines = new List<string>();
            void Add(string key, float value) { if (!Mathf.Approximately(value, 0)) lines.Add(ReworkedText.Format(key, value)); }
            Add("passive.manaRegen", p.ManaRegenBonus);
            Add("passive.maxMana", (p.MaxManaMultiplier - 1) * 100);
            Add("passive.skeletonLifesteal", p.SkeletonLifeSteal * 100);
            Add("passive.minionLifesteal", p.MinionLifeSteal * 100);
            Add("passive.minionRegen", p.MinionRegenFraction * 100);
            Add("passive.minionDamage", (p.MinionDamageMultiplier - 1) * 100);
            if (!Mathf.Approximately(p.MinionAttackIntervalMultiplier, 1)) lines.Add(ReworkedText.Format("passive.minionAttack", p.MinionAttackIntervalMultiplier));
            Add("passive.armorBreak", p.ArmorBreakChance * 100);
            Add("passive.summonDiscount", p.SummonDiscount * 100);
            Add("passive.playerArmor", p.PlayerDamageReduction * 100);
            Add("passive.minionArmor", p.MinionDamageReduction * 100);
            if (p.ZombieSlow) lines.Add(ReworkedText.Get("passive.zombieSlow"));
            return lines.Count == 0 ? ReworkedText.Get("passive.none") : string.Join("\n", lines);
        }
    }
}
