using UnityEngine;

namespace LittleLich.Reworked
{
    // Applied after UnitActor's normal facing/weapon pose, over the existing idle/walk sprites.
    public sealed class UnitAttackMotion : MonoBehaviour
    {
        UnitActor actor;
        Transform body;
        Vector3 bodyPosition, bodyScale;
        Quaternion bodyRotation;
        Vector2 facing;
        float started, windup, strike, recovery;
        bool active, ranged;
        SpriteRenderer castFocus;
        SpriteRenderer animationSource;
        float lastElapsed;
        public bool Active => active;

        public void Initialize(UnitActor owner)
        {
            actor = owner;
            // Some atlases animate a renderer on the physics root. Keep those bindings intact,
            // and copy the animated sprite into a movable visual child instead of moving the collider.
            if (actor.Graphics && actor.Graphics.transform == transform)
            {
                animationSource = actor.Graphics;
                var go = new GameObject("Attack visual", typeof(SpriteRenderer));
                go.layer = animationSource.gameObject.layer;
                go.transform.SetParent(transform, false);
                var visual = go.GetComponent<SpriteRenderer>();
                visual.sprite = animationSource.sprite; visual.color = animationSource.color;
                visual.flipX = animationSource.flipX; visual.flipY = animationSource.flipY;
                visual.sharedMaterial = animationSource.sharedMaterial;
                visual.sortingLayerID = animationSource.sortingLayerID;
                visual.maskInteraction = animationSource.maskInteraction;
                animationSource.forceRenderingOff = true;
                actor.Graphics = visual;
            }
            body = actor.Graphics && actor.Graphics.transform != transform ? actor.Graphics.transform : null;
            if (body) { bodyPosition = body.localPosition; bodyScale = body.localScale; bodyRotation = body.localRotation; }
        }
        public void Begin(Vector2 direction, float preparation, bool projectile)
        {
            Cancel(); facing = direction.normalized; ranged = projectile;
            windup = Mathf.Max(.01f, preparation); strike = Mathf.Max(.01f, actor.Definition.AttackStrike);
            recovery = Mathf.Max(.01f, actor.Definition.AttackRecovery); started = Time.time; lastElapsed = 0; active = true;
            if (projectile && actor.Definition.Ability == UnitAbility.Fireball)
            {
                if (!castFocus)
                {
                    var go = new GameObject("Fireball gathering", typeof(SpriteRenderer));
                    go.transform.SetParent(transform, false); castFocus = go.GetComponent<SpriteRenderer>();
                }
                WeaponVfx.Apply(castFocus, "enemy-fireball");
                castFocus.enabled = true;
            }
        }
        public void Release(Vector2 direction)
        {
            if (!active) return;
            if (castFocus) castFocus.enabled = false;
            facing = direction.normalized;
            started = Time.time - windup;
            lastElapsed = windup;
        }
        public void SyncSprite()
        {
            if (!animationSource || !actor.Graphics) return;
            actor.Graphics.sprite = animationSource.sprite;
            actor.Graphics.color = animationSource.color;
            actor.Graphics.enabled = animationSource.enabled;
        }
        public void Tick()
        {
            if (!active) return;
            if (!actor || actor.Vitals == null || !actor.Vitals.Alive) { Cancel(); return; }
            float elapsed = actor.Session.CanAct ? Time.time - started : lastElapsed;
            lastElapsed = elapsed;
            if (elapsed >= windup + strike + recovery) { Cancel(); return; }
            float pose;
            if (elapsed < windup) pose = -Smooth(elapsed / windup);
            else if (elapsed < windup + strike) pose = Mathf.Lerp(-1, 1, Smooth((elapsed - windup) / strike));
            else pose = 1 - Smooth((elapsed - windup - strike) / recovery);
            float lean = actor.Definition.AttackBodyMotion;
            if (castFocus && castFocus.enabled && castFocus.sprite)
            {
                castFocus.enabled = elapsed < windup;
                castFocus.sortingOrder = actor.Graphics ? actor.Graphics.sortingOrder + 2 : 450;
                if(actor.Graphics)castFocus.sortingLayerID=actor.Graphics.sortingLayerID;
                castFocus.transform.position = transform.position + (Vector3)(facing * .4f);
                castFocus.transform.right = facing;
                float diameter = Mathf.Max(castFocus.sprite.bounds.size.x, castFocus.sprite.bounds.size.y);
                float parent = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
                castFocus.transform.localScale = Vector3.one * (Mathf.Lerp(.16f,.4f,Mathf.Clamp01(elapsed/windup)) / Mathf.Max(.001f,diameter*parent));
            }
            if (body)
            {
                Vector3 localDirection = body.parent.InverseTransformVector(facing);
                body.localPosition = bodyPosition + localDirection * (pose * lean);
                body.localRotation = bodyRotation * Quaternion.Euler(0, 0, -facing.x * pose * (ranged ? 5 : 11));
                float squash = pose < 0 ? -pose * .07f : pose * -.04f;
                body.localScale = Vector3.Scale(bodyScale, new Vector3(1 + squash, 1 - squash, 1));
            }
            if (actor.HeldWeapon)
            {
                var weapon = actor.HeldWeapon.transform;
                Vector3 worldOffset = facing * (.3f + pose * (ranged ? .07f : .18f));
                weapon.position = transform.position + worldOffset;
                float angle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
                weapon.rotation = Quaternion.Euler(0, 0, angle + (ranged ? pose * 10 : pose * actor.Definition.AttackSwingAngle * .5f));
            }
        }
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        public void Cancel()
        {
            if (castFocus) castFocus.enabled = false;
            if (body) { body.localPosition = bodyPosition; body.localRotation = bodyRotation; body.localScale = bodyScale; }
            if (actor && actor.HeldWeapon)
            {
                actor.HeldWeapon.transform.position = transform.position + (Vector3)(actor.Facing * .3f);
                actor.HeldWeapon.transform.right = actor.Facing;
            }
            active = false;
        }
        void OnDisable() { Cancel(); }
    }
}
