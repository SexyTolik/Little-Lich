using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class StaffPickup : MonoBehaviour
    {
        public StaffDefinition Definition;
        public float AvailableAt;
        void Start(){RoomVisualSorting.Assign(GetComponent<SpriteRenderer>(),FindFirstObjectByType<ArenaSession>(),RoomVisualSorting.GroundDetails);}
        public static StaffPickup Drop(StaffDefinition staff, Vector2 position)
        {
            var go = new GameObject(staff.DisplayName + " (на полу)"); go.transform.position = position;
            var r = go.AddComponent<SpriteRenderer>(); r.sprite = staff.Sprite; r.sortingOrder = 95 - Mathf.RoundToInt(position.y * 10);
            var pickup = go.AddComponent<StaffPickup>(); pickup.Definition = staff; pickup.AvailableAt = Time.time + .4f;
            return pickup;
        }
    }
}
