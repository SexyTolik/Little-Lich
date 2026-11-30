using UnityEngine;
namespace LittleLich.Reworked
{
    public enum RoomTheme { OvergrownRuins, CursedSwamp, AncientNecropolis, CorruptedFields, DesecratedCemetery, RitualCircle, RuinedManor, InfectedFields, AbandonedFortress, SanctuaryRuins }
    [CreateAssetMenu(menuName="Little Lich/Reworked/Room mechanics")]
    public sealed class RoomMechanicBalance : ScriptableObject
    {
        public RoomTheme Theme;
        public string Id;
        [Min(1)] public int FirstRoom=1;
        [Min(.01f)] public float Weight=1;
        [Header("Water / cover")]
        [Range(.1f,1)] public float WaterSpeed=.6f;
        [Min(.5f)] public float DetectionRadius=2;
        [Min(.1f)] public float RevealSeconds=2, SearchSeconds=4;
        [Header("Nearby lich aura")]
        [Min(.5f)] public float AuraRadius=3;
        [Min(0)] public float ManaPerSecond=3;
        [Min(1)] public float LichDamageMultiplier=1.2f, ArmyDamageMultiplier=1.25f;
        [Header("Altar reinforcements")]
        public UnitDefinition Reinforcement;
        [Min(0)] public int ExtraEnemies=4;
        [Min(.5f)] public float SpawnInterval=5;
        [Header("Destructibles / mandatory source")]
        [Min(1)] public float PropHealth=18, SourceHealth=70;
        [Min(.1f)] public float CorruptionStartRadius=1.5f, CorruptionGrowth=.18f, CorruptionMaxRadius=8;
        [Min(0)] public float CorruptionDamagePerSecond=3;
        [Min(0)] public float CorruptionWarningSeconds=3;
    }
}
