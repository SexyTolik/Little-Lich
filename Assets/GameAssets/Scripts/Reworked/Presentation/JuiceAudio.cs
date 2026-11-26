using UnityEngine;

namespace LittleLich.Reworked
{
    public enum JuiceSound { Cast, Swing, Impact, Armor, Bass, Burst, Step, Soul, Pickup, Summon, Hover, Click, Defeat }

    [DisallowMultipleComponent]
    public sealed class JuiceAudio : MonoBehaviour
    {
        static readonly string[] ClipNames = System.Enum.GetNames(typeof(JuiceSound));
        static readonly AudioClip[] Clips = new AudioClip[ClipNames.Length];
        readonly AudioSource[] voices = new AudioSource[10];
        readonly float[] nextSound = new float[Clips.Length];
        readonly System.Random variation = new System.Random();
        int nextVoice;
        public float Volume { get; set; } = JuiceSettings.Default.SoundVolume;

        public static JuiceAudio On(GameObject host)
        {
            var audio = host.GetComponent<JuiceAudio>();
            return audio ? audio : host.AddComponent<JuiceAudio>();
        }

        public void Play(JuiceSound sound, float gain = 1)
        {
            int index = (int)sound;
            float now = Time.unscaledTime;
            float volume = Volume * AudioPreferences.Effects;
            if (volume <= 0 || now < nextSound[index]) return;
            nextSound[index] = now + (sound == JuiceSound.Hover ? .075f : .045f);
            if (!Clips[index]) Clips[index] = Resources.Load<AudioClip>("JuiceAudio/" + ClipNames[index]);
            if (!Clips[index]) return;

            for (int i = 0; i < voices.Length; i++)
            {
                int slot = (nextVoice + i) % voices.Length;
                var voice = voices[slot];
                if (voice && voice.isPlaying) continue;
                if (!voice)
                {
                    voice = voices[slot] = gameObject.AddComponent<AudioSource>();
                    voice.playOnAwake = false;
                    voice.spatialBlend = 0;
                }
                nextVoice = (slot + 1) % voices.Length;
                voice.pitch = .93f + .14f * (float)variation.NextDouble();
                voice.volume = Mathf.Clamp01(volume * gain * (.87f + .13f * (float)variation.NextDouble()));
                voice.clip = Clips[index];
                voice.Play();
                return;
            }
        }
    }
}
