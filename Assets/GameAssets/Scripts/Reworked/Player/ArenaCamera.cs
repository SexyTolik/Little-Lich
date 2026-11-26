using PrimeTween;
using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class ArenaCamera : MonoBehaviour
    {
        public Transform Target;
        Vector2 follow;
        bool initialized;
        float shake;
        Tween shakeTween;

        public void Impact(float strength)
        {
            if (strength <= 0 || (shakeTween.isAlive && shake > strength)) return;
            if (shakeTween.isAlive) shakeTween.Stop();
            shake = strength;
            shakeTween = Tween.Custom(this, strength, 0f, .21f, (camera, value) => camera.shake = value,
                Ease.OutQuad, useUnscaledTime: true);
        }

        void LateUpdate()
        {
            if(!Target) return;
            Vector2 target = Target.position;
            if (!initialized || (target - follow).sqrMagnitude > 9)
            {
                follow = target;
                initialized = true;
            }
            else follow = Vector2.Lerp(follow, target, 1 - Mathf.Exp(-22 * Time.deltaTime));
            float time = Time.unscaledTime * 95;
            Vector2 position = follow + shake * new Vector2(Mathf.Sin(time), Mathf.Sin(time * .73f + 1));
            transform.position = new Vector3(Mathf.Round(position.x * 16) / 16, Mathf.Round(position.y * 16) / 16, -10);
        }

        void OnDisable()
        {
            if (shakeTween.isAlive) shakeTween.Stop();
            shake = 0;
            initialized = false;
        }
    }
}
