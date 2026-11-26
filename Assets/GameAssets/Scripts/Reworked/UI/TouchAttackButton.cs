using UnityEngine;
using UnityEngine.EventSystems;

namespace LittleLich.Reworked
{
    public sealed class TouchAttackButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public ArenaPlayerInput Input { private get; set; }
        int? pointer;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Input || pointer.HasValue) return;
            pointer = eventData.pointerId;
            Input.TouchPrimaryHeld = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == pointer) OnDisable();
        }

        void OnDisable()
        {
            pointer = null;
            if (Input) Input.TouchPrimaryHeld = false;
        }
    }
}
