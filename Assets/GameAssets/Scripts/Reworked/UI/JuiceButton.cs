using PrimeTween;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    [DisallowMultipleComponent]
    public sealed class JuiceButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        [Tooltip("Visual transform to animate. Leave empty to animate the button itself.")]
        public Transform AnimationTarget;
        JuiceAudio feedbackAudio;
        Selectable selectable;
        Transform motionTarget;
        Vector3 rest;
        Tween motion;
        bool hovering, selected, held;

        public static void Bind(Transform root, JuiceAudio feedbackAudio)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true)) Add(button.gameObject, feedbackAudio);
            foreach (var button in root.GetComponentsInChildren<TouchAttackButton>(true)) Add(button.gameObject, feedbackAudio);
        }

        static void Add(GameObject target, JuiceAudio feedbackAudio)
        {
            var feedback = target.GetComponent<JuiceButton>();
            if (!feedback) feedback = target.AddComponent<JuiceButton>();
            feedback.feedbackAudio = feedbackAudio;
        }

        void Awake()
        {
            motionTarget = AnimationTarget ? AnimationTarget : transform;
            rest = motionTarget.localScale;
            selectable = GetComponent<Selectable>();
        }

        bool Available => !selectable || selectable.IsInteractable();

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovering = true;
            if (!Available) return;
            if (feedbackAudio && (eventData is ExtendedPointerEventData extended ?
                extended.pointerType == UIPointerType.MouseOrPen : eventData.pointerId < 0))
                feedbackAudio.Play(JuiceSound.Hover, .25f);
            Animate();
        }

        public void OnPointerExit(PointerEventData eventData) { hovering = false; Animate(); }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Available || eventData.button != PointerEventData.InputButton.Left) return;
            held = true;
            if (feedbackAudio) feedbackAudio.Play(JuiceSound.Click, .38f);
            Animate();
        }

        public void OnPointerUp(PointerEventData eventData) { held = false; Animate(); }
        public void OnSelect(BaseEventData eventData) { selected = true; Animate(); }
        public void OnDeselect(BaseEventData eventData) { selected = false; Animate(); }

        public void OnSubmit(BaseEventData eventData)
        {
            if (!Available || !isActiveAndEnabled) return;
            if (feedbackAudio) feedbackAudio.Play(JuiceSound.Click, .38f);
            motionTarget.localScale = rest * .94f;
            Animate();
        }

        void Animate()
        {
            if (!isActiveAndEnabled) return;
            if (motion.isAlive) motion.Stop();
            float scale = !Available ? 1 : held ? .94f : hovering || selected ? 1.04f : 1;
            motion = Tween.Scale(motionTarget, rest * scale, held ? .07f : .16f, Ease.OutCubic, useUnscaledTime: true);
        }

        void OnDisable()
        {
            if (motion.isAlive) motion.Stop();
            if (motionTarget) motionTarget.localScale = rest;
            hovering = selected = held = false;
        }
    }
}
