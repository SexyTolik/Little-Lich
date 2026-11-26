using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    public sealed class WeaponLabHud : MonoBehaviour
    {
        public WeaponLab Lab;
        public TMP_FontAsset Font;
        TextMeshProUGUI description,resources,targets,message;
        readonly UnityEngine.UI.Button[] weaponButtons=new UnityEngine.UI.Button[12];
        void Start()
        {
            var go=new GameObject("Weapon lab HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(transform,false);
            var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=10000;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            if(!EventSystem.current)new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            var left=Panel(go.transform,"Catalogue",new Vector2(0,1),new Vector2(16,-16),new Vector2(330,868));
            Label(left,"АРСЕНАЛ · 12 ВИДОВ",24,34);Label(left,"Смена оружия без выпадения.\nПерезарядки при смене сохраняются.",16,48);
            for(int i=0;i<Lab.Weapons.Length;i++)
            {
                int index=i;var definition=Lab.Weapons[i];var button=Button(left,(i+1)+". "+definition.DisplayName,()=>Lab.Select(index),46);weaponButtons[i]=button;
                var icon=new GameObject("Atlas icon",typeof(RectTransform),typeof(UnityEngine.UI.Image));icon.transform.SetParent(button.transform,false);var rect=icon.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(0,.5f);rect.pivot=new Vector2(0,.5f);rect.anchoredPosition=new Vector2(8,0);rect.sizeDelta=new Vector2(35,35);icon.GetComponent<UnityEngine.UI.Image>().sprite=definition.Sprite;icon.GetComponent<UnityEngine.UI.Image>().preserveAspect=true;icon.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;
                button.GetComponentInChildren<TextMeshProUGUI>().margin=new Vector4(44,0,4,0);
            }
            Label(left,"WASD — движение · мышь — прицел\nЛКМ — атака 1 · ПКМ — атака 2\nQ / E — обычный призыв · F — подбор\nEsc — пауза",16,90);
            var right=Panel(go.transform,"Inspector",new Vector2(1,1),new Vector2(-16,-16),new Vector2(380,868));
            Label(right,"ЛАБОРАТОРИЯ ОРУЖИЯ",24,34);resources=Label(right,"",19,100);description=Label(right,"",18,240);
            Button(right,"Восстановить HP и ману",()=>Lab.Refill());
            Button(right,"Пересоздать цели и союзников",()=>Lab.ResetRoom());
            Button(right,"Включить / выключить AI",()=>Lab.ToggleBrains());
            Button(right,"Ранить игрока и армию на 40%",()=>Lab.DamageParty());
            Button(right,"Создать 5 трупов для призыва",()=>Lab.MakeCorpses());
            var row=Panel(go.transform,"Attack buttons",new Vector2(.5f,0),new Vector2(0,18),new Vector2(780,120));
            var buttons=new GameObject("Row",typeof(RectTransform),typeof(HorizontalLayoutGroup),typeof(LayoutElement));buttons.transform.SetParent(row,false);buttons.GetComponent<LayoutElement>().preferredHeight=44;buttons.GetComponent<HorizontalLayoutGroup>().spacing=8;
            Button(buttons.transform,"Атака 1 · ЛКМ",()=>Lab.Equipment.Melee());Button(buttons.transform,"Атака 2 · ПКМ",()=>Lab.Equipment.Cast());
            message=Label(row,"",16,38);
            targets=Label(right,"",15,150);
        }
        void Update()
        {
            if(!Lab.Ready||!resources)return;
            var hp=Lab.Session.Player.Vitals;var staff=Lab.Equipment.Current;
            resources.text=$"HP {hp.Health:0.0}/{hp.MaxHealth:0}\nМана {hp.Mana:0.0}/{hp.MaxMana:0.0} · реген {hp.ManaRegen+hp.ManaRegenBonus:0.0}/с\nМана атак: {Lab.Equipment.PrimaryManaCost:0.##} / {Lab.Equipment.SecondaryManaCost:0.##}\nКД атак: {Lab.Equipment.PrimaryRemaining:0.0} / {Lab.Equipment.SpellRemaining:0.0} с";
            description.text=staff.DisplayName+"\n\n"+staff.Description;
            var buffer=new StringBuilder(Lab.FreezeBrains?"AI: заморожен\n":"AI: активен\n");
            foreach(var unit in Lab.Session.Units)
            {
                if(!unit||!unit.Vitals.Alive||unit.Team==Allegiance.Player)continue;
                buffer.Append(unit.Team==Allegiance.Enemy?"Враг":unit.Definition.DisplayName).Append(": ").Append(unit.Vitals.Health.ToString("0.0")).Append(" HP");
                if(unit.Statuses.Poisoned)buffer.Append(" · ЯД");if(unit.Statuses.BirdStacks>0)buffer.Append(" · ПТИЦЫ ").Append(unit.Statuses.BirdStacks);if(unit.Statuses.SpeedMultiplier<1)buffer.Append(" · МЕДЛЕННО");if(unit.Statuses.DamageTakenMultiplier>1)buffer.Append(" · БРОНЯ ↓");buffer.AppendLine();
            }
            targets.text=buffer.ToString();message.text=Lab.Session.Paused?"ПАУЗА · Esc — продолжить":Lab.Session.Message;
            for(int i=0;i<weaponButtons.Length;i++)if(weaponButtons[i])weaponButtons[i].GetComponent<UnityEngine.UI.Image>().color=i==Lab.Selected?new Color(.35f,.4f,.22f):new Color(.14f,.25f,.24f);
        }
        Transform Panel(Transform parent,string name,Vector2 anchor,Vector2 position,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(VerticalLayoutGroup));go.transform.SetParent(parent,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=anchor;rect.anchoredPosition=position;rect.sizeDelta=size;go.GetComponent<UnityEngine.UI.Image>().color=new Color(.045f,.065f,.085f,.96f);
            var layout=go.GetComponent<VerticalLayoutGroup>();layout.padding=new RectOffset(14,14,12,12);layout.spacing=7;layout.childControlHeight=layout.childControlWidth=true;layout.childForceExpandHeight=false;return go.transform;
        }
        TextMeshProUGUI Label(Transform parent,string value,float size,float height)
        {
            var go=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI),typeof(LayoutElement));go.transform.SetParent(parent,false);var text=go.GetComponent<TextMeshProUGUI>();text.font=Font;text.fontSize=size;text.text=value;text.color=new Color(.92f,.9f,.8f);text.raycastTarget=false;text.textWrappingMode=TextWrappingModes.Normal;go.GetComponent<LayoutElement>().preferredHeight=height;return text;
        }
        UnityEngine.UI.Button Button(Transform parent,string value,Action action,float height=38)
        {
            var go=new GameObject(value,typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.Button),typeof(LayoutElement));go.transform.SetParent(parent,false);go.GetComponent<UnityEngine.UI.Image>().color=new Color(.14f,.25f,.24f);go.GetComponent<LayoutElement>().preferredHeight=height;go.GetComponent<LayoutElement>().flexibleWidth=1;
            var button=go.GetComponent<UnityEngine.UI.Button>();button.onClick.AddListener(()=>action());var text=Label(go.transform,value,17,height);text.alignment=TextAlignmentOptions.MidlineLeft;var rect=text.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(8,0);rect.offsetMax=new Vector2(-4,0);return button;
        }
    }
}
