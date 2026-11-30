using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace LittleLich.Reworked
{
    public sealed class InventoryRunBuffsView : MonoBehaviour
    {
        public Button WeaponsTab,BuffsTab;
        public GameObject WeaponsPage,BuffsPage;
        public RectTransform Content;
        public ScrollRect Scroll;
        public RunBuffRowView RowPrefab;
        public TMP_Text Empty;
        readonly List<RunBuffRowView> rows=new List<RunBuffRowView>();
        ArenaSession session;
        StaffEquipment equipment;
        int revision=-1;
        public bool ShowingBuffs=>BuffsPage.activeSelf;
        void Start()
        {
            session=GetComponentInParent<ArenaHud>().Session;equipment=session.Player.GetComponent<StaffEquipment>();
            WeaponsTab.onClick.AddListener(ShowWeapons);BuffsTab.onClick.AddListener(ShowBuffs);
            ReworkedText.Changed+=LocaleChanged;ShowWeapons();
        }
        public void ShowWeapons(){WeaponsPage.SetActive(true);BuffsPage.SetActive(false);StyleTabs();}
        public void ShowBuffs(){if(equipment&&equipment.HasPendingWeapon)return;WeaponsPage.SetActive(false);BuffsPage.SetActive(true);RefreshRows();Scroll.verticalNormalizedPosition=1;StyleTabs();}
        void StyleTabs(){if(WeaponsTab)WeaponsTab.image.color=ShowingBuffs?Color.white:CombatHudView.Gold;if(BuffsTab)BuffsTab.image.color=ShowingBuffs?CombatHudView.Gold:Color.white;}
        void Update()
        {
            if(!session)return;
            BuffsTab.interactable=!equipment.HasPendingWeapon;
            if(equipment.HasPendingWeapon&&ShowingBuffs)ShowWeapons();
            if(ShowingBuffs&&revision!=session.Run.Revision)RefreshRows();
        }
        void LocaleChanged(){revision=-1;if(session&&ShowingBuffs)RefreshRows();}
        void RefreshRows()
        {
            if(!session)return;revision=session.Run.Revision;var stacks=session.Run.Stacks;
            while(rows.Count<stacks.Count)rows.Add(Instantiate(RowPrefab,Content));
            for(int i=0;i<rows.Count;i++){rows[i].gameObject.SetActive(i<stacks.Count);if(i<stacks.Count)rows[i].Bind(stacks[i]);}
            Empty.gameObject.SetActive(stacks.Count==0);
            LayoutRebuilder.ForceRebuildLayoutImmediate(Content);
        }
        void OnDestroy()=>ReworkedText.Changed-=LocaleChanged;
    }
}
