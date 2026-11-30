using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    public sealed class TutorialOverlayView : MonoBehaviour
    {
        public GameObject Panel;
        public TMP_Text Title,Hint;
        public Button Retry,AcknowledgeButton;
        public Sprite MarkerSprite;
        public TutorialArrowView ArrowPrefab;
        public bool PauseForNewInstruction=true;
        public float PanelWidth=600,PanelHeight=76,TopMargin=16,DeathFeedbackSeconds=.75f;
        readonly List<TutorialArrowView> arrows=new List<TutorialArrowView>(4);
        readonly HashSet<string> read=new HashSet<string>();
        ArenaSession session;
        ArenaHud hud;
        WeaponInventoryView inventory;
        RewardResultView result;
        SpriteRenderer marker;
        int revision=-1,arrowCount;
        string instruction;
        public bool Reading=>session&&session.TutorialReading;
        public string Instruction=>instruction;
        void Start()
        {
            hud=GetComponentInParent<ArenaHud>();session=hud.Session;
            inventory=hud.GetComponentInChildren<WeaponInventoryView>(true);result=hud.GetComponentInChildren<RewardResultView>(true);
            Retry.onClick.AddListener(()=>session.Tutorial?.RestartLesson());AcknowledgeButton.onClick.AddListener(Acknowledge);
            JuiceButton.Bind(transform,JuiceAudio.On(session.gameObject));
        }
        public void Acknowledge(){if(session)session.SetTutorialReading(false);}
        void Update()
        {
            if(!session)return;
            arrowCount=0;
            var tutorial=session.Tutorial;
            bool active=session.Training&&!session.Paused&&session.Player.Vitals.Alive;
            bool modal=session.InventoryModal||session.Shadow.IsModal;
            Panel.SetActive(active&&!modal);
            if(marker)marker.enabled=active&&!modal&&tutorial.Goal==TutorialGoal.MoveAndAttack&&!tutorial.HasMoved;
            if(!active){Acknowledge();HideUnusedArrows();return;}
            if(modal){Acknowledge();ModalArrows();HideUnusedArrows();return;}
            if(revision!=tutorial.LessonRevision){revision=tutorial.LessonRevision;read.Clear();instruction=null;}
            string previous=revision==tutorial.LessonRevision?instruction:null;
            string next=tutorial.HintKey;
            if(next=="tutorial.switchWeapon"&&(!inventory||!inventory.IsOpen))next="tutorial.inventory";
            if(next=="tutorial.wheel"&&inventory&&inventory.IsOpen)next="tutorial.closeInventory";
            instruction=PauseForNewInstruction&&!string.IsNullOrEmpty(previous)&&next!=previous&&Time.unscaledTime-tutorial.LastEnemyDeathAt<DeathFeedbackSeconds?previous:next;
            if(read.Add(instruction)&&PauseForNewInstruction)session.SetTutorialReading(true);
            bool touch=session.Player.GetComponent<ArenaPlayerInput>().UsingTouch;
            Hint.text=ReworkedText.Get(instruction+(touch?".touch":""));
            Title.gameObject.SetActive(false);
            AcknowledgeButton.gameObject.SetActive(Reading);Retry.gameObject.SetActive(!Reading&&tutorial.NeedsRetry);
            bool action=Reading||Retry.gameObject.activeSelf;
            var rect=(RectTransform)Panel.transform;var root=(RectTransform)transform;
            float available=root.rect.width-(inventory&&inventory.IsOpen?442:0);
            float width=Mathf.Min(PanelWidth,available-32);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);
            rect.sizeDelta=new Vector2(width,PanelHeight);
            rect.anchoredPosition=new Vector2((available-root.rect.width)*.5f,-(available<1240?154:TopMargin));
            Hint.rectTransform.sizeDelta=new Vector2(width-(action?128:32),PanelHeight-14);
            Hint.rectTransform.anchoredPosition=new Vector2(action?-46:0,-PanelHeight*.5f);
            foreach(var button in new[]{AcknowledgeButton,Retry})((RectTransform)button.transform).anchoredPosition=new Vector2(width*.5f-58,-PanelHeight*.5f);
            PointAtLesson(tutorial,touch);
            HideUnusedArrows();
        }
        TutorialArrowView NextArrow()
        {
            if(!ArrowPrefab)return null;
            if(arrowCount==arrows.Count)arrows.Add(Instantiate(ArrowPrefab,transform));
            return arrows[arrowCount++];
        }
        void World(Transform target,float offset=.9f){if(target)NextArrow()?.World(target,Vector3.up*offset);}
        void Ui(Component target){if(target&&target.gameObject.activeInHierarchy)NextArrow()?.Ui((RectTransform)target.transform);}
        void Enemy(){UnitActor best=null;float distance=float.MaxValue;foreach(var u in session.Units)if(u&&u.Team==Allegiance.Enemy&&u.Vitals.Alive){float d=Vector2.Distance(u.transform.position,session.Player.transform.position);if(d<distance){best=u;distance=d;}}if(best)World(best.transform);}
        void Corpses()
        {
            int shown=0;foreach(var u in session.Units)if(u&&u.Corpse){World(u.transform,.45f);if(++shown>=2)break;}
        }
        void ModalArrows()
        {
            switch(session.Shadow.State)
            {
                case ArenaShop.Stage.Open:Ui(hud.Wheel.Spin);break;
                case ArenaShop.Stage.Result:if(result)Ui(result.Claim);break;
                case ArenaShop.Stage.ChoosingSlot:Ui(hud.SlotOne);Ui(hud.SlotTwo);break;
            }
        }
        void PointAtLesson(TutorialDirector tutorial,bool touch)
        {
            switch(instruction)
            {
                case "tutorial.move":
                    if(!marker)
                    {
                        var go=new GameObject("Tutorial movement marker",typeof(SpriteRenderer));go.transform.SetParent(session.Effects.Root,false);
                        marker=go.GetComponent<SpriteRenderer>();marker.sprite=MarkerSprite;marker.sortingOrder=90;
                        if(MarkerSprite)go.transform.localScale=Vector3.one*(.7f/Mathf.Max(MarkerSprite.bounds.size.x,MarkerSprite.bounds.size.y));
                    }
                    marker.transform.position=tutorial.MoveMarker;marker.color=new Color(1,.8f,.35f);
                    NextArrow()?.Point((Vector3)tutorial.MoveMarker+Vector3.up*.4f);break;
                case "tutorial.attack":Enemy();Ui(touch?(Component)hud.Attack:hud.Compact.Primary);break;
                case "tutorial.makeCorpse":case "tutorial.makeCorpses":case "tutorial.army":case "tutorial.finishFight":case "tutorial.knight":Enemy();break;
                case "tutorial.approachCorpse":Corpses();break;
                case "tutorial.q":case "tutorial.e":Corpses();Ui(hud.Compact.SummonButtons[instruction=="tutorial.q"?0:1]);break;
                case "tutorial.secondary":Enemy();Ui(touch?(Component)hud.Cast:hud.Compact.Secondary);break;
                case "tutorial.inventory":if(inventory)Ui(inventory.Open);break;
                case "tutorial.switchWeapon":
                    var equipment=session.Player.GetComponent<StaffEquipment>();
                    if(inventory)for(int i=0;i<equipment.Slots.Length;i++)if(i!=equipment.EquippedSlot&&equipment.Slots[i]){Ui(inventory.Slots[i]);break;}break;
                case "tutorial.closeInventory":if(inventory)Ui(inventory.Close);break;
                case "tutorial.wheel":Ui(hud.Wheel.Spin);break;
                case "tutorial.portal":World(session.Rooms.Portal.transform,2.8f);if(touch)Ui(hud.Interact);break;
                case "tutorial.retryNeeded":Ui(Retry);break;
            }
        }
        void HideUnusedArrows(){for(int i=arrowCount;i<arrows.Count;i++)if(arrows[i])arrows[i].gameObject.SetActive(false);}
        void OnDisable(){Acknowledge();if(marker)marker.enabled=false;foreach(var arrow in arrows)if(arrow)arrow.gameObject.SetActive(false);}
    }
}
