using UnityEngine;
namespace LittleLich.Reworked
{
    public enum UnitAbility { None, Fireball, ChainLightning, ArrowVolley, DeathExplosion, Lunge }
    public enum UnitMeleeEffect { Auto, Slash, Claw }

    [CreateAssetMenu(menuName="Little Lich/Reworked/Unit")]
    public sealed class UnitDefinition : ScriptableObject
    {
        public string Id, DisplayName;
        public GameObject Prefab;
        public Sprite Icon;
        public bool MirrorLeftFacing;
        public AnimationClip DeathGhostAnimation;
        public float Health, Speed, Vision, Range, Damage, AttackDelay;
        public int Tier, CorpseCost;
        public float ManaCost, SummonCooldown;
        public bool Ranged;

        [Header("Attack animation and timing")]
        [Tooltip("Unit preparation before a melee hit or ordinary ranged shot. Special charged abilities use ChargeSeconds.")]
        [Min(.01f)] public float AttackWindup = .25f;
        [Min(.01f)] public float AttackStrike = .1f;
        [Min(0)] public float AttackRecovery = .2f;
        [Range(20, 180)] public float AttackSwingAngle = 120;
        [Range(0, .3f)] public float AttackBodyMotion = .1f;
        public UnitMeleeEffect MeleeEffect;
        [Header("Combat role")]
        public bool FrontGuard;
        [Range(0,1)] public float GuardDamageMultiplier=.35f;
        [Range(20,180)] public float GuardAngle=120;
        [Min(0)] public float TargetHoldSeconds=1;
        [Min(1)] public int ComboAttacks=1;
        [Min(.01f)] public float ComboWindup=.18f,ComboRecovery=.6f;

        [Header("Special ability")]
        public UnitAbility Ability;
        [Min(0)] public float RetreatDistance;
        [Min(0)] public float RetreatReactionDelay = .45f;
        [Min(0)] public float RetreatMinSeconds = .9f;
        [Min(0)] public float RetreatExitPadding = .8f;
        [Min(0)] public float RetreatSettleSeconds = .4f;
        [Min(.1f)] public float RetreatMaxSeconds=1,RetreatAttackWindow=1;
        [Min(0)] public float ChargeSeconds;
        [Min(0)] public float AbilityRadius;
        [Min(0)] public float AbilitySpeed;
        [Min(0)] public float ExplosionDamage;
        [Min(1)] public int ChainTargets = 3;
        [Range(0, 1)] public float ChainDamageMultiplier = .7f;
        [Range(0, 90)] public float VolleyAngle = 45;
    }
}
