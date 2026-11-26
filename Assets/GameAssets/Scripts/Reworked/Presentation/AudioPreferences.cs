using UnityEngine;

namespace LittleLich.Reworked
{
    public static class AudioPreferences
    {
        const string MusicKey = "LittleLich.Audio.Music";
        const string EffectsKey = "LittleLich.Audio.Effects";

        public static float Music
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1));
            set => PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
        }

        public static float Effects
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 1));
            set => PlayerPrefs.SetFloat(EffectsKey, Mathf.Clamp01(value));
        }
    }
}
