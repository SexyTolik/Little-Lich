using System;
using UnityEngine;

namespace LittleLich.Reworked
{
    [CreateAssetMenu(menuName = "Little Lich/Reworked/Game Balance")]
    public sealed class GameBalance : ScriptableObject
    {
        [Serializable]
        public sealed class EnemyEntry
        {
            public UnitDefinition Unit;
            [Min(1)] public int FirstWave = 1;
            [Min(0)] public int Souls = 1;
        }

        [Serializable]
        public sealed class MinionEntry
        {
            public UnitDefinition Unit;
            [Min(0)] public int Price;
        }

        public StaffDefinition StarterWeapon;
        public UnitDefinition StarterMinion;
        public StaffDefinition[] Weapons;
        public MinionEntry[] Minions;
        public EnemyEntry[] Enemies;
        public ArenaRoom[] Rooms;
        public MetaUpgradeBalance MetaUpgrades;
        public TutorialSequence Tutorial;
        public AscensionBalance Ascension;
        public EncounterBalance Encounters;
        public WheelRewardBalance WheelRewards;
        [Range(0, 1)] public float WeaponSaleFraction = .5f;
        [Min(0)] public int MinimumWeaponSale = 1;

        [Header("Player")]
        [Min(1)] public float Health = 100;
        [Min(0)] public float Mana = 45;
        [Min(0)] public float ManaRegen = 1;
        [Min(.1f)] public float MoveSpeed = 3;
        [Min(1)] public int ArmyCapacity = 5;
        [Min(.1f)] public float CorpseRange = 3;

        [Header("Waves")]
        [Min(1)] public int FirstWaveSize = 5;
        [Min(1)] public int MaxEnemiesAlive = 24;
        [Min(1)] public int MaxWaveSize = 90;
        [Min(0)] public float EnemiesPerWave = 1.25f;
        [Min(.1f)] public float SpawnInterval = 1.15f;
        [Min(0)] public float HealthGrowth = .1f;
        [Min(0)] public float DamageGrowth = .07f;

        [Header("Shadow")]
        [Min(0)] public int SpinPrice = 4;
        [Min(0)] public int SpinPricePerWave = 1;
        [Min(.1f)] public float InteractDistance = 2.8f;
        [Min(.1f)] public float SpinSeconds = 1.8f;

        [Header("Feedback")]
        public JuiceSettings Feedback = new JuiceSettings();
    }
}
