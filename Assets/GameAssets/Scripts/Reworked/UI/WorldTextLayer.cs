using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace LittleLich.Reworked
{
    public sealed class WorldTextLayer : MonoBehaviour
    {
        void OnDisable(){foreach(var label in GetComponentsInChildren<TMP_Text>(true))PrimeTween.Tween.StopAll(label);}
        public TextMeshProUGUI LabelPrefab;
        public float InteractionFontSize=20,DamageFontSize=22,EmphaticDamageFontSize=28;
        void Awake()
        {
            var canvas=GetComponent<Canvas>();if(!canvas)canvas=gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.overrideSorting=true;canvas.sortingOrder=-1;canvas.pixelPerfect=true;
            canvas.additionalShaderChannels=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.Normal|AdditionalCanvasShaderChannels.Tangent;
            transform.localScale=Vector3.one;
        }
        public TextMeshProUGUI CreateLabel(TMP_FontAsset font,Vector2 size,float fontSize)
        {
            TextMeshProUGUI label;
            if(LabelPrefab)label=Instantiate(LabelPrefab,transform);
            else
            {
                var go=new GameObject("World label",typeof(RectTransform));go.transform.SetParent(transform,false);
                label=go.AddComponent<TextMeshProUGUI>();
            }
            var rect=label.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=size;
            if(!LabelPrefab||!label.font)label.font=font;label.fontSize=fontSize;label.enableAutoSizing=false;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
            return label;
        }
        internal static WorldTextLayer FindOrCreate()
        {
            var existing=FindFirstObjectByType<WorldTextLayer>();if(existing)return existing;
            var go=new GameObject("Native world text",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=-1;canvas.pixelPerfect=true;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=1;
            return go.AddComponent<WorldTextLayer>();
        }
    }
}
