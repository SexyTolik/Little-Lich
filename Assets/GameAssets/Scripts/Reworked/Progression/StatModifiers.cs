using System;
using UnityEngine;

namespace LittleLich.Reworked
{
    // Runtime-owned modifiers. Definition assets are never changed by upgrades.
    [Serializable]
    public sealed class StatModifiers
    {
        [Min(0.1f)] public float Health = 1;
        [Min(0.1f)] public float Damage = 1;
        [Min(0.1f)] public float Speed = 1;
        [Min(0.1f)] public float Mana = 1;
    }
    [Serializable]
    public sealed class ProgressionState
    {
        public int Level = 1;
        public int Experience;
        public StatModifiers Modifiers = new StatModifiers();
        public void AddExperience(int amount) { Experience += Mathf.Max(0, amount); }
    }
}
