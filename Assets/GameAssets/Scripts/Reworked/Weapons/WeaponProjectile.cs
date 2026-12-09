using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class WeaponProjectile : MonoBehaviour
    {
        UnitActor source, trackedTarget;
        WeaponAttackDefinition attack;
        Vector2 direction;
        float expires, nextTrail;
        public static WeaponProjectile Launch(UnitActor owner, WeaponAttackDefinition definition, Vector2 heading, UnitActor target=null)
        {
            var go=new GameObject(definition.DisplayName);go.transform.position=owner.transform.position+(Vector3)(heading.normalized*.45f);
            var graphics=go.AddComponent<SpriteRenderer>();graphics.sprite=definition.ProjectileSprite;graphics.color=definition.Tint;graphics.sortingOrder=450;
            var projectile=go.AddComponent<WeaponProjectile>();projectile.source=owner;projectile.trackedTarget=target;projectile.attack=definition;projectile.direction=heading.normalized;projectile.expires=Time.time+4;
            if(!graphics.sprite)graphics.sprite=WeaponVfx.PixelSprite(definition.Kind==WeaponAttackKind.GoldenBird?"bird":definition.Kind==WeaponAttackKind.Scarab||definition.Kind==WeaponAttackKind.ScarabVolley?"scarab":definition.Kind==WeaponAttackKind.MetalPipe?"pipe":definition.Kind==WeaponAttackKind.ObsidianBolt?"spike":"ball");
            WeaponVfx.Apply(graphics, WeaponVfx.ProjectileKey(definition.Kind));
            go.transform.right = heading;
            go.transform.SetParent(owner.Session.Effects.Root, true);
            RoomVisualSorting.Assign(graphics,owner.Session,RoomVisualSorting.World);
            owner.Session.Effects.Attack(go.transform.position, projectile.direction, definition.Tint, true);
            return projectile;
        }
        void Update()
        {
            if(!source || !source.Vitals.Alive || source.Session.Phase==ArenaPhase.Defeated || Time.time>expires){Destroy(gameObject);return;}
            if(!source.Session.CanAct || Time.deltaTime <= 0)return;
            if(trackedTarget && trackedTarget.Vitals.Alive)direction=((Vector2)(trackedTarget.transform.position-transform.position)).normalized;
            Vector2 step=direction*attack.ProjectileSpeed*Time.deltaTime;
            foreach(var hit in Physics2D.CircleCastAll(transform.position,.12f,direction,step.magnitude))
            {
                if(hit.collider.isTrigger)continue;
                var target=hit.collider.GetComponentInParent<UnitActor>();
                if(target==source || (target && (!target.Vitals.Alive || (target.Team!=Allegiance.Enemy && attack.Kind!=WeaponAttackKind.CursedBall))))continue;
                transform.position=hit.centroid;
                if (!target)
                {
                    hit.collider.GetComponentInParent<RoomDestructible>()?.Damage(source,attack.Damage*source.Progression.Modifiers.Damage,false);
                    source.Session.Effects.Debris(hit.point, attack.Tint);
                }
                Impact(target);Destroy(gameObject);return;
            }
            transform.position+=(Vector3)step;transform.right=direction;
            if (Time.time >= nextTrail)
            {
                source.Session.Effects.Trail(transform.position, direction, attack.Tint);
                nextTrail = Time.time + .04f;
            }
        }
        void Impact(UnitActor target)
        {
            float damage=attack.Damage*source.Progression.Modifiers.Damage;
            if(attack.Kind==WeaponAttackKind.CursedBall)
            {
                source.Session.Effects.Explosion(transform.position, attack.Radius, new Color(.72f,.32f,1));
                foreach(var unit in source.Session.Units)
                {
                    if(!unit || !unit.Vitals.Alive || Vector2.Distance(transform.position,unit.transform.position)>attack.Radius)continue;
                    if(unit.Team==Allegiance.Enemy)WeaponCombatRules.Deal(source,unit,damage);
                    else if(unit.Team==Allegiance.Minion)unit.Vitals.Heal(damage);
                }
                return;
            }
            if(!target || target.Team!=Allegiance.Enemy)return;
            WeaponVfx.Burst(source.Session.Effects.Root, "impact", transform.position, tint: Color.Lerp(attack.Tint, Color.white, .6f));
            WeaponCombatRules.Deal(source,target,damage);
            if(!target.Vitals.Alive)return;
            if(attack.Kind==WeaponAttackKind.PoisonBall||attack.Kind==WeaponAttackKind.PoisonVolley)target.Statuses.Poison(source,2,4);
            if(attack.Kind==WeaponAttackKind.GoldenBird)target.Statuses.AddBird(source,1,6);
            if(attack.Kind==WeaponAttackKind.MetalPipe)target.KnockBack(direction*8);
        }
    }
}
