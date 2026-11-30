using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class InteractionBeacon : MonoBehaviour
    {
        public Sprite Icon;
        public string LabelKey;
        public Color Tint=new Color(1,.8f,.4f);
        SpriteRenderer graphics;
        TMPro.TMP_Text label;
        Vector3 rest;
        void Start()
        {
            var go=new GameObject("Interaction icon",typeof(SpriteRenderer));go.transform.SetParent(transform,false);graphics=go.GetComponent<SpriteRenderer>();graphics.sprite=Icon;graphics.sortingOrder=490;
            rest=new Vector3(0,1,0);if(Icon)go.transform.localScale=Vector3.one*(.45f/Mathf.Max(Icon.bounds.size.x,Icon.bounds.size.y));
            graphics.color=Tint;
            var title=new GameObject("Interaction label");title.transform.SetParent(transform,false);title.transform.localPosition=new Vector3(0,1.4f,0);
            var hud=FindAnyObjectByType<ArenaHud>();var font=hud?hud.Font:TMPro.TMP_Settings.defaultFontAsset;label=WorldTextLabel.Create(title,font,new Vector2(250,34),WorldTextLayer.FindOrCreate().InteractionFontSize).Text;label.color=Tint;
        }
        void LateUpdate(){if(graphics)graphics.transform.localPosition=rest+Vector3.up*(Mathf.Sin(Time.unscaledTime*3)*.05f);if(label)label.text=ReworkedText.Get(LabelKey);}
    }
}
