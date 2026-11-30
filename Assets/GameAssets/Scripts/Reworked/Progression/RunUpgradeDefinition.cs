using UnityEngine;
namespace LittleLich.Reworked
{
    [CreateAssetMenu(menuName="Little Lich/Run upgrade")]
    public sealed class RunUpgradeDefinition : ScriptableObject
    {
        public string Id;
        public RunUpgradeKind Kind;
        [Min(0)] public float Amount=.12f;
        public bool Unique;
        [Tooltip("Duration of the marked-target rune.")]
        [Min(0)] public float DurationSeconds=2;
        public Sprite Icon;
    }
}
