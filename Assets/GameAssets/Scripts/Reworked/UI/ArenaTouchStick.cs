using UnityEngine;
using UnityEngine.EventSystems;
namespace LittleLich.Reworked
{
    public sealed class ArenaTouchStick : MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler
    {
        public ArenaPlayerInput Input;
        public RectTransform Handle;
        int activePointer=int.MinValue;
        public void OnPointerDown(PointerEventData data) {if(activePointer!=int.MinValue)return;activePointer=data.pointerId;OnDrag(data);}
        public void OnDrag(PointerEventData data)
        {
            if(data.pointerId!=activePointer)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,data.position,data.pressEventCamera,out var point);
            Input.TouchMove=Vector2.ClampMagnitude(point/60,1);Handle.anchoredPosition=Input.TouchMove*45;
        }
        public void OnPointerUp(PointerEventData data) {if(data.pointerId!=activePointer)return;activePointer=int.MinValue;Input.TouchMove=Vector2.zero;Handle.anchoredPosition=Vector2.zero;}
        void OnDisable() {if(Input)Input.TouchMove=Vector2.zero;activePointer=int.MinValue;}
    }
}
