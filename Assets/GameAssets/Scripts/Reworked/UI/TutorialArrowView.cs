using UnityEngine;

namespace LittleLich.Reworked
{
    [DefaultExecutionOrder(500)]
    public sealed class TutorialArrowView : MonoBehaviour
    {
        public float BounceHeight=7, BounceSpeed=4.5f, Gap=7;
        public RectTransform InstructionPanel { get; set; }
        RectTransform rect,root,targetUi;
        Transform targetWorld;
        Vector3 point,worldOffset;
        bool fixedPoint;
        Canvas canvas;
        Camera worldCamera;
        readonly Vector3[] corners=new Vector3[4];
        void Awake(){rect=(RectTransform)transform;root=(RectTransform)transform.parent;canvas=GetComponentInParent<Canvas>().rootCanvas;worldCamera=Camera.main;}
        public void World(Transform target,Vector3 offset){targetWorld=target;worldOffset=offset;targetUi=null;fixedPoint=false;gameObject.SetActive(target);}
        public void Point(Vector3 value){point=value;targetWorld=null;targetUi=null;fixedPoint=true;gameObject.SetActive(true);}
        public void Ui(RectTransform target){targetUi=target;targetWorld=null;fixedPoint=false;gameObject.SetActive(target&&target.gameObject.activeInHierarchy);}
        void LateUpdate()
        {
            Vector2 screen;
            if(targetUi)
            {
                if(!targetUi.gameObject.activeInHierarchy)return;
                targetUi.GetWorldCorners(corners);
                var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                screen=RectTransformUtility.WorldToScreenPoint(camera,(corners[1]+corners[2])*.5f);
            }
            else
            {
                if(!worldCamera)return;
                var world=fixedPoint?point:targetWorld?targetWorld.position+worldOffset:point;
                var projected=worldCamera.WorldToScreenPoint(world);if(projected.z<0)return;screen=projected;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,screen,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out var local);
            local.x=Mathf.Clamp(local.x,root.rect.xMin+22,root.rect.xMax-22);
            local.y=Mathf.Clamp(local.y+Gap,root.rect.yMin+8,root.rect.yMax-64);
            float pulse=1+.055f*Mathf.Sin(Time.unscaledTime*BounceSpeed);rect.localScale=new Vector3(pulse,pulse,1);
            local+=Vector2.up*(BounceHeight*(.5f+.5f*Mathf.Sin(Time.unscaledTime*BounceSpeed)));
            if(InstructionPanel&&InstructionPanel.gameObject.activeInHierarchy)
            {
                InstructionPanel.GetWorldCorners(corners);
                Vector2 min=root.InverseTransformPoint(corners[0]),max=root.InverseTransformPoint(corners[2]);
                float halfWidth=rect.rect.width*pulse*.5f,height=rect.rect.height*pulse;
                if(local.x+halfWidth>min.x&&local.x-halfWidth<max.x&&local.y+height>min.y-8&&local.y<max.y+8)
                    local.y=min.y-height-8;
            }
            rect.anchoredPosition=local;
        }
    }
}
