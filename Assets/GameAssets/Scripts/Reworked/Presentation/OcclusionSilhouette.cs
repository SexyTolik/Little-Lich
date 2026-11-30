using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class OcclusionSilhouette : MonoBehaviour
    {
        static readonly System.Collections.Generic.List<OcclusionSilhouette> masks = new();
        static Material unitMaterial, maskMaterial;
        UnitActor actor;
        [SerializeField] SpriteRenderer source;
        SpriteRenderer overlay;
        [SerializeField] bool mask;

        public static void AddMask(SpriteRenderer sprite)
        {
            if (sprite.GetComponent<OcclusionSilhouette>()) return;
            var marker = sprite.gameObject.AddComponent<OcclusionSilhouette>();
            marker.source = sprite;
            marker.mask = true;
        }

        void Start()
        {
            if (!source)
            {
                actor = GetComponent<UnitActor>();
                if (actor) source = actor.Graphics;
                else { source = GetComponent<SpriteRenderer>(); mask = true; }
            }
            if (!source) { enabled = false; return; }
            if (!unitMaterial) unitMaterial = new Material(Resources.Load<Shader>("OccludedUnit"));
            if (!maskMaterial) maskMaterial = new Material(Resources.Load<Shader>("OccluderMask"));
            var go = new GameObject(mask ? "Occluder Mask" : "Occluded Silhouette");
            go.transform.SetParent(source.transform, false);
            overlay = go.AddComponent<SpriteRenderer>();
            overlay.sharedMaterial = mask ? maskMaterial : unitMaterial;
            overlay.sortingOrder = mask ? 550 : 560;
            if (mask) masks.Add(this);
        }

        void LateUpdate()
        {
            if (!overlay || !source) return;
            overlay.enabled = source.enabled && source.gameObject.activeInHierarchy &&
                (mask || (actor.Vitals != null && actor.Vitals.Alive && !actor.HiddenByRoom && source.color.a > .01f));
            if (!mask && overlay.enabled)
            {
                overlay.enabled = false;
                foreach (var obstacle in masks)
                {
                    if (!obstacle || !obstacle.isActiveAndEnabled || !obstacle.source) continue;
                    if (obstacle.source.sortingOrder <= source.sortingOrder ||
                        !obstacle.source.bounds.Intersects(source.bounds)) continue;
                    overlay.enabled = true;
                    break;
                }
            }
            overlay.sprite = source.sprite;
            overlay.flipX = source.flipX;
            overlay.flipY = source.flipY;
            overlay.color = mask ? Color.white : actor.Team == Allegiance.Enemy ?
                new Color(1, .12f, .16f, .8f) : new Color(.7f, .25f, 1, .8f);
        }

        void OnDestroy()
        {
            if (mask) masks.Remove(this);
        }
    }
}
