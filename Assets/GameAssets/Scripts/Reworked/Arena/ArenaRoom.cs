using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class ArenaRoom : MonoBehaviour
    {
        public Transform Arrival, PortalPoint;
        public Transform[] EnemyEntries;
        public BoxCollider2D[] Obstacles;
        public RoomEnvironment Environment;
    }
}
