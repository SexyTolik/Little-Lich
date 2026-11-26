using System;
using UnityEngine;

namespace LittleLich.Reworked
{
    [CreateAssetMenu(menuName = "Little Lich/Weapon VFX Library")]
    public sealed class WeaponVfxLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string Id;
            public Sprite Sprite;
            [Tooltip("Maximum sprite dimension in world units. Range/radius effects derive their size from the attack instead.")]
            [Min(.01f)] public float WorldSize = 1;
            [Tooltip("Lifetime of transient sprite bursts. Mine duration and projectile flight remain gameplay parameters.")]
            [Min(.01f)] public float Lifetime = .2f;
        }
        public Entry[] Effects = Array.Empty<Entry>();
        public Entry Find(string id) => Array.Find(Effects, x => x.Id == id);
    }
}
