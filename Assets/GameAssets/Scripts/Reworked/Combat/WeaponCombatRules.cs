using UnityEngine;

namespace LittleLich.Reworked
{
    public static class WeaponCombatRules
    {
        public static WeaponPassiveParameters Passives(UnitActor actor)
        {
            if (!actor || !actor.Session || !actor.Session.Player) return null;
            var equipment = actor.Session.Player.GetComponent<StaffEquipment>();
            return equipment && equipment.isActiveAndEnabled && equipment.Current ? equipment.Current.Passives : null;
        }

        public static float ReceivedDamageMultiplier(UnitActor target)
        {
            if (!target) return 1;
            var passive = Passives(target);
            float reduction = passive == null ? 0 : target.Team == Allegiance.Player ? passive.PlayerDamageReduction : target.Team == Allegiance.Minion ? passive.MinionDamageReduction : 0;
            return (1 - Mathf.Clamp01(reduction)) * (target.Statuses ? target.Statuses.DamageTakenMultiplier : 1);
        }

        public static float Deal(UnitActor source, UnitActor target, float damage, float lifeSteal = 0, bool triggerPassives = true, bool allowDeadSource = false, bool melee = false, bool periodic = false)
        {
            if (!source || !target || (!allowDeadSource && !source.Vitals.Alive) || !target.Vitals.Alive) return 0;
            var passive = Passives(source);
            float multiplier = source.EnvironmentDamage * (source.Team == Allegiance.Minion && passive != null ? passive.MinionDamageMultiplier : 1);
            var run=source.Session.Run;
            if(source.Team==Allegiance.Player)multiplier*=run.WeaponDamage;
            if(source.Team==Allegiance.Minion)multiplier*=run.MinionDamage*(target.Statuses.Marked?1+run.MarkBonus:1);
            var brain=target.GetComponent<UnitBrain>();
            if(brain&&!periodic)multiplier*=brain.GuardMultiplier(source.transform.position);
            float before = target.Vitals.Health;
            target.Vitals.Damage(damage * multiplier, source, melee);
            float actual = before - target.Vitals.Health;
            if(actual>0&&source.Team==Allegiance.Player&&run.MarkBonus>0)target.Statuses.Mark(run.MarkSeconds);
            if (triggerPassives && source.Team == Allegiance.Minion && passive != null)
            {
                lifeSteal = Mathf.Max(lifeSteal, passive.MinionLifeSteal);
                if (source.Definition.Id == "SceletonData") lifeSteal = Mathf.Max(lifeSteal, passive.SkeletonLifeSteal);
                if (target.Vitals.Alive && source.Definition.Id == "ZombieData" && passive.ZombieSlow) target.Statuses.Slow(.5f, 3);
                if (target.Vitals.Alive && passive.ArmorBreakChance > 0 && Random.value < passive.ArmorBreakChance) target.Statuses.BreakArmor(1.3f, 4);
            }
            source.Vitals.Heal(actual * Mathf.Clamp01(lifeSteal));
            return actual;
        }
    }
}
