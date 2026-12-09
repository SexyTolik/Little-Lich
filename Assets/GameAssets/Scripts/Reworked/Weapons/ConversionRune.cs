using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class ConversionRune : MonoBehaviour
    {
        UnitActor source;
        CircleCollider2D contact;
        float expires;
        bool triggered;

        public static ConversionRune Create(UnitActor owner, WeaponAttackDefinition attack)
        {
            Vector2 point = owner.transform.position;
            var marker = WeaponVfx.Marker("Conversion rune", "rune", point, attack.Tint);
            if(WeaponVfx.Library && WeaponVfx.Library.Find("rune")?.Sprite)marker.color=Color.white;
            marker.sortingOrder = 90 - Mathf.RoundToInt(point.y * 10);
            float glyphRadius = marker.sprite.bounds.extents.x;
            var go = marker.gameObject;
            go.transform.localScale = Vector3.one * (Mathf.Max(.1f, attack.Radius) / glyphRadius);
            go.transform.SetParent(owner.Session.Effects.Root, true);
            RoomVisualSorting.Assign(marker,owner.Session,RoomVisualSorting.GroundDetails);
            var rune = go.AddComponent<ConversionRune>();
            rune.source = owner;
            rune.expires = Time.time + Mathf.Max(.1f, attack.Duration);
            rune.contact = go.AddComponent<CircleCollider2D>();
            rune.contact.radius = glyphRadius;
            rune.contact.isTrigger = true;
            return rune;
        }
        void Update()
        {
            if (!source || !source.Vitals.Alive || Time.time >= expires) Destroy(gameObject);
        }

        void OnTriggerEnter2D(Collider2D other) => TryConvert(other);
        void OnTriggerStay2D(Collider2D other) => TryConvert(other);

        void TryConvert(Collider2D other)
        {
            if (triggered || !isActiveAndEnabled || !source || !source.Vitals.Alive ||
                Time.time >= expires || !source.Session.CanAct) return;
            var enemy = other.GetComponentInParent<UnitActor>();
            if (!enemy || !enemy.gameObject.activeInHierarchy || enemy.Team != Allegiance.Enemy || !enemy.Vitals.Alive) return;
            if (!source.Session.ConvertEnemy(enemy)) return;
            triggered = true;
            WeaponVfx.Burst(source.Session.Effects.Root,"healing",transform.position,1.2f,tint:new Color(.82f,.6f,1),drift:Vector2.up);
            contact.enabled = false;
            Destroy(gameObject);
        }
    }
}
