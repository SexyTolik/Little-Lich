using UnityEngine;
namespace LittleLich.Reworked
{
    [CreateAssetMenu(menuName="Little Lich/Wheel rewards")]
    public sealed class WheelRewardBalance : ScriptableObject
    {
        public RunUpgradeDefinition[] Weapon, Army, Runes;
        public RunUpgradeDefinition Fallback;
        [Range(.1f,1)] public float MinimumCooldownMultiplier=.4f;
        public Sprite PortalIcon;
        [Range(0,1)] public float WeaponEquipmentChance=.5f;
    }
}
