using System;
using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class Vitals : MonoBehaviour
    {
        public float MaxHealth { get; private set; }
        public float Health { get; private set; }
        public float MaxMana { get; private set; }
        public float Mana { get; private set; }
        public float ManaRegen = 1;
        public UnitActor Actor { get; set; }
        public float ManaRegenBonus { get; set; }
        public float HealthRegen { get; set; }
        public bool Alive => Health > 0;
        public event Action Changed;
        public event Action Damaged;
        public event Action Died;
        public void Initialize(float hp, float mana = 0) { MaxHealth = Health = hp; MaxMana = Mana = mana; }
        public void Damage(float amount, UnitActor source = null, bool melee = false)
        {
            if (!Alive || amount <= 0) return;
            amount *= WeaponCombatRules.ReceivedDamageMultiplier(Actor);
            if (amount <= 0) return;
            LoseHealth(amount, source, melee);
        }

        public void Kill()
        {
            if (Alive) LoseHealth(Health, null, false);
        }

        void LoseHealth(float amount, UnitActor source, bool melee)
        {
            float previous = Health;
            Health = Mathf.Max(0, Health - amount);
            if(Actor){Actor.Reveal();Actor.LastDamageSource=source;var brain=Actor.GetComponent<UnitBrain>();if(brain)brain.NotifyHit();}
            if (Actor && Actor.Session && Actor.Session.Effects)
                Actor.Session.Effects.Hit(Actor, source, previous - Health, melee);
            Damaged?.Invoke(); Changed?.Invoke();
            if (!Alive) Died?.Invoke();
        }
        public void Heal(float amount) { if (!Alive) return; Health = Mathf.Min(MaxHealth, Health + Mathf.Max(0, amount)); Changed?.Invoke(); }
        public bool SpendMana(float amount)
        {
            if (!Alive || amount < 0 || Mana < amount) return false;
            Mana -= amount; Changed?.Invoke(); return true;
        }
        public void SetManaCapacity(float maximum)
        {
            MaxMana = Mathf.Max(0, maximum); Mana = Mathf.Min(Mana, MaxMana); Changed?.Invoke();
        }
        public void RestoreMana(float amount) { Mana = Mathf.Min(MaxMana, Mana + Mathf.Max(0, amount)); Changed?.Invoke(); }
        public void ScaleHealth(float multiplier) { MaxHealth*=Mathf.Max(.01f,multiplier);Health=Mathf.Min(MaxHealth,Health*Mathf.Max(.01f,multiplier));Changed?.Invoke(); }
        public void ApplyModifiers(StatModifiers previous, StatModifiers next)
        {
            var healthRatio = Health / MaxHealth;
            var manaRatio = MaxMana > 0 ? Mana / MaxMana : 0;
            MaxHealth = MaxHealth / previous.Health * next.Health; Health = MaxHealth * healthRatio;
            MaxMana = MaxMana / previous.Mana * next.Mana; Mana = MaxMana * manaRatio; Changed?.Invoke();
        }
        void Update()
        {
            if (Alive && HealthRegen > 0 && Health < MaxHealth && Time.deltaTime > 0)
                Heal(HealthRegen * Time.deltaTime);
            if (!Alive || Mana >= MaxMana || Time.deltaTime <= 0) return;
            Mana = Mathf.Min(MaxMana, Mana + (ManaRegen + ManaRegenBonus) * Time.deltaTime); Changed?.Invoke();
        }
    }
}
