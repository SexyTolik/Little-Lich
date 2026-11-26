using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class RoomPortal : MonoBehaviour
    {
        RoomDirector rooms;
        ArenaSession session;
        SpriteRenderer graphics;
        bool armed;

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

        void OnEnable() => armed = false;

        void Update()
        {
            float distance = Vector2.Distance(session.Player.transform.position, transform.position);
            if (distance > 1.1f) armed = true;
            if (session.CanAct && armed && distance < .65f) rooms.EnterPortal();
            graphics.color = Color.Lerp(new Color(.5f, .17f, .85f), new Color(.88f, .65f, 1),
                .5f + .5f * Mathf.Sin(Time.time * 3));
        }
    }
}
