using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Pool;

namespace LittleLich.Reworked
{
    public sealed class WeaponVfxPool : MonoBehaviour
    {
        ObjectPool<WeaponSpriteEffect> pool;
        readonly HashSet<WeaponSpriteEffect> active = new HashSet<WeaponSpriteEffect>();
        void Awake()
        {
            pool = new ObjectPool<WeaponSpriteEffect>(() =>
            {
                var go = new GameObject("Weapon sprite effect", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                var effect = go.AddComponent<WeaponSpriteEffect>(); effect.SetPool(this); return effect;
            }, effect => { effect.gameObject.SetActive(true); active.Add(effect); },
            effect => { active.Remove(effect); effect.gameObject.SetActive(false); },
            effect => { if(effect) Destroy(effect.gameObject); }, true, 16, 64);
        }
        public void Emit(WeaponVfxLibrary.Entry entry, Vector2 position, float size, Color color, Vector2 direction, float growth, int order, Vector2 drift)
        {
            // A crowded battle should not allocate an unbounded number of impact flashes.
            if (active.Count >= 64) return;
            var effect = pool.Get(); var renderer = effect.GetComponent<SpriteRenderer>();
            renderer.sprite = entry.Sprite; renderer.color = color; renderer.sortingOrder = order;
            effect.name = "VFX " + entry.Id;
            effect.transform.position = position;
            effect.transform.rotation = direction == Vector2.zero ? Quaternion.identity : Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            effect.transform.localScale = Vector3.one * ((size > 0 ? size : entry.WorldSize) / Mathf.Max(entry.Sprite.bounds.size.x, entry.Sprite.bounds.size.y));
            effect.Initialize(renderer, entry.Lifetime, growth, drift);
        }
        public void Release(WeaponSpriteEffect effect) { if (active.Contains(effect)) pool.Release(effect); }
        public void Clear()
        {
            foreach (var effect in active.ToArray()) if(effect) pool.Release(effect);
            active.Clear(); pool?.Clear();
        }
        void OnDestroy() { pool?.Clear(); }
    }
}
