using System.Collections.Generic;
using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class CombatProjectile : MonoBehaviour
    {
        UnitActor source; Vector2 direction; float speed, damage, radius, expires, nextTrail; bool heals, spent;
        Color tint;
        GameObject impact;
        public static CombatProjectile Launch(UnitActor owner, Vector2 direction, float speed, float damage, float radius, bool heals, Sprite sprite, RuntimeAnimatorController animator = null, GameObject effect = null)
        {
            var go = new GameObject("Projectile"); go.transform.position = owner.transform.position + (Vector3)(direction.normalized * .5f); go.transform.right = direction;
            var r = go.AddComponent<SpriteRenderer>(); r.sprite = sprite; r.sortingOrder = 300;
            bool styled = owner.Team == Allegiance.Player && WeaponVfx.Apply(r, "spectral");
            if (owner.Team == Allegiance.Enemy)
                styled = WeaponVfx.Apply(r, sprite == owner.Session.ArrowSprite ? "enemy-arrow" : "enemy-fireball");
            if (animator && !styled) go.AddComponent<Animator>().runtimeAnimatorController = animator;
            go.transform.SetParent(owner.Session.Effects.Root, true);
            RoomVisualSorting.Assign(r,owner.Session,RoomVisualSorting.World);
            var p = go.AddComponent<CombatProjectile>(); p.source = owner; p.direction = direction.normalized; p.speed = speed; p.damage = damage; p.radius = radius; p.heals = heals; p.impact = effect; p.expires = Time.time + 4;
            p.tint = heals ? new Color(.58f, 1, .65f) : sprite == owner.Session.ArrowSprite ?
                new Color(.85f, .78f, .58f) : owner.Team == Allegiance.Enemy ? new Color(1, .44f, .21f) : new Color(.45f, .81f, 1);
            owner.Session.Effects.Attack(go.transform.position, p.direction, p.tint, true);
            return p;
        }
        void Update()
        {
            if (!source || !source.Session || source.Session.Phase == ArenaPhase.Defeated || Time.time > expires) { Destroy(gameObject); return; }
            if (!source.Session.CanAct || Time.deltaTime <= 0) return;
            var step = direction * speed * Time.deltaTime;
            var hits = Physics2D.CircleCastAll(transform.position,.12f,direction,step.magnitude);
            foreach (var hit in hits)
            {
                if (hit.collider.isTrigger) continue;
                var unit = hit.collider.GetComponentInParent<UnitActor>();
                if (unit == source || (unit && (!unit.Vitals.Alive || (unit.Team == source.Team && !heals) || (source.Team != Allegiance.Enemy && unit.Team == Allegiance.Player)))) continue;
                hit.collider.GetComponentInParent<RoomDestructible>()?.Damage(source,damage,false);
                transform.position = hit.point; Explode(); return;
            }
            transform.position += (Vector3)step;
            if (Time.time >= nextTrail)
            {
                source.Session.Effects.Trail(transform.position, direction, tint);
                nextTrail = Time.time + .045f;
            }
        }
        void Explode()
        {
            if (spent) return; spent = true;
            if (radius > .75f) source.Session.Effects.Explosion(transform.position, radius, tint);
            else source.Session.Effects.Debris(transform.position, tint);
            WeaponVfx.Burst(source.Session.Effects.Root,"impact",transform.position,tint:Color.Lerp(tint,Color.white,.5f));
            foreach (var target in source.Session.Units)
            {
                if (!target || !target.Vitals.Alive || Vector2.Distance(transform.position,target.transform.position) > Mathf.Max(radius,.45f)) continue;
                bool hostile = (source.Team == Allegiance.Enemy) != (target.Team == Allegiance.Enemy);
                if (hostile) WeaponCombatRules.Deal(source,target,damage);
                else if (heals && target.Team == Allegiance.Minion) target.Vitals.Heal(damage);
            }
            if (impact && source.Team != Allegiance.Player) { var fx = Instantiate(impact,transform.position,Quaternion.identity,source.Session.Effects.Root); var ps = fx.GetComponent<ParticleSystem>(); if (ps) { var shape = ps.shape; shape.radius = radius; } Destroy(fx,3); }
            Destroy(gameObject);
        }
    }
}
