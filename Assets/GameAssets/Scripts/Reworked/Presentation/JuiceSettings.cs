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

        internal static readonly JuiceSettings Default = new JuiceSettings();
    }
}
