using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class ArenaRoom : MonoBehaviour
    {
        public Transform Arrival, PortalPoint, MerchantPoint;
        public Transform[] EnemyEntries;
        public BoxCollider2D[] Obstacles;
    }
}
