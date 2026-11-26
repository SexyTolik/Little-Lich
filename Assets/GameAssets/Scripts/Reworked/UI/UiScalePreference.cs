using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class UiScalePreference : MonoBehaviour
    {
        const string Key = "LittleLich.UI.Scale";
        CanvasScaler scaler;
        Vector2 reference;
        float applied;
        public static float Scale
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(Key, 1), .8f, 1.2f);
            set { PlayerPrefs.SetFloat(Key, Mathf.Clamp(value, .8f, 1.2f)); }
        }

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            reference = scaler.referenceResolution;
        }

        void Update()
        {
            if (Mathf.Approximately(applied, Scale)) return;
            applied = Scale;
            scaler.referenceResolution = reference / applied;
        }
    }
}
