using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class WeaponAttackExecutor : MonoBehaviour
    {
        UnitActor owner;
        RoomDestructible Objective(float range)
        {
            var room=owner.Session.Rooms?owner.Session.Rooms.Current.Environment:null;var target=room?room.Objective:null;
            return target&&Vector2.Distance(transform.position,target.ClosestPoint(transform.position))<=range?target:null;
        }
        public void Initialize(UnitActor actor){owner=actor;}
        public UnitActor Nearest(Vector2 origin,float range,ISet<UnitActor> excluded=null)
        {
            UnitActor nearest=null;float distance=range;
            foreach(var unit in owner.Session.Units)
            {
                if(!unit||!unit.Vitals.Alive||unit.Team!=Allegiance.Enemy||(excluded!=null&&excluded.Contains(unit)))continue;
                if(owner.Session.Rooms&&owner.Session.Rooms.Current.Environment&&!owner.Session.Rooms.Current.Environment.Visible(owner,unit))continue;
                float candidate=Vector2.Distance(origin,unit.transform.position);
                if(candidate<distance && owner.Session.Navigation.ClearShot(origin,unit.transform.position)){nearest=unit;distance=candidate;}
            }
            return nearest;
        }
        public bool CanExecute(WeaponAttackDefinition attack)
        {
            bool targeted=attack.Kind==WeaponAttackKind.Lightning||attack.Kind==WeaponAttackKind.ChainLightning||attack.Kind==WeaponAttackKind.Annihilate||attack.Kind==WeaponAttackKind.GoldenBird||attack.Kind==WeaponAttackKind.Scarab||attack.Kind==WeaponAttackKind.ScarabVolley||attack.Kind==WeaponAttackKind.MetalPipe||attack.Kind==WeaponAttackKind.ObsidianBolt;
            var target=targeted?Nearest(transform.position,attack.Range):null;
            if(targeted&&!target&&(!Objective(attack.Range)||attack.Kind==WeaponAttackKind.Annihilate)){owner.Session.ShowNotice("notice.target");return false;}
            if(attack.Kind==WeaponAttackKind.Annihilate&&!target.CanBeAnnihilated){owner.Session.ShowNotice("notice.protected");return false;}
            if(attack.Kind==WeaponAttackKind.ConversionRune && owner.Session.Summoning.Count>=owner.Session.Summoning.Capacity){owner.Session.ShowNotice("notice.conversion");return false;}
            return true;
        }
        public void Execute(WeaponAttackDefinition attack)
        {
            owner.Swing();
            switch(attack.Kind)
            {
                case WeaponAttackKind.Strike: case WeaponAttackKind.LifeStealThrust: Strike(attack,false);break;
                case WeaponAttackKind.Sweep: Strike(attack,true);break;
                case WeaponAttackKind.Lightning: case WeaponAttackKind.ChainLightning: case WeaponAttackKind.Annihilate: Lightning(attack);break;
                case WeaponAttackKind.ConversionRune:
                    owner.Session.Effects.Attack(transform.position, owner.Facing, attack.Tint, true);
                    ConversionRune.Create(owner, attack);
                    break;
                case WeaponAttackKind.HealArmy:
                    owner.Session.Effects.Attack(transform.position, Vector2.up, new Color(.4f, 1, .6f), true);
                    foreach (var ally in owner.Session.Units)
                    {
                        if (!ally || !ally.Vitals.Alive || ally.Team == Allegiance.Enemy || ally.Vitals.Health >= ally.Vitals.MaxHealth) continue;
                        ally.Vitals.Heal(ally.Vitals.MaxHealth * .3f);
                        owner.Session.Effects.Recovery(ally.transform.position);
                    }
                    break;
                case WeaponAttackKind.OrbitSword:StartCoroutine(Orbit(attack));break;
                case WeaponAttackKind.DashCrater:StartCoroutine(Dash(attack));break;
                case WeaponAttackKind.ObsidianRing:
                    owner.Session.Effects.Attack(transform.position, Vector2.zero, attack.Tint, true);
                    Objective(attack.Radius)?.Damage(owner,Damage(attack),false);
                    foreach(var enemy in EnemiesInRange(attack.Radius))WeaponCombatRules.Deal(owner,enemy,Damage(attack));
                    for (int i = 0; i < 12; i++)
                    {
                        float angle = i * 2.399963f;
                        float distance = attack.Radius * Mathf.Sqrt((i + .5f) / 12);
                        Spike((Vector2)transform.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance);
                    }
                    break;
                case WeaponAttackKind.ScarabVolley:case WeaponAttackKind.PoisonVolley:StartCoroutine(Volley(attack));break;
                default:Fire(attack);break;
            }
        }
        float Damage(WeaponAttackDefinition attack)=>attack.Damage*owner.Progression.Modifiers.Damage;
        UnitActor[] EnemiesInRange(float range)=>owner.Session.Units.Where(x=>x&&x.Vitals.Alive&&x.Team==Allegiance.Enemy&&Vector2.Distance(transform.position,x.transform.position)<=range).ToArray();
        void Strike(WeaponAttackDefinition attack,bool area)
        {
            owner.Session.Rooms?.Current.Environment?.Melee(owner,transform.position,owner.Facing,attack.Range,Damage(attack));
            owner.Session.Effects.Attack((Vector2)transform.position + owner.Facing * .5f, owner.Facing, attack.Tint, false);
            WeaponVfx.PlayerSlash(owner,attack.Range,attack.Tint,area);
            var targets=EnemiesInRange(attack.Range).Where(x=>owner.Session.Navigation.ClearShot(transform.position,x.transform.position)&&Vector2.Dot(owner.Facing,((Vector2)(x.transform.position-transform.position)).normalized)>=0).OrderBy(x=>(x.transform.position-transform.position).sqrMagnitude);
            foreach(var target in targets){WeaponCombatRules.Deal(owner,target,Damage(attack),attack.LifeSteal, melee: true);target.KnockBack(owner.Facing*2);if(!area)break;}
        }
        void Lightning(WeaponAttackDefinition attack)
        {
            owner.Session.Effects.Attack(transform.position, owner.Facing, attack.Tint, true);
            var visited=new HashSet<UnitActor>();Vector2 origin=transform.position;
            for(int i=0;i<attack.Count;i++)
            {
                var target=Nearest(origin,i==0?attack.Range:4,visited);
                if(!target)
                {
                    var objective=Objective(attack.Range);
                    if(i==0&&objective&&attack.Kind!=WeaponAttackKind.Annihilate){WeaponVfx.Lightning(origin,objective.transform.position,attack.Tint,owner.Session.Effects.Root);objective.Damage(owner,Damage(attack),false);}
                    break;
                }
                WeaponVfx.Lightning(origin,target.transform.position,attack.Tint,owner.Session.Effects.Root);visited.Add(target);
                WeaponVfx.Burst(owner.Session.Effects.Root,"impact",target.transform.position,attack.Kind==WeaponAttackKind.Annihilate?1.6f:.65f,Color.Lerp(attack.Tint,Color.white,.65f));
                if(attack.Kind==WeaponAttackKind.Annihilate && target.CanBeAnnihilated)target.Vitals.Damage(target.Vitals.Health/Mathf.Max(.01f,WeaponCombatRules.ReceivedDamageMultiplier(target))+1, owner);
                else WeaponCombatRules.Deal(owner,target,Damage(attack));
                origin=target.transform.position;
            }
        }
        void Fire(WeaponAttackDefinition attack)
        {
            bool homing=attack.Kind==WeaponAttackKind.GoldenBird||attack.Kind==WeaponAttackKind.Scarab||attack.Kind==WeaponAttackKind.ScarabVolley||attack.Kind==WeaponAttackKind.MetalPipe||attack.Kind==WeaponAttackKind.ObsidianBolt;
            var target=homing?Nearest(transform.position,attack.Range):null;
            WeaponProjectile.Launch(owner,attack,target?((Vector2)(target.transform.position-transform.position)).normalized:owner.Facing,target);
        }
        IEnumerator Volley(WeaponAttackDefinition attack)
        {
            // A cast snapshots its definition; swapping cancels all unfinished attacks.
            var facing=owner.Facing;
            for(int i=0;i<attack.Count;i++)
            {
                if(!owner.Vitals.Alive)yield break;
                if(attack.Kind==WeaponAttackKind.PoisonVolley)WeaponProjectile.Launch(owner,attack,facing);
                else Fire(attack);
                if(i+1<attack.Count)yield return new WaitForSeconds(.08f);
            }
        }
        IEnumerator Orbit(WeaponAttackDefinition attack)
        {
            owner.Session.Effects.Attack(transform.position, owner.Facing, attack.Tint, false);
            var blade=new GameObject("Orbiting sword",typeof(SpriteRenderer));var renderer=blade.GetComponent<SpriteRenderer>();renderer.sprite=owner.GetComponent<StaffEquipment>().Current.Sprite;renderer.sortingOrder=450;
            blade.transform.SetParent(owner.Session.Effects.Root,true);
            RoomVisualSorting.Assign(renderer,owner.Session,RoomVisualSorting.World);
            orbitVisual=blade;float finish=Time.time+attack.Duration, nextTrail=0,nextPropHit=0;
            var nextHit=new Dictionary<UnitActor,float>();
            while(Time.time<finish&&owner.Vitals.Alive)
            {
                var offset=new Vector2(Mathf.Cos(Time.time*12),Mathf.Sin(Time.time*12))*attack.Radius;blade.transform.position=transform.position+(Vector3)offset;blade.transform.right=offset;
                if(Time.time>=nextTrail){owner.Session.Effects.Trail(blade.transform.position,Vector2.Perpendicular(offset.normalized),attack.Tint);nextTrail=Time.time+.06f;}
                if(Time.time>=nextPropHit){owner.Session.Rooms?.Current.Environment?.Melee(owner,blade.transform.position,offset,.7f,Damage(attack),360);nextPropHit=Time.time+.25f;}
                foreach(var target in EnemiesInRange(attack.Radius+.4f))
                    if(Vector2.Distance(target.transform.position,blade.transform.position)<1&&(!nextHit.TryGetValue(target,out float ready)||Time.time>=ready))
                    {nextHit[target]=Time.time+.25f;WeaponCombatRules.Deal(owner,target,Damage(attack), melee: true);}
                yield return null;
            }
            Destroy(blade);orbitVisual=null;
        }
        IEnumerator Dash(WeaponAttackDefinition attack)
        {
            float finish=Time.time+.16f;var facing=owner.Facing;owner.Move(Vector2.zero);owner.ManualMovement=true;
            owner.AnimateSprite(facing, .35f, 0, .22f);
            owner.Session.Effects.Dust(transform.position, facing, false);
            while(Time.time<finish&&owner.Vitals.Alive)
            {
                float step=10*Time.fixedDeltaTime;
                bool blocked=Physics2D.CircleCastAll(owner.Body.position,.25f,facing,step).Any(x=>!x.collider.isTrigger&&!x.collider.GetComponentInParent<UnitActor>());
                if(blocked)break;
                owner.Body.MovePosition(owner.Body.position+facing*step);yield return new WaitForFixedUpdate();
            }
            owner.ManualMovement=false;owner.Body.linearVelocity=Vector2.zero;
            if(!owner.Vitals.Alive)yield break;
            owner.AnimateSprite(facing, -.3f, 0, .18f);
            owner.Session.Effects.Dust(transform.position, facing, true);
            owner.Session.Effects.Explosion(transform.position, attack.Radius);
            owner.Session.Rooms?.Current.Environment?.Melee(owner,transform.position,owner.Facing,attack.Radius,Damage(attack),360);
            WeaponVfx.Burst(owner.Session.Effects.Root,"shockwave",transform.position,attack.Radius*2,growth:1.15f,order:100-Mathf.RoundToInt(transform.position.y*10));
            foreach(var target in EnemiesInRange(attack.Radius))WeaponCombatRules.Deal(owner,target,Vector2.Distance(transform.position,target.transform.position)<.9f?Damage(attack)*4:Damage(attack), melee: true);
        }
        void Spike(Vector2 point)
        {
            var go = new GameObject("Ground spike", typeof(SpriteRenderer));
            go.transform.SetParent(owner.Session.Effects.Root, false);
            go.transform.position = point;
            var sprite = go.GetComponent<SpriteRenderer>();
            sprite.sprite = WeaponVfx.PixelSprite("spike");
            sprite.sortingOrder = 450;
            RoomVisualSorting.Assign(sprite,owner.Session,RoomVisualSorting.World);
            if(!WeaponVfx.Apply(sprite,"spike"))go.transform.localScale = Vector3.one * 2;
            owner.Session.Effects.Crumble(go, .5f, new Color(.67f, .49f, .82f));
        }
        GameObject orbitVisual;
        public void Cancel(){StopAllCoroutines();if(orbitVisual)Destroy(orbitVisual);orbitVisual=null;if(owner){owner.ManualMovement=false;if(owner.Body)owner.Body.linearVelocity=Vector2.zero;}}
        void OnDisable(){Cancel();}
    }
}
