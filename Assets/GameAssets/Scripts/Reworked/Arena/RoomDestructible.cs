using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class RoomDestructible : MonoBehaviour
    {
        public bool Objective, MeleeOnly=true;
        public BoxCollider2D Blocker;
        public GameObject Artwork;
        public GameObject Rubble;
        public SpriteRenderer HealthTrack,HealthFill;
        public float Health { get; private set; }
        public bool Broken=>Health<=0;
        RoomEnvironment room;
        float maximum;
        Vector3 fillScale,fillPosition;
        bool barReady;
        public void ResetForRoom(RoomEnvironment owner)
        {
            room=owner;maximum=Objective?owner.Balance.SourceHealth:owner.Balance.PropHealth;Health=maximum;
            if(HealthFill&&!barReady){fillScale=HealthFill.transform.localScale;fillPosition=HealthFill.transform.localPosition;barReady=true;}
            if(Blocker)Blocker.enabled=true;if(Artwork)Artwork.SetActive(true);if(Rubble)Rubble.SetActive(false);RefreshBar();
        }
        public bool Damage(UnitActor source,float amount,bool melee)
        {
            if(!room||Broken||!source||!source.Vitals.Alive||!source.Session.CanAct||(!melee&&MeleeOnly)||amount<=0)return false;
            // Enemy swings can break cover, but cannot destroy the room's objective for the player.
            if(Objective&&source.Team==Allegiance.Enemy)return false;
            float multiplier=source.EnvironmentDamage*(source.Team==Allegiance.Player?source.Session.Run.WeaponDamage:source.Team==Allegiance.Minion?source.Session.Run.MinionDamage:1);
            Health=Mathf.Max(0,Health-amount*multiplier);RefreshBar();
            source.Session.Effects.Debris(transform.position,new Color(.6f,.52f,.65f));
            if(!Broken)return true;
            if(Blocker)Blocker.enabled=false;if(Artwork)Artwork.SetActive(false);
            if(Rubble)Rubble.SetActive(true);
            Physics2D.SyncTransforms();source.Session.Navigation.Initialize();
            if(Objective)room.SourceDestroyed();
            return true;
        }
        void RefreshBar()
        {
            if(HealthTrack)HealthTrack.enabled=!Broken&&(Objective||Health<maximum);
            if(HealthFill)
            {
                HealthFill.enabled=!Broken&&(Objective||Health<maximum);float ratio=Mathf.Clamp01(Health/maximum);
                var s=fillScale;s.x*=ratio;HealthFill.transform.localScale=s;
                HealthFill.transform.localPosition=fillPosition-Vector3.right*((1-ratio)*HealthFill.sprite.bounds.size.x*fillScale.x*.5f);
            }
        }
        public Vector2 ClosestPoint(Vector2 point)=>Blocker?Blocker.bounds.ClosestPoint(point):(Vector2)transform.position;
    }
}
