using System;
using UnityEngine;

namespace LittleLich.Reworked
{
    [Serializable]
    public sealed class JuiceSettings
    {
        [Range(0, 3)] public int HeavyHitStopFrames = 2;
        [Range(0, 3)] public int FinisherHitStopFrames = 3;
        [Min(0)] public float HeavyMeleeDamage = 12;
        [Min(0)] public float HeavyPlayerDamage = 12;
        [Range(0, .25f)] public float CameraShake = .10f;
        [Range(0, 1)] public float SoundVolume = .7f;
        [Range(0, 2)] public float ParticleAmount = 1;
        public bool DamageNumbers = true;
        [Header("Player melee visuals")]
        [Min(.1f)] public float PlayerSlashSize=.8f;
        [Min(.1f)] public float PlayerSweepSize=1.05f;
        [Min(.01f)] public float PlayerSlashSeconds=.12f;
        [Tooltip("Opacity of the animated melee brush stroke. Its outer tip follows the attack range.")]
        [Range(0,1)] public float PlayerRangeOpacity=.8f;
        [Header("Damage reaction")]
        [Range(0,.5f)] public float HitStaggerSeconds=.10f;
        [Range(0,.2f)] public float HitWhiteSeconds=.04f;
        [Range(0,.3f)] public float HitRedSeconds=.08f;

        internal static readonly JuiceSettings Default = new JuiceSettings();
    }
}
