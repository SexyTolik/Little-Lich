using System;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
namespace LittleLich.Reworked
{
    public enum Allegiance { Player, Minion, Enemy }
    [RequireComponent(typeof(Vitals), typeof(Rigidbody2D))]
    public sealed class UnitActor : MonoBehaviour
    {
        public Allegiance Team;
        public SpriteRenderer Graphics;
        public Animator Animator;
        public SpriteRenderer HeldWeapon;
        public UnitDefinition Definition { get; private set; }
        public Vitals Vitals { get; private set; }
        public Rigidbody2D Body { get; private set; }
        public ArenaSession Session { get; private set; }
        public ProgressionState Progression { get; private set; }
        public UnitStatuses Statuses { get; private set; }
        public UnitActor LastDamageSource { get; set; }
        public UnitAttackMotion AttackMotion { get; private set; }
        public UnitVisualSorting VisualSorting { get; private set; }
        public bool CanBeConverted = true, CanBeAnnihilated = true;
        public Vector2 Facing { get; private set; } = Vector2.down;
        public Vector2 Motion { get; private set; }
        public float WaveDamage { get; set; } = 1;
        public int SoulReward { get; set; } = 1;
        public float BaseMana => Session.Balance ? Session.Balance.Mana : 45;
        float BaseHealth => Definition ? Definition.Health : Session.Balance ? Session.Balance.Health : 100;
        public float EnvironmentSpeed = 1, EnvironmentDamage = 1;
        public bool HiddenByRoom { get; internal set; }
        public float RevealedUntil { get; private set; }
        public void Reveal(){RevealedUntil=Time.time+(Session.Rooms&&Session.Rooms.Current.Environment?Session.Rooms.Current.Environment.Balance.RevealSeconds:2);}
        public float Speed => (Definition ? Definition.Speed : Session.Balance ? Session.Balance.MoveSpeed : 3) * Progression.Modifiers.Speed * (Statuses ? Statuses.SpeedMultiplier : 1) * EnvironmentSpeed;
        public bool Corpse { get; private set; }
        public event Action<UnitActor> Killed;
        static Material reactionMaterial;
        static readonly int Reaction = Shader.PropertyToID("_Reaction");
        static readonly int HitFlash = Shader.PropertyToID("_HitFlash");
        MaterialPropertyBlock reactionProperties;
        Tween spriteReaction;
        float lastDamageNumberAt = float.NegativeInfinity;
        int damageNumberLane;
        Vector2 knockback;
        float swing;
        float staggerUntil,flashAge=float.PositiveInfinity,whiteSeconds,redSeconds;
        int flashStartedFrame;
        bool animatorHeld;
        float animatorSpeed;
        public bool IsStaggered=>Vitals!=null&&Vitals.Alive&&Time.time<staggerUntil;
        internal Color DamageFlashColor=>flashAge<whiteSeconds+redSeconds?(flashAge<whiteSeconds?Color.white:new Color(1,.12f,.16f,1)):Color.clear;
        readonly List<(SpriteRenderer Renderer, bool WasEnabled)> hiddenOnDeath = new();
        static readonly int Death = UnityEngine.Animator.StringToHash("Death");
        public bool ManualMovement { get; set; }
        public void Swing() {swing=.15f;Reveal();}
        public void KnockBack(Vector2 impulse) {if(Vitals.Alive)knockback+=impulse;}
        public void Revive()
        {
            ResetDamageFeedback();
            if (AttackMotion) AttackMotion.Cancel();
            Vitals.Initialize(BaseHealth * Progression.Modifiers.Health, Team == Allegiance.Player ? BaseMana * Progression.Modifiers.Mana : 0);
            Corpse=false;knockback=Vector2.zero;Motion=Vector2.zero;
            if(Statuses)Statuses.Clear();
            foreach(var collider in GetComponents<Collider2D>())collider.enabled=true;
            if (Animator) Animator.Rebind();
            foreach (var (renderer, wasEnabled) in hiddenOnDeath)
            {
                if (!renderer) continue;
                renderer.enabled = wasEnabled;
                renderer.forceRenderingOff = false;
            }
            hiddenOnDeath.Clear();
        }
        public void Initialize(ArenaSession session, UnitDefinition definition, Allegiance team, ProgressionState progression = null)
        {
            Session = session; Definition = definition; Team = team; Progression = progression ?? new ProgressionState();
            Vitals = GetComponent<Vitals>(); Body = GetComponent<Rigidbody2D>();
            Body.interpolation=RigidbodyInterpolation2D.Interpolate;
            Vitals.Actor = this;
            if (team == Allegiance.Player && session.Balance) Vitals.ManaRegen = session.Balance.ManaRegen;
            Statuses = GetComponent<UnitStatuses>(); if (!Statuses) Statuses = gameObject.AddComponent<UnitStatuses>(); Statuses.Initialize(this);
            Vitals.Initialize(BaseHealth * Progression.Modifiers.Health, team == Allegiance.Player ? BaseMana * Progression.Modifiers.Mana : 0);
            if (team != Allegiance.Player)
            {
                AttackMotion = GetComponent<UnitAttackMotion>();
                if (!AttackMotion) AttackMotion = gameObject.AddComponent<UnitAttackMotion>();
                AttackMotion.Initialize(this);
            }
            Vitals.Died += Die;
            VisualSorting=gameObject.AddComponent<UnitVisualSorting>();VisualSorting.Initialize(this);
            VisualSorting.SetActive(RoomVisualSorting.EnabledFor(session));
            if (!GetComponent<OcclusionSilhouette>()) gameObject.AddComponent<OcclusionSilhouette>();
            session.Register(this);
        }
        bool EnsureReactionMaterial()
        {
            if (!Graphics) return false;
            if (!reactionMaterial)
            {
                var shader = Resources.Load<Shader>("JuiceSprite");
                if (!shader || !shader.isSupported) return false;
                reactionMaterial = new Material(shader);
            }
            if (reactionProperties == null)
            {
                reactionProperties = new MaterialPropertyBlock();
            }
            Graphics.sharedMaterial=reactionMaterial;return true;
        }
        internal void AnimateSprite(Vector2 worldAxis, float stretch, float flash, float seconds)
        {
            if(!EnsureReactionMaterial())return;
            if (spriteReaction.isAlive) spriteReaction.Stop();
            Vector2 axis = ((Vector2)Graphics.transform.InverseTransformDirection(worldAxis)).normalized;
            Vector4 peak = new Vector4(axis.x, axis.y, stretch, flash);
            SetReaction(peak);
            spriteReaction = Tween.Custom(this, peak, new Vector4(axis.x, axis.y, 0, 0), seconds,
                (unit, value) => unit.SetReaction(value), Ease.OutCubic, useUnscaledTime: true);
        }

        internal void ReactToDamage(JuiceSettings settings)
        {
            Session.Rooms?.Current?.Environment?.RevealUnit(this);
            if(Vitals.Alive&&settings.HitStaggerSeconds>0)
            {
                staggerUntil=Time.time+settings.HitStaggerSeconds;
                GetComponent<UnitBrain>()?.InterruptForStagger();
                GetComponent<StaffEquipment>()?.CancelAttacks();
                Move(Vector2.zero);swing=0;if(Body)Body.linearVelocity=Vector2.zero;
                if(Animator&&!animatorHeld){animatorSpeed=Animator.speed;Animator.speed=0;animatorHeld=true;}
            }
            // Let an in-flight white/red pulse finish instead of flashing white repeatedly
            // when several hits arrive in the same fraction of a second.
            if(flashAge>=whiteSeconds+redSeconds)
            {
                whiteSeconds=Mathf.Max(0,settings.HitWhiteSeconds);redSeconds=Mathf.Max(0,settings.HitRedSeconds);flashAge=0;flashStartedFrame=Time.frameCount;
            }
            ApplyHitFlash();
        }
        void ApplyHitFlash()
        {
            bool active=flashAge<whiteSeconds+redSeconds;
            if(!active&&reactionProperties==null)return;
            if(!EnsureReactionMaterial())return;
            var color=DamageFlashColor;
            Graphics.GetPropertyBlock(reactionProperties);reactionProperties.SetColor(HitFlash,color);Graphics.SetPropertyBlock(reactionProperties);
        }
        void RestoreAnimator()
        {
            if(!animatorHeld)return;if(Animator)Animator.speed=animatorSpeed;animatorHeld=false;
        }
        void ResetDamageFeedback()
        {
            staggerUntil=0;RestoreAnimator();flashAge=float.PositiveInfinity;ApplyHitFlash();
            if(spriteReaction.isAlive)spriteReaction.Stop();if(reactionProperties!=null)SetReaction(Vector4.zero);
        }

        void SetReaction(Vector4 value)
        {
            if (!Graphics) return;
            Graphics.GetPropertyBlock(reactionProperties);
            reactionProperties.SetVector(Reaction, value);
            Graphics.SetPropertyBlock(reactionProperties);
        }

        internal int NextDamageNumberLane()
        {
            damageNumberLane = Time.unscaledTime - lastDamageNumberAt > .34f ? 0 : (damageNumberLane + 1) % 5;
            lastDamageNumberAt = Time.unscaledTime;
            return damageNumberLane;
        }
        public void Move(Vector2 motion)
        {
            Motion = Vector2.ClampMagnitude(motion, 1);
            if (Motion.sqrMagnitude > .01f) Facing = Motion.normalized;
        }
        public void Aim(Vector2 direction) { if (direction.sqrMagnitude > .001f) Facing = direction.normalized; }
        void FixedUpdate()
        {
            if (Vitals == null || !Vitals.Alive || Session.Phase == ArenaPhase.Defeated || Session.Paused) { if (Body) Body.linearVelocity = Vector2.zero; return; }
            if(IsStaggered)
            {
                Body.linearVelocity=knockback;knockback=Vector2.Lerp(knockback,Vector2.zero,1-Mathf.Exp(-12*Time.fixedDeltaTime));return;
            }
            if(ManualMovement)return;
            Body.linearVelocity = Motion * Speed + knockback;
            knockback=Vector2.Lerp(knockback,Vector2.zero,1-Mathf.Exp(-12*Time.fixedDeltaTime));
        }
        void LateUpdate()
        {
            if(!IsStaggered)RestoreAnimator();
            if(!float.IsPositiveInfinity(flashAge))
            {
                if(Time.frameCount!=flashStartedFrame)
                {
                    float next=flashAge+Time.deltaTime;
                    // Keep both colours visible for at least one rendered frame, even at low FPS.
                    flashAge=flashAge<whiteSeconds&&next>=whiteSeconds?whiteSeconds:next;
                }
                ApplyHitFlash();if(flashAge>=whiteSeconds+redSeconds)flashAge=float.PositiveInfinity;
            }
            if (AttackMotion) AttackMotion.SyncSprite();
            if (Graphics && (!VisualSorting||!VisualSorting.Active)) Graphics.sortingOrder = 100 - Mathf.RoundToInt(transform.position.y * 10);
            if (Animator && Vitals != null && Vitals.Alive)
            {
                Vector2 animationDirection = Facing;
                if (Graphics && Definition && Definition.MirrorLeftFacing)
                {
                    bool sideways = Mathf.Abs(Facing.x) > Mathf.Abs(Facing.y);
                    animationDirection = sideways ? new Vector2(Mathf.Sign(Facing.x), 0) : new Vector2(0, Mathf.Sign(Facing.y));
                    Graphics.flipX = sideways && Facing.x < 0;
                }
                Animator.SetFloat("Horizontal", animationDirection.x);
                Animator.SetFloat("Vertical", animationDirection.y);
                Animator.SetBool("IsMoving", Motion.sqrMagnitude > .01f&&!IsStaggered);
            }
            swing=Mathf.Max(0,swing-Time.deltaTime);
            if (HeldWeapon && Graphics && Vitals != null && Vitals.Alive) { HeldWeapon.sortingOrder = Graphics.sortingOrder + 1; HeldWeapon.transform.localPosition = (Vector3)(Facing * (.3f+swing*2)); HeldWeapon.transform.right = Facing; }
            if (AttackMotion) AttackMotion.Tick();
            if(VisualSorting)VisualSorting.Sync();
        }
        void Die()
        {
            staggerUntil=0;RestoreAnimator();
            Session.Rooms?.Current.Environment?.RevealUnit(this);
            if (AttackMotion) AttackMotion.Cancel();
            if(Statuses)Statuses.Clear();
            Motion = Vector2.zero; Body.linearVelocity = Vector2.zero;
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true))
            {
                // Enemy bodies remain as summonable corpses; the player disappears on death.
                if ((renderer == Graphics && Team != Allegiance.Player) || renderer.forceRenderingOff) continue;
                hiddenOnDeath.Add((renderer, renderer.enabled));
                renderer.forceRenderingOff = true;
            }
            Corpse = Team == Allegiance.Enemy;
            if (Graphics && Definition && Definition.MirrorLeftFacing) Graphics.flipX = false;
            if (Animator)
            {
                foreach (var parameter in Animator.parameters)
                {
                    if (parameter.nameHash != Death) continue;
                    if (parameter.type == AnimatorControllerParameterType.Trigger) Animator.SetTrigger(Death);
                    if (parameter.type == AnimatorControllerParameterType.Bool) Animator.SetBool(Death, true);
                    break;
                }
            }
            Killed?.Invoke(this); Session.UnitDied(this);
            if (Team != Allegiance.Player) Destroy(gameObject, Corpse ? 30 : .8f);
        }
        void OnDestroy()
        {
            if (spriteReaction.isAlive) spriteReaction.Stop();
            if (Vitals != null) Vitals.Died -= Die;
            if (Session) Session.Unregister(this);
        }
        void OnDisable(){ResetDamageFeedback();}
    }
}
