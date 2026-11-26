using UnityEngine;

namespace LittleLich.Reworked
{
    // Visual lifetime follows gameplay time; room ownership handles early cleanup.
    public sealed class WeaponSpriteEffect : MonoBehaviour
    {
        SpriteRenderer graphics;
        float age, lifetime, growth;
        Vector3 initialScale;
        Color tint;
        Vector2 velocity;
        WeaponVfxPool pool;
        public void SetPool(WeaponVfxPool owner) { pool = owner; }
        public void Initialize(SpriteRenderer renderer, float duration, float expansion, Vector2 drift)
        {
            age = 0; graphics = renderer; lifetime = Mathf.Max(.01f, duration); growth = expansion;
            initialScale = transform.localScale; tint = renderer.color; velocity = drift;
        }
        void Update()
        {
            age += Time.deltaTime;
            if (age >= lifetime) { pool.Release(this); return; }
            float t = age / lifetime;
            transform.position += (Vector3)(velocity * Time.deltaTime);
            transform.localScale = initialScale * Mathf.Lerp(1, growth, t);
            graphics.color = new Color(tint.r, tint.g, tint.b, tint.a * (1 - t * t));
        }
    }
}
