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
        ObjectPool<PlayerMeleeTrail> meleePool;
        readonly HashSet<PlayerMeleeTrail> meleeActive=new();
        Material meleeMaterial;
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
            meleePool=new ObjectPool<PlayerMeleeTrail>(()=>
            {
                if(!meleeMaterial)meleeMaterial=new Material(Shader.Find("Sprites/Default"));
                var go=new GameObject("Melee reach trail",typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(transform,false);
                var effect=go.AddComponent<PlayerMeleeTrail>();effect.Initialize(this,meleeMaterial);return effect;
            },effect=>{effect.gameObject.SetActive(true);meleeActive.Add(effect);},
            effect=>{meleeActive.Remove(effect);effect.gameObject.SetActive(false);},
            effect=>{if(effect)Destroy(effect.gameObject);},true,4,8);
        }
        public void Emit(WeaponVfxLibrary.Entry entry, Vector2 position, float size, Color color, Vector2 direction, float growth, int order, Vector2 drift,float lifetime=0)
        {
            // A crowded battle should not allocate an unbounded number of impact flashes.
            if (active.Count >= 64) return;
            var effect = pool.Get(); var renderer = effect.GetComponent<SpriteRenderer>();
            renderer.sprite = entry.Sprite; renderer.color = color; renderer.sortingOrder = order;
            renderer.sortingLayerID=0;
            var session=GetComponentInParent<ArenaSession>();
            bool ground=entry.Id=="rune"||entry.Id=="shockwave";
            RoomVisualSorting.Assign(renderer,session,ground?RoomVisualSorting.GroundDetails:RoomVisualSorting.Feedback,ground?-10:order);
            effect.name = "VFX " + entry.Id;
            effect.transform.position = position;
            effect.transform.rotation = direction == Vector2.zero ? Quaternion.identity : Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            effect.transform.localScale = Vector3.one * ((size > 0 ? size : entry.WorldSize) / Mathf.Max(entry.Sprite.bounds.size.x, entry.Sprite.bounds.size.y));
            effect.Initialize(renderer, lifetime>0?lifetime:entry.Lifetime, growth, drift);
        }
        public void Release(WeaponSpriteEffect effect) { if (active.Contains(effect)) pool.Release(effect); }
        public void EmitMeleeTrail(ArenaSession session,Vector2 origin,Vector2 facing,float range,float angle,Color tint,bool sweep)
        {
            if(range<=0||session.Feedback.PlayerRangeOpacity<=0||meleeActive.Count>=8)return;
            meleePool.Get().Show(session,origin,facing,range,angle,tint,sweep);
        }
        public void Release(PlayerMeleeTrail effect){if(meleeActive.Contains(effect))meleePool.Release(effect);}
        public void Clear()
        {
            foreach (var effect in active.ToArray()) if(effect) pool.Release(effect);
            active.Clear(); pool?.Clear();
            foreach(var effect in meleeActive.ToArray())if(effect)meleePool.Release(effect);
            meleeActive.Clear();meleePool?.Clear();
        }
        void OnDestroy() { pool?.Clear();meleePool?.Clear();if(meleeMaterial)Destroy(meleeMaterial); }
    }
}
