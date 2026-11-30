using UnityEngine;
namespace LittleLich.Reworked
{
    public enum RoomAreaKind { Water, Cover, Aura }
    public sealed class RoomArea : MonoBehaviour
    {
        public RoomAreaKind Kind;
        public Vector2 Size=Vector2.one*3;
        public bool Ellipse;
        public bool Contains(Vector2 point)
        {
            Vector2 d=transform.InverseTransformPoint(point);
            d=new Vector2(d.x/Mathf.Max(.01f,Size.x*.5f),d.y/Mathf.Max(.01f,Size.y*.5f));
            return Ellipse?d.sqrMagnitude<=1:Mathf.Abs(d.x)<=1&&Mathf.Abs(d.y)<=1;
        }
        void OnDrawGizmosSelected(){Gizmos.color=Kind==RoomAreaKind.Water?Color.cyan:Kind==RoomAreaKind.Cover?Color.green:Color.magenta;Gizmos.DrawWireCube(transform.position,Size);}
    }
}
