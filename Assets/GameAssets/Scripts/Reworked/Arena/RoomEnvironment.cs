using System.Collections.Generic;
using UnityEngine;
namespace LittleLich.Reworked
{
    [DefaultExecutionOrder(200)]
    public sealed class RoomEnvironment : MonoBehaviour
    {
        public RoomMechanicBalance Balance;
        public RoomArea[] Areas;
        public RoomDestructible[] Props;
        public Transform Altar;
        public SpriteRenderer Corruption;
        public SpriteRenderer AuraRing;
        public RoomCorruptionCloud Cloud;
        public int RemainingReinforcements { get; private set; }
        public float CorruptionRadius { get; private set; }
        public bool BlocksExit=>Objective||RemainingReinforcements>0;
        public RoomDestructible Objective { get {foreach(var p in Props)if(p&&p.Objective&&!p.Broken)return p;return null;} }
        ArenaSession session;
        float elapsed,spawnAt,tickAt;
        readonly Dictionary<SpriteRenderer,float> alphas=new();
        readonly HashSet<UnitActor> hidden=new();
        public void Initialize(ArenaSession owner)
        {
            Restore();session=owner;elapsed=tickAt=0;spawnAt=Balance.SpawnInterval;
            RemainingReinforcements=Balance.Theme==RoomTheme.DesecratedCemetery?Balance.ExtraEnemies:0;
            foreach(var prop in Props)if(prop)prop.ResetForRoom(this);
            CorruptionRadius=Balance.CorruptionStartRadius;
            if(Corruption)Corruption.enabled=true;
            if(Cloud)Cloud.Initialize(owner,Balance);
        }
        public bool InCover(UnitActor unit)
        {
            if(!unit||Time.time<unit.RevealedUntil)return false;
            foreach(var area in Areas)if(area.Kind==RoomAreaKind.Cover&&area.Contains(unit.transform.position))return true;
            return false;
        }
        public bool Visible(UnitActor observer,UnitActor target)
        {
            if(!observer||!target)return false;
            if(InCover(target)&&Vector2.Distance(observer.transform.position,target.transform.position)>Balance.DetectionRadius)return false;
            return Balance.Theme!=RoomTheme.RuinedManor||session.Navigation.ClearShot(observer.transform.position,target.transform.position);
        }
        void Update()
        {
            if(!session||!session.CanAct||Time.deltaTime<=0)return;
            bool battle=session.Phase==ArenaPhase.Spawning||session.Phase==ArenaPhase.Combat;
            if(battle)elapsed+=Time.deltaTime;
            if(Time.time<tickAt)return;float dt=.15f;tickAt=Time.time+dt;
            bool nearby=false;
            foreach(var area in Areas)if(area.Kind==RoomAreaKind.Aura&&Vector2.Distance(area.transform.position,session.Player.transform.position)<=Balance.AuraRadius)nearby=true;
            if(AuraRing){AuraRing.transform.localScale=Vector3.one*(Balance.AuraRadius*2/AuraRing.sprite.bounds.size.x);AuraRing.color=nearby?new Color(.85f,.55f,1,.65f):new Color(.7f,.4f,1,.25f);}
            if(nearby)session.Player.Vitals.RestoreMana(Balance.ManaPerSecond*dt);
            if(Corruption)
            {
                Corruption.enabled=battle&&Objective;
                CorruptionRadius=Mathf.Min(Balance.CorruptionMaxRadius,Balance.CorruptionStartRadius+Mathf.Max(0,elapsed-Balance.CorruptionWarningSeconds)*Balance.CorruptionGrowth);
                Corruption.transform.localScale=Vector3.one*(CorruptionRadius*2/Corruption.sprite.bounds.size.x);
                var c=Corruption.color;c.a=elapsed<Balance.CorruptionWarningSeconds?.18f:.42f;Corruption.color=c;
            }
            foreach(var unit in session.Units)
            {
                if(!unit||!unit.Vitals.Alive)continue;
                unit.EnvironmentSpeed=unit.EnvironmentDamage=1;
                foreach(var area in Areas)if(area.Kind==RoomAreaKind.Water&&area.Contains(unit.transform.position))unit.EnvironmentSpeed=Balance.WaterSpeed;
                if(nearby)unit.EnvironmentDamage=unit.Team==Allegiance.Player?Balance.LichDamageMultiplier:unit.Team==Allegiance.Minion?Balance.ArmyDamageMultiplier:1;
                if(Corruption&&Corruption.enabled&&elapsed>=Balance.CorruptionWarningSeconds&&Vector2.Distance(unit.transform.position,Corruption.transform.position)<CorruptionRadius)
                    unit.Vitals.Damage(Balance.CorruptionDamagePerSecond*dt);
                bool concealed=InCover(unit);
                if(concealed&&unit.Team==Allegiance.Enemy)
                {
                    foreach(var ally in session.Units)if(ally&&ally.Vitals.Alive&&ally.Team!=Allegiance.Enemy&&Vector2.Distance(ally.transform.position,unit.transform.position)<=Balance.DetectionRadius){concealed=false;break;}
                }
                if(concealed)hidden.Add(unit);else hidden.Remove(unit);
                unit.HiddenByRoom=concealed&&unit.Team==Allegiance.Enemy;
            }
            if(battle&&RemainingReinforcements>0&&elapsed>=spawnAt&&session.Waves.Alive<MaxAlive())
            {
                spawnAt=elapsed+Balance.SpawnInterval;
                Vector2 point=(Vector2)Altar.position+Vector2.down*1.5f+Random.insideUnitCircle*.3f;
                var enemy=session.Spawn(Balance.Reinforcement,point,Allegiance.Enemy);enemy.SoulReward=1;
                session.Waves.RegisterRoomEnemy();RemainingReinforcements--;session.Effects.Summon(point);
                session.Waves.RecheckCompletion();
            }
        }
        int MaxAlive()=>session.Balance.Encounters?session.Balance.Encounters.MaxAlive:session.Balance.MaxEnemiesAlive;
        void LateUpdate()
        {
            if(!session)return;
            // Animator write-defaults can restore sprite alpha; apply cover after animation evaluation.
            foreach(var unit in session.Units)
            {
                if(!unit||!unit.Vitals.Alive)continue;
                bool concealed=hidden.Contains(unit);float alpha=concealed?(unit.Team==Allegiance.Enemy?0:.45f):1;
                SetAlpha(unit.Graphics,alpha);SetAlpha(unit.HeldWeapon,alpha);
            }
        }
        void SetAlpha(SpriteRenderer sprite,float multiplier)
        {
            if(!sprite)return;if(!alphas.TryGetValue(sprite,out var original)){original=sprite.color.a;alphas.Add(sprite,original);}
            var c=sprite.color;c.a=original*multiplier;sprite.color=c;
        }
        public void RevealUnit(UnitActor unit){SetAlpha(unit.Graphics,1);SetAlpha(unit.HeldWeapon,1);hidden.Remove(unit);unit.HiddenByRoom=false;}
        public void SourceDestroyed(){if(Corruption)Corruption.enabled=false;session.ShowNotice("room.sourceDestroyed");session.Waves.RecheckCompletion();}
        public void Melee(UnitActor source,Vector2 origin,Vector2 facing,float range,float damage,float angle=180)
        {
            foreach(var prop in Props)
            {
                if(!prop||prop.Broken)continue;Vector2 delta=prop.ClosestPoint(origin)-origin;
                if(delta.magnitude>range||delta.sqrMagnitude>.001f&&Vector2.Dot(facing.normalized,delta.normalized)<Mathf.Cos(angle*.5f*Mathf.Deg2Rad))continue;
                prop.Damage(source,damage,true);
            }
        }
        void Restore()
        {
            foreach(var pair in alphas)if(pair.Key){var c=pair.Key.color;c.a=pair.Value;pair.Key.color=c;}alphas.Clear();hidden.Clear();
            if(session)foreach(var unit in session.Units)if(unit){unit.EnvironmentSpeed=unit.EnvironmentDamage=1;unit.HiddenByRoom=false;}
        }
        void OnDisable()=>Restore();
    }
}
