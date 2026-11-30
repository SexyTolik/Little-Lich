using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace LittleLich.Reworked
{
    public sealed class FirstPlayMenuView : MonoBehaviour
    {
        public ReworkedMenuNavigation Menu;
        public Button Replay,LoadoutPlay;
        public GameObject MetaHint;
        bool metaPending;
        void Start()
        {
            Replay.onClick.AddListener(RunLaunch.Replay);LoadoutPlay.onClick.AddListener(Menu.LaunchArena);
            metaPending=PlayerProfile.Load().MetaHelpPending;PlayerProfile.ProgressReset+=ClearHint;
            Menu.OpenUpgrades.onClick.AddListener(()=>{var profile=PlayerProfile.Load();if(profile.MetaHelpPending){profile.MetaHelpSeen=true;profile.MetaHelpPending=false;profile.Save();}metaPending=false;});
        }
        void ClearHint()=>metaPending=false;
        void Update(){MetaHint.SetActive(Menu.Home.activeInHierarchy&&metaPending);}
        void OnDestroy()=>PlayerProfile.ProgressReset-=ClearHint;
    }
}
