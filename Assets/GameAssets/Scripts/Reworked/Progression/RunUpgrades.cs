using System.Collections.Generic;
using UnityEngine;

namespace LittleLich.Reworked
{
    public enum RunUpgradeKind { WeaponDamage, WeaponCooldown, MinionDamage, MinionHealth, ManaOnMinionKill, MarkedTarget }

    public sealed class RunUpgrades
    {
        public sealed class Stack
        {
            public RunUpgradeKind Kind;
            public Sprite Icon;
            public int Count;
            public float Total,Duration;
        }
        readonly List<Stack> stacks=new List<Stack>();
        public IReadOnlyList<Stack> Stacks=>stacks;
        public int Revision { get; private set; }
        readonly HashSet<string> unique = new HashSet<string>();
        public float WeaponDamage { get; private set; } = 1;
        public float WeaponCooldown { get; private set; } = 1;
        public float MinionDamage { get; private set; } = 1;
        public float MinionHealth { get; private set; } = 1;
        public float ManaOnKill { get; private set; }
        public float MarkBonus { get; private set; }
        public float MarkSeconds { get; private set; }
        public bool Owns(RunUpgradeDefinition definition) => definition && definition.Unique && unique.Contains(definition.Id);
        public bool Apply(RunUpgradeDefinition definition, ArenaSession session)
        {
            if (!definition || Owns(definition)) return false;
            if (definition.Unique) unique.Add(definition.Id);
            switch (definition.Kind)
            {
                case RunUpgradeKind.WeaponDamage: WeaponDamage += definition.Amount; break;
                case RunUpgradeKind.WeaponCooldown: WeaponCooldown = Mathf.Max(session.Balance&&session.Balance.WheelRewards?session.Balance.WheelRewards.MinimumCooldownMultiplier:.4f, WeaponCooldown - definition.Amount); break;
                case RunUpgradeKind.MinionDamage: MinionDamage += definition.Amount; break;
                case RunUpgradeKind.MinionHealth:
                    float before=MinionHealth;MinionHealth+=definition.Amount;
                    foreach(var unit in session.Units)if(unit&&unit.Team==Allegiance.Minion&&unit.Vitals.Alive)unit.Vitals.ScaleHealth(MinionHealth/before);
                    break;
                case RunUpgradeKind.ManaOnMinionKill: ManaOnKill+=definition.Amount;break;
                case RunUpgradeKind.MarkedTarget: MarkBonus+=definition.Amount;MarkSeconds=Mathf.Max(MarkSeconds,definition.DurationSeconds);break;
            }
            var stack=stacks.Find(x=>x.Kind==definition.Kind);
            if(stack==null){stack=new Stack{Kind=definition.Kind,Icon=definition.Icon};stacks.Add(stack);}
            stack.Count++;
            switch(definition.Kind)
            {
                case RunUpgradeKind.WeaponDamage:stack.Total=WeaponDamage-1;break;
                case RunUpgradeKind.WeaponCooldown:stack.Total=1-WeaponCooldown;break;
                case RunUpgradeKind.MinionDamage:stack.Total=MinionDamage-1;break;
                case RunUpgradeKind.MinionHealth:stack.Total=MinionHealth-1;break;
                case RunUpgradeKind.ManaOnMinionKill:stack.Total=ManaOnKill;break;
                case RunUpgradeKind.MarkedTarget:stack.Total=MarkBonus;stack.Duration=MarkSeconds;break;
            }
            Revision++;session.Refresh();return true;
        }
        public void Clear()
        {
            stacks.Clear();Revision++;unique.Clear();WeaponDamage=WeaponCooldown=MinionDamage=MinionHealth=1;ManaOnKill=MarkBonus=MarkSeconds=0;
        }
    }
}
