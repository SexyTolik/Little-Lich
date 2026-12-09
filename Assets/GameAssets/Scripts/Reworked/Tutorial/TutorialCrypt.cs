using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class TutorialCrypt:MonoBehaviour
    {
        public BoxCollider2D ProgressGate;
        public Vector2 LessonOrigin(int lesson)=>new Vector2(0,-8+lesson*4);
        public void PlaceLesson(ArenaSession session,int lesson,bool placePlayer=true)
        {
            var room=GetComponent<ArenaRoom>();Vector2 origin=LessonOrigin(lesson);
            room.Arrival.position=origin;room.PortalPoint.position=origin+Vector2.up*4;
            ProgressGate.transform.position=room.PortalPoint.position;ProgressGate.enabled=true;session.Navigation.Gate=ProgressGate;
            var beam=ProgressGate.GetComponentInChildren<SpriteRenderer>();if(beam)beam.enabled=true;
            if(placePlayer){session.Player.Body.position=origin;session.Player.transform.position=origin;session.Player.Move(Vector2.zero);}
            session.HealerPosition=origin+new Vector2(-3,2);
            Physics2D.SyncTransforms();
        }
        public void Open(ArenaSession session){ProgressGate.enabled=false;session.Navigation.Gate=null;var beam=ProgressGate.GetComponentInChildren<SpriteRenderer>();if(beam)beam.enabled=false;}
    }
}
