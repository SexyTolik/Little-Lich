using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace LittleLich.Reworked
{
    public sealed class RewardResultView : MonoBehaviour
    {
        public GameObject Panel;
        public TMP_Text Name,Description,RerollLabel,Warning;
        public Image Icon;
        public Button Claim,Reroll;
        ArenaSession session;
        void Start()
        {
            session=GetComponentInParent<ArenaHud>().Session;
            Claim.onClick.AddListener(()=>session.Shadow.Claim());Reroll.onClick.AddListener(()=>session.Shadow.Reroll());
            JuiceButton.Bind(transform,JuiceAudio.On(session.gameObject));
        }
        void Update()
        {
            if(!session||!session.Shadow)return;
            var shop=session.Shadow;bool visible=shop.State==ArenaShop.Stage.Result;
            Panel.SetActive(visible);if(!visible)return;
            var reward=shop.Preview;Name.text=reward.Name;Description.text=reward.Description;
            if(reward.Weapon)Description.text=WeaponInfo.Summary(reward.Weapon,session.Player,false)+"\n"+WeaponInfo.Summary(reward.Weapon,session.Player,true);
            else if(reward.Minion)Description.text=ReworkedText.Format("wheel.minionPreview",reward.Minion.Health,reward.Minion.Damage,reward.Minion.Speed,session.Summoning.ManaCost(reward.Minion),reward.Minion.CorpseCost);
            Icon.sprite=reward.Upgrade?reward.Upgrade.Icon:reward.Weapon?reward.Weapon.Sprite:ReworkedMenuNavigation.UnitIcon(reward.Minion);Icon.enabled=Icon.sprite;
            Reroll.interactable=shop.CanReroll;RerollLabel.text=ReworkedText.Format("wheel.reroll",shop.Price);
            Warning.text=ReworkedText.Get(shop.Rerolled?"wheel.rerolled":"wheel.burn");
        }
    }
}
