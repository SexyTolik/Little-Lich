using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    public sealed class AudioSettingsPanel : MonoBehaviour
    {
        public Slider MusicSlider, EffectsSlider;
        public TMP_Text MusicValue, EffectsValue;
        public Slider ScaleSlider;
        public TMP_Text ScaleValue;
        public Toggle CameraShake;
        JuiceAudio preview;
        bool dirty;

        void OnEnable()
        {
            preview = GetComponentInParent<JuiceAudio>();
            if(CameraShake){CameraShake.SetIsOnWithoutNotify(ArenaCamera.ShakeEnabled);CameraShake.onValueChanged.AddListener(SetShake);}
            MusicSlider.SetValueWithoutNotify(Mathf.RoundToInt(AudioPreferences.Music * 100));
            EffectsSlider.SetValueWithoutNotify(Mathf.RoundToInt(AudioPreferences.Effects * 100));
            SetLabel(MusicValue, MusicSlider.value);
            SetLabel(EffectsValue, EffectsSlider.value);
            MusicSlider.onValueChanged.AddListener(SetMusic);
            EffectsSlider.onValueChanged.AddListener(SetEffects);
            if (ScaleSlider)
            {
                ScaleSlider.SetValueWithoutNotify(Mathf.RoundToInt(UiScalePreference.Scale * 100));
                SetLabel(ScaleValue, ScaleSlider.value);
                ScaleSlider.onValueChanged.AddListener(SetScale);
            }
        }

        void OnDisable()
        {
            MusicSlider.onValueChanged.RemoveListener(SetMusic);
            EffectsSlider.onValueChanged.RemoveListener(SetEffects);
            if (ScaleSlider) ScaleSlider.onValueChanged.RemoveListener(SetScale);
            if(CameraShake)CameraShake.onValueChanged.RemoveListener(SetShake);
            Save();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        void SetMusic(float value)
        {
            AudioPreferences.Music = value / 100;
            SetLabel(MusicValue, value);
            dirty = true;
        }

        void SetEffects(float value)
        {
            AudioPreferences.Effects = value / 100;
            SetLabel(EffectsValue, value);
            if (preview) preview.Play(JuiceSound.Click, .38f);
            dirty = true;
        }

        void Save()
        {
            if (!dirty) return;
            PlayerPrefs.Save();
            dirty = false;
        }

        void SetScale(float value)
        {
            UiScalePreference.Scale = value / 100;
            SetLabel(ScaleValue, value);
            dirty = true;
        }
        void SetShake(bool value)=>ArenaCamera.ShakeEnabled=value;

        static void SetLabel(TMP_Text label, float value) => label.text = Mathf.RoundToInt(value) + "%";
    }
}
