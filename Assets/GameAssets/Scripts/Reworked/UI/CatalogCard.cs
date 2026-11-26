using TMPro;
using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class CatalogCard : MonoBehaviour
    {
        public UnityEngine.UI.Image Icon;
        public TMP_Text Title, Details;
        public UnityEngine.UI.Button FirstAction, SecondAction;
        public TMP_Text FirstLabel, SecondLabel;
        public TMP_Text[] Stats;
        public UnityEngine.UI.Image[] StatIcons;
        public UnityEngine.UI.Image SelectionFrame;
    }
}
