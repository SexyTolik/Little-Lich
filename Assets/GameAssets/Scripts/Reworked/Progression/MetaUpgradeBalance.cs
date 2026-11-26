using System;
using UnityEngine;

namespace LittleLich.Reworked
{
    public enum MetaStat { Damage, Health, Mana, ManaRegen, HealthRegen, CorpseRadius, Speed }

    [CreateAssetMenu(menuName = "Little Lich/Reworked/Meta Upgrades")]
    public sealed class MetaUpgradeBalance : ScriptableObject
    {
        [Serializable]
        public sealed class Upgrade
        {
            public MetaStat Stat;
            public Sprite Icon;
            public float[] Bonuses = new float[10];
            public int[] Prices = new int[10];
            public int MaxLevel => Mathf.Min(10, Mathf.Min(Bonuses.Length, Prices.Length));
            public float Bonus(int level)
            {
                float total = 0;
                for (int i = 0; i < Mathf.Clamp(level, 0, MaxLevel); i++) total += Bonuses[i];
                return total;
            }
        }

        public Upgrade[] Upgrades;
        public Upgrade Find(MetaStat stat) => Array.Find(Upgrades, entry => entry.Stat == stat);
    }
}
