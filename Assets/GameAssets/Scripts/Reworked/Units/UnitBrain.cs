using System.Collections.Generic;
using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class UnitBrain : MonoBehaviour
    {
        static readonly float[] RetreatAngles = { 0, -35, 35, -70, 70 };
        static readonly Color LightningColor = new Color(1, .3f, .22f);
        static readonly Color LungeColor = new Color(1, .77f, .23f);

        readonly HashSet<UnitActor> hit = new HashSet<UnitActor>();
        readonly List<Collider2D> lungeColliders = new List<Collider2D>();
        UnitActor actor, target;
        Collider2D bodyCollider;
        Vector2 direction, lungeDirection;
        float nextThink, nextAttack, chargeEnds, lungeRemaining;
        SpriteRenderer chargeMarker;
        enum AttackStage { Ready, Windup, Strike, Recovery }
        AttackStage attackStage;
        UnitActor attackTarget;
        Vector2 attackFacing;
        float attackAt, recoveryUntil;
        bool attackRanged;
        enum RetreatStage { Calm, Reacting, Escaping, Settling }
        RetreatStage retreatStage;
        UnitActor retreatThreat;
        float retreatReadyAt, retreatUntil, settleUntil;
        UnitDefinition Definition => actor.Definition;
        Vector2 Position => actor.Body.position;
        float Damage => Definition.Damage * actor.Progression.Modifiers.Damage * actor.WaveDamage;

        void Start()
        {
            actor = GetComponent<UnitActor>();
            bodyCollider = GetComponent<Collider2D>();
        }

        void Update()
        {
            if (!actor || !actor.Session || actor.Vitals == null) return;
            if (!actor.Vitals.Alive || !actor.Session.CanAct)
            {
                actor.Move(Vector2.zero);
                if (!actor.Vitals.Alive || actor.Session.Phase == ArenaPhase.Defeated) ResetAbility();
                return;
            }

            if (lungeRemaining > 0) return;
            if (chargeEnds > 0)
            {
                UpdateCharge();
                return;
            }
            if (Definition.Ability == UnitAbility.Fireball && UpdateRetreat()) return;
            if (attackStage != AttackStage.Ready)
            {
                UpdateAttackSequence();
                return;
            }

            if (Time.time >= nextThink)
            {
                nextThink = Time.time + .25f;
                target = FindTarget();
                Vector2 destination = target ? target.transform.position : actor.Session.Player.transform.position;
                float stopDistance = target ? Definition.Range * .8f : 1.8f;
                direction = Vector2.Distance(Position, destination) > stopDistance || (target && !CanHit(target))
                    ? actor.Session.Navigation.Direction(Position, destination)
                    : Vector2.zero;
            }

            if (!CanHit(target))
            {
                actor.Move(direction);
                return;
            }

            actor.Move(Vector2.zero);
            actor.Aim((Vector2)target.transform.position - Position);
            if (Time.time >= nextAttack) Attack();
        }

        UnitActor FindTarget()
        {
            if (Definition.Ability == UnitAbility.ChainLightning)
            {
                var minion = NearestHostile(Position, Definition.Range, minionsOnly: true, clearShot: true);
                if (minion) return minion;
                var player = actor.Session.Player;
                if (CanHit(player)) return player;
            }
            var nearest = NearestHostile(Position, Definition.Vision);
            return nearest ? nearest : actor.Team == Allegiance.Enemy ? actor.Session.Player : null;
        }

        UnitActor NearestHostile(Vector2 origin, float range, bool minionsOnly = false, bool clearShot = false, bool excludeHit = false)
        {
            UnitActor nearest = null;
            float best = range * range;
            foreach (var unit in actor.Session.Units)
            {
                if (!Hostile(unit) || (minionsOnly && unit.Team != Allegiance.Minion) || (excludeHit && hit.Contains(unit))) continue;
                Vector2 point = unit.transform.position;
                float distance = (point - origin).sqrMagnitude;
                if (distance > best || (clearShot && !actor.Session.Navigation.ClearShot(origin, point))) continue;
                nearest = unit;
                best = distance;
            }
            return nearest;
        }

        bool Hostile(UnitActor unit) => unit && unit.Vitals.Alive &&
            (unit.Team == Allegiance.Enemy) != (actor.Team == Allegiance.Enemy);

        bool CanHit(UnitActor unit) => Hostile(unit) &&
            Vector2.Distance(Position, unit.transform.position) <= Definition.Range &&
            actor.Session.Navigation.ClearShot(Position, unit.transform.position);

        Vector2 RetreatFrom(UnitActor threat)
        {
            Vector2 away = Position - (Vector2)threat.transform.position;
            if (away.sqrMagnitude < .001f) away = -actor.Facing;
            foreach (float angle in RetreatAngles)
            {
                Vector2 candidate = Rotate(away.normalized, angle);
                if (actor.Session.Navigation.ClearShot(Position, Position + candidate * .85f)) return candidate;
            }
            return Vector2.zero;
        }

        bool UpdateRetreat()
        {
            if (retreatStage == RetreatStage.Settling)
            {
                if (Time.time < settleUntil) { actor.Move(Vector2.zero); return true; }
                retreatStage = RetreatStage.Calm;
            }
            if (retreatStage == RetreatStage.Escaping)
            {
                var nearby = NearestHostile(Position, Definition.RetreatDistance + Definition.RetreatExitPadding);
                if (Time.time >= retreatUntil && !nearby)
                {
                    retreatStage = RetreatStage.Settling;
                    settleUntil = Time.time + Definition.RetreatSettleSeconds;
                    nextAttack = Mathf.Max(nextAttack, settleUntil);
                    actor.Move(Vector2.zero);
                    return true;
                }
                if (!Hostile(retreatThreat)) retreatThreat = nearby;
                actor.Move(retreatThreat ? RetreatFrom(retreatThreat) : Vector2.zero);
                return true;
            }
            var threat = NearestHostile(Position, Definition.RetreatDistance);
            if (!threat) { retreatStage = RetreatStage.Calm; retreatThreat = null; return false; }
            if (retreatStage == RetreatStage.Calm)
            {
                retreatStage = RetreatStage.Reacting;
                retreatThreat = threat;
                retreatReadyAt = Time.time + Definition.RetreatReactionDelay;
            }
            if (Time.time < retreatReadyAt) return false;
            retreatStage = RetreatStage.Escaping;
            retreatUntil = Time.time + Definition.RetreatMinSeconds;
            ResetOrdinaryAttack();
            actor.Move(RetreatFrom(retreatThreat ? retreatThreat : threat));
            return true;
        }

        void Attack()
        {
            if (Definition.Ability == UnitAbility.ChainLightning || Definition.Ability == UnitAbility.Lunge)
            {
                chargeEnds = Time.time + Mathf.Max(.01f, Definition.ChargeSeconds);
                bool lunge = Definition.Ability == UnitAbility.Lunge;
                chargeMarker = WeaponVfx.Marker("Unit attack charge", lunge ? "rune" : "enemy-charge", Position + Vector2.up * .7f,
                    lunge ? LungeColor : LightningColor);
                chargeMarker.transform.SetParent(transform, true);
                actor.AttackMotion?.Begin(actor.Facing, Definition.ChargeSeconds, true);
                UpdateChargeVisual();
                return;
            }

            SetCooldown();
            if (actor.Team != Allegiance.Player)
            {
                attackTarget = target;
                attackFacing = actor.Facing;
                attackRanged = Definition.Ranged || Definition.Ability == UnitAbility.Fireball || Definition.Ability == UnitAbility.ArrowVolley;
                attackStage = AttackStage.Windup;
                attackAt = Time.time + Mathf.Max(.01f, Definition.AttackWindup);
                actor.AttackMotion?.Begin(attackFacing, Definition.AttackWindup, attackRanged);
                return;
            }
            ReleaseOrdinaryAttack();
        }

        void UpdateAttackSequence()
        {
            actor.Move(Vector2.zero);
            actor.Aim(attackFacing);
            if (attackStage == AttackStage.Recovery)
            {
                if (Time.time >= recoveryUntil) attackStage = AttackStage.Ready;
                return;
            }
            if (Time.time < attackAt) return;
            if (attackStage == AttackStage.Windup)
            {
                actor.AttackMotion?.Release(attackFacing);
                if (!attackRanged)
                {
                    attackStage = AttackStage.Strike;
                    attackAt = Time.time + Mathf.Max(.01f, Definition.AttackStrike) * .5f;
                    return;
                }
            }
            attackStage = AttackStage.Recovery;
            recoveryUntil = Time.time + Mathf.Max(.01f, Definition.AttackStrike) * (attackRanged ? 1 : .5f) + Mathf.Max(0, Definition.AttackRecovery);
            if (!attackRanged)
            {
                var color = new Color(1,.52f,.35f);
                actor.Session.Effects.Attack(Position + attackFacing * .4f, attackFacing, color, false);
                bool armed = Definition.MeleeEffect == UnitMeleeEffect.Slash ||
                    (Definition.MeleeEffect == UnitMeleeEffect.Auto && actor.HeldWeapon && actor.HeldWeapon.sprite);
                WeaponVfx.Burst(actor.Session.Effects.Root, armed ? "slash" : "enemy-claw",
                    Position + attackFacing * (Definition.Range * .45f), Definition.Range * 1.2f,
                    Color.Lerp(color,Color.white,.45f), attackFacing, growth:1.1f);
            }
            // Lock the strike at the start of the windup; dodging out of reach or behind cover avoids damage.
            if (!CanHit(attackTarget)) return;
            if (!attackRanged && Vector2.Dot(attackFacing, ((Vector2)attackTarget.transform.position - Position).normalized) < .15f) return;
            target = attackTarget;
            ReleaseOrdinaryAttack();
        }

        void ReleaseOrdinaryAttack()
        {
            switch (Definition.Ability)
            {
                case UnitAbility.Fireball:
                    CombatProjectile.Launch(actor, actor.Facing, Definition.AbilitySpeed, Damage, Definition.AbilityRadius,
                        false, WeaponVfx.PixelSprite("fireball"));
                    break;
                case UnitAbility.ArrowVolley:
                    LaunchArrow(actor.Facing);
                    LaunchArrow(Rotate(actor.Facing, Definition.VolleyAngle));
                    LaunchArrow(Rotate(actor.Facing, -Definition.VolleyAngle));
                    break;
                default:
                    if (Definition.Ranged) LaunchArrow(actor.Facing);
                    else
                    {
                        if (!actor.AttackMotion) actor.Swing();
                        var color = actor.Team == Allegiance.Enemy ? new Color(1,.52f,.35f) : Color.white;
                        if (!actor.AttackMotion) actor.Session.Effects.Attack(Position + actor.Facing * .4f, actor.Facing, color, false);
                        WeaponCombatRules.Deal(actor, target, Damage, melee: true);
                        target.KnockBack(actor.Facing * 2);
                    }
                    break;
            }
        }

        void ResetOrdinaryAttack()
        {
            attackStage = AttackStage.Ready;
            attackTarget = null;
            if (actor.AttackMotion && actor.AttackMotion.Active) actor.AttackMotion.Cancel();
        }

        void LaunchArrow(Vector2 facing) =>
            CombatProjectile.Launch(actor, facing, 6, Damage, .45f, false, actor.Session.ArrowSprite);

        static Vector2 Rotate(Vector2 facing, float angle) => Quaternion.Euler(0, 0, angle) * (Vector3)facing;

        void SetCooldown()
        {
            var passive = WeaponCombatRules.Passives(actor);
            float multiplier = actor.Team == Allegiance.Minion && passive != null ? passive.MinionAttackIntervalMultiplier : 1;
            nextAttack = Time.time + Mathf.Max(.2f, Definition.AttackDelay * multiplier);
        }

        void UpdateCharge()
        {
            UpdateChargeVisual();
            if (Time.time < chargeEnds) return;

            ClearChargeMarker();
            chargeEnds = 0;
            SetCooldown();
            if (Definition.Ability == UnitAbility.ChainLightning) target = FindTarget();
            if (!CanHit(target)) return;

            actor.Aim((Vector2)target.transform.position - Position);
            actor.AttackMotion?.Release(actor.Facing);
            if (Definition.Ability == UnitAbility.ChainLightning) CastLightning();
            else
            {
                hit.Clear();
                lungeDirection = actor.Facing;
                lungeRemaining = Definition.Range;
                actor.ManualMovement = true;
                actor.Body.linearVelocity = Vector2.zero;
                actor.Move(lungeDirection);
                actor.AnimateSprite(lungeDirection, .32f, 0, .25f);
                actor.Session.Effects.Dust(Position, lungeDirection, false);
            }
        }

        void UpdateChargeVisual()
        {
            if (chargeMarker)
            {
                float progress = 1 - Mathf.Clamp01((chargeEnds - Time.time) / Mathf.Max(.01f, Definition.ChargeSeconds));
                float pulse = 1 + .15f * Mathf.Sin(progress * progress * 38);
                float scale = Mathf.Lerp(.85f, 1.8f, progress) * pulse;
                if (chargeMarker.sprite)
                {
                    // Keep the telegraph compact regardless of the sprite's source resolution/PPU.
                    Vector3 parentScale = chargeMarker.transform.parent.lossyScale;
                    Vector3 bounds = chargeMarker.sprite.bounds.size;
                    float diameter = Mathf.Max(bounds.x * Mathf.Abs(parentScale.x), bounds.y * Mathf.Abs(parentScale.y));
                    scale = Mathf.Lerp(.45f, .8f, progress) * pulse / Mathf.Max(.001f, diameter);
                }
                chargeMarker.transform.localScale = Vector3.one * scale;
                Color tint = Definition.Ability == UnitAbility.Lunge ? LungeColor : LightningColor;
                chargeMarker.color = Color.Lerp(tint, Color.white, progress * .7f);
            }
        }

        void CastLightning()
        {
            actor.Session.Effects.Attack(Position, actor.Facing, LightningColor, true);
            hit.Clear();
            var victim = target;
            Vector2 origin = Position;
            float damage = Damage;
            for (int i = 0; i < Definition.ChainTargets && victim; i++)
            {
                Vector2 point = victim.transform.position;
                WeaponVfx.Lightning(origin, point, LightningColor, actor.Session.Effects.Root);
                WeaponVfx.Burst(actor.Session.Effects.Root, "impact", point, .7f, Color.Lerp(LightningColor, Color.white, .65f));
                hit.Add(victim);
                WeaponCombatRules.Deal(actor, victim, damage);
                origin = point;
                damage *= Definition.ChainDamageMultiplier;
                victim = NearestHostile(origin, Definition.AbilityRadius, minionsOnly: true, clearShot: true, excludeHit: true);
                if (!victim) victim = NearestHostile(origin, Definition.AbilityRadius, clearShot: true, excludeHit: true);
            }
        }

        void FixedUpdate()
        {
            if (lungeRemaining <= 0 || !actor || !actor.Vitals.Alive || !actor.Session.CanAct) return;

            float step = Mathf.Min(lungeRemaining, Mathf.Max(.1f, Definition.AbilitySpeed) * Time.fixedDeltaTime);
            Vector2 start = Position;
            Vector2 end = start + lungeDirection * step;
            bool blocked = !actor.Session.Navigation.ClearShot(start, end);
            if (blocked)
            {
                float clear = 0;
                float wall = step;
                for (int i = 0; i < 6; i++)
                {
                    float probe = (clear + wall) * .5f;
                    if (actor.Session.Navigation.ClearShot(start, start + lungeDirection * probe)) clear = probe;
                    else wall = probe;
                }
                end = start + lungeDirection * clear;
            }

            // Sweep the travelled segment so each enemy is hit once, even across multiple physics ticks.
            float distance = Vector2.Distance(start, end);
            for (int i = 0; i < actor.Session.Units.Count; i++)
            {
                var unit = actor.Session.Units[i];
                if (!Hostile(unit)) continue;
                Vector2 point = unit.transform.position;
                if ((point - start).sqrMagnitude > (step + Definition.AbilityRadius + 1) * (step + Definition.AbilityRadius + 1)) continue;
                var collider = unit.GetComponent<Collider2D>();
                if (collider && collider.isActiveAndEnabled && !Physics2D.GetIgnoreCollision(bodyCollider, collider))
                {
                    Physics2D.IgnoreCollision(bodyCollider, collider);
                    lungeColliders.Add(collider);
                }
                if (hit.Contains(unit)) continue;
                float along = Mathf.Clamp(Vector2.Dot(point - start, lungeDirection), 0, distance);
                if (Vector2.Distance(point, start + lungeDirection * along) > Definition.AbilityRadius ||
                    !actor.Session.Navigation.ClearShot(start, point)) continue;
                hit.Add(unit);
                WeaponCombatRules.Deal(actor, unit, Damage, melee: true);
            }

            actor.Body.position = end;
            lungeRemaining -= step;
            if (blocked || lungeRemaining <= .001f)
            {
                actor.AnimateSprite(lungeDirection, -.25f, 0, .19f);
                actor.Session.Effects.Dust(end, lungeDirection, true);
                ResetAbility();
            }
        }

        void ResetAbility()
        {
            retreatStage = RetreatStage.Calm;
            retreatThreat = null;
            ResetOrdinaryAttack();
            ClearChargeMarker();
            chargeEnds = 0;
            if (actor.ManualMovement)
            {
                actor.ManualMovement = false;
                actor.Move(Vector2.zero);
            }
            if (bodyCollider && bodyCollider.isActiveAndEnabled)
                foreach (var collider in lungeColliders)
                    if (collider && collider.isActiveAndEnabled) Physics2D.IgnoreCollision(bodyCollider, collider, false);
            lungeColliders.Clear();
            lungeRemaining = 0;
        }

        void OnDisable()
        {
            if (actor) ResetAbility();
        }

        public void ResetForRoom()
        {
            ResetAbility();
            target = null;
            nextThink = 0;
        }

        void ClearChargeMarker()
        {
            if (chargeMarker) Destroy(chargeMarker.gameObject);
            chargeMarker = null;
        }
    }
}
