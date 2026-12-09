using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    public sealed class GameTestLabHud : MonoBehaviour
    {
        public GameTestLab Lab;
        public TMP_FontAsset Font;
        public RectTransform Panel, Content;
        public ScrollRect Scroll;
        public TextMeshProUGUI Resources, Message;
        public Button[] Tabs;
        public int ActiveTab { get; private set; }
        public bool Visible => Panel && Panel.gameObject.activeSelf;
        static readonly Color Ink=new Color(.9f,.88f,.8f), Background=new Color(.055f,.085f,.105f,.98f), ButtonColor=new Color(.12f,.23f,.23f), SelectedColor=new Color(.34f,.23f,.43f);
        static readonly string[] TabNames={"Комнаты","Оружие","Отряды","Прокачка","Режим"};
        bool showMinions;
        Camera view;
        ArenaCamera follow;
        Rect originalRect;
        float nextRefresh;
        IEnumerator Start()
        {
            while(!Lab.Ready)yield return null;
            view=Camera.main;if(view){originalRect=view.rect;follow=view.GetComponent<ArenaCamera>();}
            for(int i=0;i<Tabs.Length;i++){int index=i;Tabs[i].onClick.AddListener(()=>ShowTab(index));}
            ShowTab(0);SetVisible(true);
        }
        void OnDestroy(){if(view)view.rect=originalRect;if(follow)follow.Viewport=originalRect;}
        void Update()
        {
            if(!Lab.Ready)return;
            if(Keyboard.current?.f1Key.wasPressedThisFrame==true)SetVisible(!Visible);
            if(Time.unscaledTime<nextRefresh)return;nextRefresh=Time.unscaledTime+.12f;
            var hp=Lab.Session.Player.Vitals;
            Resources.text=$"HP {hp.Health:0}/{hp.MaxHealth:0}   Мана {hp.Mana:0}/{hp.MaxMana:0}\nВраги {Lab.Session.Units.Count(x=>x && x.Team==Allegiance.Enemy && x.Vitals.Alive)}   Союзники {Lab.Session.Summoning.Count}   Волна {Lab.Session.Waves.Wave}\nДуши {Lab.Session.Wallet.Coins}   XP {Lab.Session.PlayerProgression.Experience}   Скорость ×{Lab.SimulationSpeed:0.##}";
            Message.text=Lab.Placement?"ЛКМ по арене — разместить. Esc — отмена.":Lab.Status;
        }
        public void SetVisible(bool visible)
        {
            Panel.gameObject.SetActive(visible);
            // Keep the playable viewport clear of the test panel at any aspect ratio.
            if(view)
            {
                float occupied=440f/1600f;
                var canvas=Panel.GetComponentInParent<Canvas>();
                if(canvas && Screen.width>0)occupied=(Panel.rect.width+24)*canvas.scaleFactor/Screen.width;
                var viewport=visible?new Rect(0,0,Mathf.Clamp(1-occupied,.45f,.9f),1):originalRect;
                if(follow){follow.Viewport=viewport;view.rect=new Rect(0,0,1,1);}else view.rect=viewport;
            }
        }
        public void ShowTab(int tab)
        {
            if(!Lab.Ready)return;ActiveTab=Mathf.Clamp(tab,0,4);
            foreach(Transform child in Content){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            for(int i=0;i<Tabs.Length;i++)Tabs[i].GetComponent<Image>().color=i==ActiveTab?SelectedColor:ButtonColor;
            switch(ActiveTab)
            {
                case 0:Rooms();break;case 1:Weapons();break;case 2:Units();break;case 3:Progression();break;case 4:Mode();break;
            }
            Canvas.ForceUpdateCanvases();Scroll.verticalNormalizedPosition=1;
        }
        void RefreshTab()=>ShowTab(ActiveTab);
        void Rooms()
        {
            Text(Content,"Все комнаты · "+Lab.Rooms.Length,22,32);
            Text(Content,"Выбор переносит игрока в комнату, восстанавливает декорации и убирает противников.",17,62);
            ActionButton(Content,"Сохранять армию: "+OnOff(Lab.KeepArmy),()=>{Lab.KeepArmy=!Lab.KeepArmy;RefreshTab();});
            for(int i=0;i<Lab.Rooms.Length;i++)
            {
                int index=i;var button=ActionButton(Content,(i==Lab.RoomIndex?"● ":"")+(i+1).ToString("00")+"   "+Lab.Rooms[i].name,()=>{Lab.SelectRoom(index);RefreshTab();},42);
                if(i==Lab.RoomIndex)button.GetComponent<Image>().color=SelectedColor;
            }
            ActionButton(Content,"Восстановить текущую комнату",()=>Lab.SelectRoom(Lab.RoomIndex));
        }
        void Weapons()
        {
            Text(Content,"Арсенал · "+Lab.Weapons.Length,22,32);
            Text(Content,"Смена в текущем слоте. ЛКМ / ПКМ — атаки; 1 / 2 / 3 — слоты. Перезарядка сохраняется.",17,65);
            foreach(var weapon in Lab.Weapons)
            {
                var item=weapon;var button=ActionButton(Content,weapon.DisplayName,()=>{Lab.Equip(item);RefreshTab();},48,weapon.Sprite);
                if(Lab.Equipment.Current==item){button.GetComponent<Image>().color=SelectedColor;if(!string.IsNullOrWhiteSpace(item.Description))Text(Content,item.Description,16,110);}
            }
            ActionButton(Content,"Дать текущее оружие через инвентарь",()=>Lab.Equipment.ReceiveReward(Lab.Equipment.Current));
            ActionButton(Content,"Сбросить перезарядки",Lab.ResetCooldowns);
        }
        void Units()
        {
            var row=Row(Content,38);
            ActionButton(row,"Враги · "+Lab.Enemies.Length,()=>{showMinions=false;RefreshTab();});
            ActionButton(row,"Миньоны · "+Lab.Minions.Length,()=>{showMinions=true;RefreshTab();});
            Text(Content,"Количество: "+Lab.Quantity+" · AI "+(Lab.FreezeAI?"заморожен":"активен"),18,30);
            row=Row(Content,36);foreach(int count in new[]{1,3,5,10}){int n=count;ActionButton(row,"×"+n,()=>{Lab.Quantity=n;RefreshTab();});}
            row=Row(Content,38);
            ActionButton(row,"AI: "+OnOff(!Lab.FreezeAI),()=>{Lab.SetFreezeAI(!Lab.FreezeAI);RefreshTab();});
            var team=showMinions?Allegiance.Minion:Allegiance.Enemy;
            ActionButton(row,"Весь набор",()=>Lab.SpawnCatalog(team));
            Text(Content,"Ручной спавн миньонов обходит лимит армии. Q / E проверяют обычный призыв с его ценой и трупами.",16,62);
            foreach(var definition in showMinions?Lab.Minions:Lab.Enemies)
            {
                var item=definition;
                Text(Content,item.DisplayName+" · HP "+item.Health+" · урон "+item.Damage,18,30);
                row=Row(Content,40);ActionButton(row,"Рядом",()=>Lab.SpawnNearPlayer(item,team),40,item.Icon);
                ActionButton(row,"Указать место",()=>Lab.ArmPlacement(item,team));
                if(showMinions)
                {
                    row=Row(Content,34);ActionButton(row,"В слот Q",()=>Lab.Session.Summoning.EquipReward(0,item));ActionButton(row,"В слот E",()=>Lab.Session.Summoning.EquipReward(1,item));
                }
            }
            ActionButton(Content,showMinions?"Убрать союзников":"Остановить бой / убрать врагов",()=>{if(showMinions)Lab.ClearUnits(Allegiance.Minion);else Lab.StopCombat();});
        }
        void Progression()
        {
            Text(Content,"Метаулучшения · временный профиль",21,34);
            Text(Content,"Уровни применяются сразу. Обычное сохранение не меняется.",16,46);
            foreach(var upgrade in Lab.Session.Balance.MetaUpgrades.Upgrades)
            {
                var item=upgrade;int level=Lab.Profile.UpgradeLevel(item.Stat);
                Text(Content,$"{MetaName(item.Stat)}   {level}/{item.MaxLevel}   (+{item.Bonus(level):0.##})",18,30);
                var row=Row(Content,34);
                ActionButton(row,"−",()=>{Lab.SetMeta(item.Stat,level-1);RefreshTab();});
                ActionButton(row,"+",()=>{Lab.SetMeta(item.Stat,level+1);RefreshTab();});
                ActionButton(row,"0",()=>{Lab.SetMeta(item.Stat,0);RefreshTab();});
                ActionButton(row,"Макс",()=>{Lab.SetMeta(item.Stat,item.MaxLevel);RefreshTab();});
            }
            ActionButton(Content,"Все метаулучшения: 0",()=>{foreach(var item in Lab.Session.Balance.MetaUpgrades.Upgrades)Lab.SetMeta(item.Stat,0);RefreshTab();});
            ActionButton(Content,"Все метаулучшения: максимум",()=>{foreach(var item in Lab.Session.Balance.MetaUpgrades.Upgrades)Lab.SetMeta(item.Stat,item.MaxLevel);RefreshTab();});
            Text(Content,"Усиления забега",22,38);
            foreach(var upgrade in Lab.Upgrades)
            {
                var item=upgrade;ActionButton(Content,RunName(item.Kind)+$" +{item.Amount:0.##}"+(item.Unique?" · уник.":""),()=>Lab.ApplyUpgrade(item),42,item.Icon);
            }
            ActionButton(Content,"Сбросить усиления забега",Lab.ResetRunUpgrades);
            Text(Content,"Характеристики типов миньонов",21,40);
            foreach(var definition in Lab.Minions)
            {
                var item=definition;Text(Content,item.DisplayName,18,30);var row=Row(Content,36);
                ActionButton(row,"×1",()=>Lab.SetMinionModifiers(item,1,1,1));
                ActionButton(row,"HP ×2",()=>Lab.SetMinionModifiers(item,2,1,1));
                ActionButton(row,"Урон ×2",()=>Lab.SetMinionModifiers(item,1,2,1));
                ActionButton(row,"Всё ×2",()=>Lab.SetMinionModifiers(item,2,2,2));
            }
        }
        void Mode()
        {
            Text(Content,"Условия теста",22,32);
            ActionButton(Content,"Бессмертие: "+OnOff(Lab.GodMode),()=>{Lab.GodMode=!Lab.GodMode;RefreshTab();});
            ActionButton(Content,"Бесконечная мана: "+OnOff(Lab.InfiniteMana),()=>{Lab.InfiniteMana=!Lab.InfiniteMana;RefreshTab();});
            ActionButton(Content,"Без перезарядок: "+OnOff(Lab.NoCooldowns),()=>{Lab.NoCooldowns=!Lab.NoCooldowns;RefreshTab();});
            ActionButton(Content,"Заморозить AI: "+OnOff(Lab.FreezeAI),()=>{Lab.SetFreezeAI(!Lab.FreezeAI);RefreshTab();});
            Text(Content,"Скорость симуляции",18,30);var row=Row(Content,36);
            foreach(float speed in new[]{.25f,1,2,4}){float value=speed;ActionButton(row,"×"+speed,()=>{Lab.SimulationSpeed=value;RefreshTab();});}
            Text(Content,"Настоящие волны · номер "+Lab.WaveNumber,20,34);row=Row(Content,36);
            ActionButton(row,"−",()=>{Lab.WaveNumber=Mathf.Max(1,Lab.WaveNumber-1);RefreshTab();});
            ActionButton(row,"+",()=>{Lab.WaveNumber=Mathf.Min(999,Lab.WaveNumber+1);RefreshTab();});
            ActionButton(row,"+10",()=>{Lab.WaveNumber=Mathf.Min(999,Lab.WaveNumber+10);RefreshTab();});
            ActionButton(Content,"Запустить волну "+Lab.WaveNumber,()=>Lab.StartWave(Lab.WaveNumber));
            ActionButton(Content,"Остановить бой / очистить врагов",Lab.StopCombat);
            ActionButton(Content,"Восстановить игрока и армию",Lab.Refill);
            ActionButton(Content,"Сбросить все перезарядки",Lab.ResetCooldowns);
            ActionButton(Content,"Ранить отряд на 40%",Lab.DamageParty);
            ActionButton(Content,"Создать 5 трупов",Lab.MakeCorpses);
            ActionButton(Content,"Добавить 1000 душ в забег",()=>Lab.Session.Wallet.Add(1000));
            ActionButton(Content,"Обнулить души забега",()=>Lab.Session.Wallet.RestoreCheckpoint(0));
            ActionButton(Content,"Открыть колесо наград",Lab.OpenRewards);
            ActionButton(Content,"Закрыть колесо наград",Lab.CloseRewards);
            ActionButton(Content,"Проверить поражение",Lab.TestDefeat);
            Text(Content,"WASD — движение · ЛКМ / ПКМ — атаки\nQ / E — призыв · F — взаимодействие\n1 / 2 / 3 — оружие · Esc — пауза\nF1 — скрыть / показать панель",16,100);
        }
        static string OnOff(bool value)=>value?"ВКЛ":"ВЫКЛ";
        static string MetaName(MetaStat stat)=>new[]{"Урон","Здоровье","Мана","Реген. маны","Реген. здоровья","Радиус призыва","Скорость"}[(int)stat];
        static string RunName(RunUpgradeKind kind)=>new[]{"Урон оружия","Снижение КД","Урон миньонов","HP миньонов","Мана за убийство","Метка цели"}[(int)kind];
        public void CreateView()
        {
            var canvasObject=new GameObject("Game Test Lab Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvasObject.transform.SetParent(transform,false);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=9000;
            var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            Panel=Rect("Test panel",canvasObject.transform);Panel.anchorMin=new Vector2(1,0);Panel.anchorMax=Vector2.one;Panel.pivot=Vector2.one;Panel.sizeDelta=new Vector2(420,-24);Panel.anchoredPosition=new Vector2(-12,-12);
            Panel.gameObject.AddComponent<Image>().color=Background;
            var layout=Panel.gameObject.AddComponent<VerticalLayoutGroup>();Configure(layout);layout.padding=new RectOffset(14,14,12,12);layout.spacing=7;
            Text(Panel,"LITTLE LICH  /  TEST LAB",23,32);
            Text(Panel,"Временный профиль · F1 — панель",16,24);
            Resources=Text(Panel,"Запуск игровых систем…",17,72);
            var row=Row(Panel,38);Tabs=new Button[5];for(int i=0;i<5;i++)Tabs[i]=ActionButton(row,TabNames[i],()=>{},38);
            foreach(var tab in Tabs)tab.GetComponentInChildren<TextMeshProUGUI>().fontSize=14;
            var scrollObject=Rect("Catalog scroll",Panel);var element=scrollObject.gameObject.AddComponent<LayoutElement>();element.flexibleHeight=1;element.minHeight=100;
            Scroll=scrollObject.gameObject.AddComponent<ScrollRect>();Scroll.horizontal=false;Scroll.movementType=ScrollRect.MovementType.Clamped;Scroll.scrollSensitivity=35;
            var viewport=Rect("Viewport",scrollObject);Stretch(viewport);viewport.offsetMax=new Vector2(-12,0);viewport.gameObject.AddComponent<Image>().color=new Color(0,0,0,.05f);viewport.gameObject.AddComponent<RectMask2D>();Scroll.viewport=viewport;
            var track=Rect("Vertical scrollbar",scrollObject);track.anchorMin=new Vector2(1,0);track.anchorMax=Vector2.one;track.pivot=Vector2.one;track.sizeDelta=new Vector2(7,0);
            track.gameObject.AddComponent<Image>().color=new Color(.13f,.16f,.18f);
            var bar=track.gameObject.AddComponent<Scrollbar>();bar.direction=Scrollbar.Direction.BottomToTop;
            var handle=Rect("Handle",track);Stretch(handle);var handleImage=handle.gameObject.AddComponent<Image>();handleImage.color=new Color(.55f,.43f,.63f);bar.handleRect=handle;bar.targetGraphic=handleImage;
            Scroll.verticalScrollbar=bar;Scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            Content=Rect("Content",viewport);Content.anchorMin=new Vector2(0,1);Content.anchorMax=Vector2.one;Content.pivot=new Vector2(.5f,1);Content.sizeDelta=Vector2.zero;
            var list=Content.gameObject.AddComponent<VerticalLayoutGroup>();Configure(list);list.spacing=6;list.padding=new RectOffset(0,6,0,14);
            Content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;Scroll.content=Content;
            Message=Text(Panel,"Нажмите Play в Unity",16,56);Message.color=new Color(.75f,.65f,.88f);
        }
        static RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return go.GetComponent<RectTransform>();}
        static void Stretch(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
        static void Configure(HorizontalOrVerticalLayoutGroup layout){layout.childControlHeight=layout.childControlWidth=true;layout.childForceExpandHeight=false;layout.childForceExpandWidth=true;}
        Transform Row(Transform parent,float height)
        {
            var rect=Rect("Row",parent);rect.gameObject.AddComponent<LayoutElement>().preferredHeight=height;var layout=rect.gameObject.AddComponent<HorizontalLayoutGroup>();Configure(layout);layout.spacing=5;return rect;
        }
        TextMeshProUGUI Text(Transform parent,string value,float size,float height)
        {
            var rect=Rect("Label",parent);var text=rect.gameObject.AddComponent<TextMeshProUGUI>();text.font=Font;text.fontSize=size;text.text=value;text.color=Ink;text.raycastTarget=false;text.textWrappingMode=TextWrappingModes.Normal;
            // Catalog text can wrap after a viewport resize or localization change.
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight=Mathf.Max(height,text.GetPreferredValues(value,360,Mathf.Infinity).y+4);return text;
        }
        Button ActionButton(Transform parent,string value,Action action,float height=40,Sprite icon=null)
        {
            var rect=Rect(value,parent);rect.gameObject.AddComponent<Image>().color=ButtonColor;var button=rect.gameObject.AddComponent<Button>();button.onClick.AddListener(()=>action());
            var element=rect.gameObject.AddComponent<LayoutElement>();element.preferredHeight=height;element.flexibleWidth=1;element.minWidth=0;
            var label=Text(rect,value,17,height);Stretch(label.rectTransform);label.alignment=TextAlignmentOptions.MidlineLeft;label.margin=new Vector4(icon?46:8,0,5,0);
            if(icon){var art=Rect("Icon",rect);art.anchorMin=art.anchorMax=art.pivot=new Vector2(0,.5f);art.anchoredPosition=new Vector2(6,0);art.sizeDelta=new Vector2(34,34);var image=art.gameObject.AddComponent<Image>();image.sprite=icon;image.preserveAspect=true;image.raycastTarget=false;}
            return button;
        }
    }
}
