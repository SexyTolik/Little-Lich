using PrimeTween;
using TMPro;
using UnityEngine;
namespace LittleLich.Reworked
{
    // Keep the anchor and its motion in world space, but draw glyphs after the pixel camera.
    [DefaultExecutionOrder(600)]
    public sealed class WorldTextLabel : MonoBehaviour
    {
        public TMP_Text Text { get; private set; }
        public bool FollowScale;
        RectTransform root;
        Camera camera;
        Canvas canvas;
        public static WorldTextLabel Create(GameObject anchor,TMP_FontAsset font,Vector2 size,float fontSize,bool followScale=false)
        {
            var view=anchor.AddComponent<WorldTextLabel>();var layer=WorldTextLayer.FindOrCreate();
            view.root=(RectTransform)layer.transform;view.canvas=layer.GetComponentInParent<Canvas>();view.camera=Camera.main;view.FollowScale=followScale;
            view.Text=layer.CreateLabel(font,size,fontSize);return view;
        }
        void LateUpdate()
        {
            if(!Text||!root||!camera)return;
            Vector3 screen=camera.WorldToScreenPoint(transform.position);
            bool visible=screen.z>0;Text.gameObject.SetActive(visible);if(!visible)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,screen,null,out var local);
            Text.rectTransform.anchoredPosition=RectTransformUtility.PixelAdjustPoint(local,root,canvas);
            Text.rectTransform.localScale=Vector3.one*(FollowScale?transform.localScale.x:1);
        }
        void OnEnable(){if(Text)Text.gameObject.SetActive(true);}
        void OnDisable(){if(Text){Tween.StopAll(Text);Text.gameObject.SetActive(false);}}
        void OnDestroy(){if(Text){Tween.StopAll(Text);Destroy(Text.gameObject);}}
    }
}
