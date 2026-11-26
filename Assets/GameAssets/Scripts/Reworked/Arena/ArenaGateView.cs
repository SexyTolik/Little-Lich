using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class ArenaGateView : MonoBehaviour
    {
        public ArenaSession Session;
        SpriteRenderer graphics;
        void Start() {graphics=GetComponent<SpriteRenderer>();}
        void Update() {if(graphics)graphics.enabled=Session.Phase==ArenaPhase.Spawning||Session.Phase==ArenaPhase.Combat;}
    }
}
