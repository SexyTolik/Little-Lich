using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace LittleLich.Reworked
{
    public sealed class RunBuffRowView : MonoBehaviour
    {
        public Image Icon;
        public TMP_Text Name,Stacks,Effect;
        public void Bind(RunUpgrades.Stack stack)
        {
            Icon.sprite=stack.Icon;Icon.enabled=Icon.sprite;
            Name.text=ReworkedText.Get("buff."+stack.Kind);
            Stacks.text=ReworkedText.Format("buff.stacks",stack.Count);
            float value=stack.Kind==RunUpgradeKind.ManaOnMinionKill?stack.Total:stack.Total*100;
            Effect.text=ReworkedText.Format("buff.effect."+stack.Kind,value,stack.Duration);
        }
    }
}
