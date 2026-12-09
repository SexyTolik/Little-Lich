using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace LittleLich.Reworked
{
    public sealed class AscensionMenuView:MonoBehaviour
    {
        public ReworkedMenuNavigation Menu;
        public Button Button;
        public TMP_Text Label,Achievement;
        void OnEnable(){ReworkedText.Changed+=Refresh;Refresh();}
        void OnDisable(){ReworkedText.Changed-=Refresh;}
        void Start(){Button.onClick.AddListener(Menu.LaunchRitual);Refresh();PlayerProfile.ProgressReset+=Refresh;}
        void Refresh()
        {
            if(!Menu||!Menu.Balance||!Menu.Balance.Ascension)return;
            var profile=PlayerProfile.Load();int price=Menu.Balance.Ascension.EntrySouls;
            Button.interactable=profile.TutorialCompleted&&profile.Souls>=price;
            Label.text=ReworkedText.Get("ritual.start")+"\n"+price+" "+ReworkedText.Get("ritual.souls");
            Achievement.text=ReworkedText.Get(profile.Ascended?"ritual.achievement":"ritual.description");
        }
        void OnDestroy(){PlayerProfile.ProgressReset-=Refresh;}
    }
}
