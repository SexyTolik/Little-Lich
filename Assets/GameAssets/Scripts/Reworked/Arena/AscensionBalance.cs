using UnityEngine;
namespace LittleLich.Reworked
{
    [CreateAssetMenu(menuName="Little Lich/Reworked/Ascension")]
    public sealed class AscensionBalance:ScriptableObject
    {
        public ArenaRoom Temple;
        public UnitDefinition Knight;
        [Min(0)] public int EntrySouls=100;
        [Min(1)] public float RitualSeconds=60;
        public Vector2 Centre=new Vector2(0,2);
        [Min(.5f)] public float Radius=1.7f;
        [Min(.1f)] public float SpawnInterval=1.6f;
        [Min(1)] public int MaxAlive=12;
        [Min(1)] public float BossHealthMultiplier=8,BossDamageMultiplier=1.5f;
        [Min(1)] public float StatMultiplier=1.1f;
        [Min(0)] public float AddedHealthRegen=.15f,AddedManaRegen=.15f;
        [Min(0)] public float CelebrationSeconds=5,CreditsSeconds=5;
    }
}
