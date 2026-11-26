using TMPro;
using UnityEngine;

namespace LittleLich.Reworked
{
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedLabel : MonoBehaviour
    {
        public string Key;
        TMP_Text label;

        void OnEnable()
        {
            label = GetComponent<TMP_Text>();
            ReworkedText.Changed += Refresh;
            Refresh();
        }

        void Refresh() => label.text = ReworkedText.Get(Key);
        void OnDisable() => ReworkedText.Changed -= Refresh;
    }
}
