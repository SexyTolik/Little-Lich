using UnityEngine;

namespace LittleLich.Reworked
{
    // A hovering hazard: it rebounds from the arena perimeter and passes above props.
    public sealed class RoomCorruptionCloud : MonoBehaviour
    {
        public SpriteRenderer Graphics;
        public Sprite[] Frames=new Sprite[3];
        [Min(.1f)] public float FramesPerSecond=4;
        [Tooltip("Inner edges of the arena walls, in the parent room's local space.")]
        public Rect ArenaBounds=new Rect(-12,-9,24,23);
        public bool Active {get;private set;}
        public Vector2 Direction {get;private set;}
        public float Diameter {get;private set;}
        public int BounceCount {get;private set;}
        ArenaSession session;
        RoomMechanicBalance balance;
        int wave=-1;
        Vector2 position;
        float radius;
        float damageElapsed;
        float animationElapsed;
        public void Initialize(ArenaSession owner,RoomMechanicBalance settings)
        {
            if(session)session.Changed-=SyncWave;
            session=owner;balance=settings;wave=-1;StopCloud();
            session.Changed+=SyncWave;SyncWave();
        }
        void SyncWave()
        {
            bool battle=session.Phase==ArenaPhase.Spawning||session.Phase==ArenaPhase.Combat;
            if(!battle){StopCloud();return;}
            if(Active&&wave==session.Waves.Wave)return;
            wave=session.Waves.Wave;position=ArenaBounds.center;Direction=RandomDirection();BounceCount=0;damageElapsed=animationElapsed=0;Active=true;
            UpdateAnimation();
            UpdateSize();ApplyPosition();if(Graphics)Graphics.enabled=true;
        }
        void StopCloud(){Active=false;if(Graphics)Graphics.enabled=false;}
        void UpdateSize()
        {
            Diameter=Mathf.Clamp(balance.CorruptionCloudDiameter,.1f,Mathf.Max(.1f,Mathf.Min(ArenaBounds.width,ArenaBounds.height)-.02f));radius=Diameter*.5f;
            if(Graphics&&Graphics.sprite)Graphics.transform.localScale=Vector3.one*(Diameter/Mathf.Max(Graphics.sprite.bounds.size.x,Graphics.sprite.bounds.size.y));
        }
        static Vector2 RandomDirection()
        {
            float angle=Random.Range(0,Mathf.PI*2);return new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        }
        void Update()
        {
            if(!Active||!session||!session.CanAct||Time.deltaTime<=0)return;
            animationElapsed+=Time.deltaTime;UpdateAnimation();
            UpdateSize();Advance(Mathf.Max(0,balance.CorruptionCloudSpeed)*Time.deltaTime);ApplyPosition();
            damageElapsed+=Time.deltaTime;
            if(damageElapsed<.15f)return;
            float damage=Mathf.Max(0,balance.CorruptionDamagePerSecond)*damageElapsed;damageElapsed=0;
            // Damage can kill units and trigger wave completion while this loop runs.
            var units=session.Units;
            Vector2 center=transform.position;
            float worldRadius=radius*Mathf.Abs(transform.parent?transform.parent.lossyScale.x:1);
            for(int i=units.Count-1;i>=0&&Active;i--)
            {
                if(i>=units.Count)continue;
                var unit=units[i];if(!unit||!unit.Vitals.Alive)continue;
                if(((Vector2)unit.transform.position-center).sqrMagnitude<=worldRadius*worldRadius)
                    unit.Vitals.Damage(damage);
            }
        }
        void UpdateAnimation()
        {
            if(!Graphics||Frames==null||Frames.Length!=3)return;
            var frame=Frames[Mathf.FloorToInt(animationElapsed*Mathf.Max(.1f,FramesPerSecond))%3];
            if(frame)Graphics.sprite=frame;
        }
        void Advance(float distance)
        {
            float left=ArenaBounds.xMin+radius,right=ArenaBounds.xMax-radius,bottom=ArenaBounds.yMin+radius,top=ArenaBounds.yMax-radius;
            position=new Vector2(Mathf.Clamp(position.x,left,right),Mathf.Clamp(position.y,bottom,top));
            // Travel to the exact next wall, then spend the remaining distance in the new direction.
            // This prevents tunnelling on low frame rates or high test speeds.
            for(int iteration=0;distance>.00001f&&iteration<128;iteration++)
            {
                float x=Direction.x>.000001f?(right-position.x)/Direction.x:Direction.x<-.000001f?(left-position.x)/Direction.x:float.PositiveInfinity;
                float y=Direction.y>.000001f?(top-position.y)/Direction.y:Direction.y<-.000001f?(bottom-position.y)/Direction.y:float.PositiveInfinity;
                float travel=Mathf.Max(0,Mathf.Min(x,y));
                if(travel>distance){position+=Direction*distance;break;}
                position+=Direction*travel;distance-=travel;
                bool hitX=x<=y+.00001f,hitY=y<=x+.00001f;
                Vector2 inward=Vector2.zero;
                if(hitX)inward.x=Direction.x>0?-1:1;
                if(hitY)inward.y=Direction.y>0?-1:1;
                if(hitX&&hitY)
                {
                    // At a corner both components must point into the room.
                    float angle=Random.Range(15f,75f)*Mathf.Deg2Rad;
                    Direction=new Vector2(inward.x*Mathf.Cos(angle),inward.y*Mathf.Sin(angle));
                }
                else
                {
                    float angle=Random.Range(-65f,65f)*Mathf.Deg2Rad;
                    var tangent=new Vector2(-inward.y,inward.x);
                    Direction=inward*Mathf.Cos(angle)+tangent*Mathf.Sin(angle);
                }
                BounceCount++;
            }
        }
        void ApplyPosition(){transform.localPosition=new Vector3(position.x,position.y,0);}
        void OnDisable(){if(session)session.Changed-=SyncWave;StopCloud();session=null;}
        void OnDrawGizmosSelected()
        {
            Gizmos.color=new Color(.7f,.3f,.9f,.7f);
            Gizmos.matrix=transform.parent?transform.parent.localToWorldMatrix:Matrix4x4.identity;
            Gizmos.DrawWireCube(ArenaBounds.center,new Vector3(ArenaBounds.width,ArenaBounds.height,0));
            if(Active){Gizmos.matrix=transform.localToWorldMatrix;Gizmos.DrawWireSphere(Vector3.zero,radius);}
        }
    }
}
