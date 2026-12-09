using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class RoomPortal : MonoBehaviour
    {
        RoomDirector rooms;
        ArenaSession session;
        SpriteRenderer graphics;

        public void Initialize(RoomDirector director, ArenaSession owner)
        {
            rooms = director;
            session = owner;
            graphics = gameObject.AddComponent<SpriteRenderer>();
            graphics.sprite = WeaponVfx.PixelSprite("portal");
            graphics.color = new Color(.67f, .3f, 1);
            graphics.sortingOrder = 85;
            transform.localScale = new Vector3(1.6f, 1.6f, 1);
        }

        void Update()
        {
            graphics.color = Color.Lerp(new Color(.5f, .17f, .85f), new Color(.88f, .65f, 1),
                .5f + .5f * Mathf.Sin(Time.time * 3));
        }
        public void ConfigureSorting()
        {
            graphics.sortingLayerID=0;graphics.sortingOrder=85;
            RoomVisualSorting.Assign(graphics,session,RoomVisualSorting.World);
        }
        public bool InRange => gameObject.activeInHierarchy&&session.CanAct&&Vector2.Distance(session.Player.transform.position,transform.position)<=1.5f;
        public bool Interact(){if(!InRange)return false;rooms.EnterPortal();return true;}
    }
}
