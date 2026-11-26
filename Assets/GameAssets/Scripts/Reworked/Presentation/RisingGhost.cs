using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace LittleLich.Reworked
{
    public sealed class RisingGhost : MonoBehaviour
    {
        const float Duration = 1.2f;
        const float RiseDistance = 2.6f;
        SpriteRenderer sprite;
        Vector3 origin, spriteOffset;
        Color tint;
        float elapsed;
        PlayableGraph animationGraph;

        void Awake()
        {
            sprite = GetComponentInChildren<SpriteRenderer>();
            if (!sprite)
            {
                Destroy(gameObject);
                return;
            }

            origin = transform.position;
            spriteOffset = sprite.transform.localPosition;
            tint = sprite.color;
            sprite.sortingOrder = 400;
            if (TryGetComponent<Animator>(out var animator)) animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        internal void PlaySpriteAnimation(AnimationClip clip)
        {
            animationGraph = PlayableGraph.Create("Death ghost");
            animationGraph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);
            var output = AnimationPlayableOutput.Create(animationGraph, "Sprite frames", GetComponent<Animator>());
            output.SetSourcePlayable(AnimationClipPlayable.Create(animationGraph, clip));
            animationGraph.Play();
            animationGraph.Evaluate(0);
        }

        void OnDestroy()
        {
            if (animationGraph.IsValid()) animationGraph.Destroy();
        }

        void LateUpdate()
        {
            if (!sprite) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, .1f);
            float progress = Mathf.Clamp01(elapsed / Duration);
            // The original clips also animate position and opacity. Keep their sprite frames.
            if (sprite.transform != transform) sprite.transform.localPosition = spriteOffset;
            transform.position = origin + Vector3.up * (RiseDistance * progress * (2 - progress));
            tint.a = .78f * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, 1, progress)));
            sprite.color = tint;
            if (progress >= 1) Destroy(gameObject);
        }
    }
}
