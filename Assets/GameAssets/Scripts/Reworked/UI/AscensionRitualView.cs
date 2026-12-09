using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace LittleLich.Reworked
{
    public sealed class AscensionRitualView:MonoBehaviour
    {
        AscensionRitual ritual;ArenaSession session;GameObject canvas;TMP_Text status,credits;Image bar;
        public void Initialize(AscensionRitual owner,ArenaSession arena)
        {
            ritual=owner;session=arena;var hud=FindFirstObjectByType<ArenaHud>();
            canvas=new GameObject("Ascension presentation",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var c=canvas.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=100;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            var panel=new GameObject("Ritual panel",typeof(RectTransform),typeof(Image));panel.transform.SetParent(canvas.transform,false);
            var pr=panel.GetComponent<RectTransform>();pr.anchorMin=pr.anchorMax=new Vector2(.5f,1);pr.pivot=new Vector2(.5f,1);pr.anchoredPosition=new Vector2(0,-16);pr.sizeDelta=new Vector2(750,140);
            var plate=panel.GetComponent<Image>();var source=hud.Wave.GetComponentInParent<Image>();if(source){plate.sprite=source.sprite;plate.type=Image.Type.Sliced;}plate.color=new Color(.08f,.06f,.13f,.94f);plate.raycastTarget=false;
            status=Text("Ritual",canvas.transform,hud.Wave.font,new Vector2(0,-30),new Vector2(720,80),30,new Vector2(.5f,1));
            var background=new GameObject("Progress",typeof(RectTransform),typeof(Image));background.transform.SetParent(canvas.transform,false);
            var rect=background.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,-132);rect.sizeDelta=new Vector2(420,10);background.GetComponent<Image>().color=new Color(.1f,.07f,.15f,.9f);
            var fill=new GameObject("Fill",typeof(RectTransform),typeof(Image));fill.transform.SetParent(background.transform,false);bar=fill.GetComponent<Image>();bar.color=new Color(.7f,.25f,1);bar.raycastTarget=false;
            var fr=fill.GetComponent<RectTransform>();fr.anchorMin=Vector2.zero;fr.anchorMax=Vector2.one;fr.offsetMin=fr.offsetMax=Vector2.zero;fr.pivot=new Vector2(0,.5f);
            var cover=new GameObject("Credits",typeof(RectTransform),typeof(Image));cover.transform.SetParent(canvas.transform,false);
            var cr=cover.GetComponent<RectTransform>();cr.anchorMin=Vector2.zero;cr.anchorMax=Vector2.one;cr.offsetMin=cr.offsetMax=Vector2.zero;cover.GetComponent<Image>().color=new Color(.035f,.02f,.06f,.97f);
            credits=Text("Credit",cover.transform,hud.Wave.font,Vector2.zero,new Vector2(1200,250),54,new Vector2(.5f,.5f));credits.text="made by mihail exe";cover.SetActive(false);
        }
        static TMP_Text Text(string name,Transform parent,TMP_FontAsset font,Vector2 position,Vector2 size,float fontSize,Vector2 anchor)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);var text=go.GetComponent<TextMeshProUGUI>();text.font=font;text.fontSize=fontSize;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.color=new Color(.9f,.8f,1);
            var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=anchor;r.pivot=anchor;r.sizeDelta=size;r.anchoredPosition=position;return text;
        }
        void Update()
        {
            if(!ritual)return;
            credits.transform.parent.gameObject.SetActive(ritual.Credits);
            if(ritual.Completed){status.text=ReworkedText.Get("ritual.ascended");bar.transform.localScale=Vector3.one;}
            else if(ritual.Boss)
            {
                status.text=ReworkedText.Get("ritual.guardian")+"\n"+Mathf.CeilToInt(ritual.Boss.Vitals.Health)+" / "+Mathf.CeilToInt(ritual.Boss.Vitals.MaxHealth);
                bar.transform.localScale=new Vector3(ritual.Boss.Vitals.Health/ritual.Boss.Vitals.MaxHealth,1,1);
            }
            else
            {
                status.text=ReworkedText.Get(ritual.Inside?"ritual.hold":"ritual.enter")+"\n"+Mathf.FloorToInt(ritual.Progress)+" / "+Mathf.CeilToInt(ritual.Balance.RitualSeconds)+" "+ReworkedText.Get("ritual.seconds");
                bar.transform.localScale=new Vector3(ritual.Progress/ritual.Balance.RitualSeconds,1,1);
            }
        }
        void OnDestroy(){if(canvas)Destroy(canvas);}
    }
}
