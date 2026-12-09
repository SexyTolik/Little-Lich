using UnityEngine;

namespace LittleLich.Reworked
{
    // Opt-in per room while the remaining rooms keep their authored rendering rules.
    [DisallowMultipleComponent]
    public sealed class RoomVisualSorting : MonoBehaviour
    {
        public bool ShowOccludedUnits=true;
        public const string Ground="Ground", GroundDetails="GroundDetails", World="World", Foreground="Foreground", Feedback="Feedback";

        public static bool EnabledFor(ArenaSession session)=>session&&session.Rooms&&session.Rooms.VisualSorting;
        public static void Assign(Renderer renderer,ArenaSession session,string layer,int order=0)
        {
            if(!renderer||!EnabledFor(session))return;
            renderer.sortingLayerName=layer;renderer.sortingOrder=order;
        }
    }
}
