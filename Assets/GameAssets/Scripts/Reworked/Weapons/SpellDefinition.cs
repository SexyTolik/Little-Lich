using UnityEngine;
namespace LittleLich.Reworked
{
    [CreateAssetMenu(menuName="Little Lich/Reworked/Spell")]
    public sealed class SpellDefinition : ScriptableObject
    {
        public string DisplayName = "Шар смерти";
        public Sprite Sprite;
        public RuntimeAnimatorController Animator;
        public GameObject ImpactEffect;
        public float Damage = 10, ManaCost = 22.5f, Cooldown = 5, Speed = 10, Radius = 2;
        public bool HealAllies = true;
    }
}
