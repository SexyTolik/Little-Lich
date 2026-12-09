using System;
using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class StaffEquipment : MonoBehaviour
    {
        public StaffDefinition InitialStaff;
        public StaffDefinition[] Slots { get; } = new StaffDefinition[3];
        public int EquippedSlot { get; private set; }
        public StaffDefinition Current => Slots[EquippedSlot];
        public int WeaponCount
        {
            get { int count = 0; foreach (var weapon in Slots) if (weapon) count++; return count; }
        }
        public StaffPickup PendingPickup { get; private set; }
        public StaffDefinition PendingReward { get; private set; }
        public StaffDefinition PendingDefinition => PendingPickup ? PendingPickup.Definition : PendingReward;
        public bool HasPendingWeapon => PendingDefinition;
        public event Action Changed;
        UnitActor owner;
        WeaponAttackExecutor executor;
        float nextSpell, nextMelee;
        StaffDefinition appliedPassives;
        public float SpellRemaining => Mathf.Max(0, nextSpell - Time.time);
        public float PrimaryRemaining => Mathf.Max(0,nextMelee-Time.time);
        public float SecondaryManaCost => Current && owner && owner.Vitals != null ? Current.Secondary ? Current.Secondary.Cost(owner.Vitals) : Current.Spell ? Current.Spell.ManaCost : 0 : 0;
        public float PrimaryManaCost => Current && Current.Primary && owner && owner.Vitals != null ? Current.Primary.Cost(owner.Vitals) : 0;
        internal void ResetCooldowns() {nextSpell=nextMelee=0;}
        internal void RefreshPassives()=>ApplyPassives();
        internal void ResetTutorialInventory(StaffDefinition starter)
        {
            Initialize();executor.Cancel();
            Array.Clear(Slots,0,Slots.Length);EquippedSlot=0;
            Equip(starter,false);ResetCooldowns();
        }
        public void CancelAttacks() { if (executor) executor.Cancel(); }
        void Start() { Initialize(); if(!Current)Equip(InitialStaff, false); }
        void Initialize()
        {
            if(!owner)owner=GetComponent<UnitActor>();
            if(!executor){executor=GetComponent<WeaponAttackExecutor>();if(!executor)executor=gameObject.AddComponent<WeaponAttackExecutor>();executor.Initialize(owner);}
        }
        public void Equip(StaffDefinition staff, bool dropCurrent = true)
        {
            if (!staff) return;
            Initialize();
            if (dropCurrent && Current) StaffPickup.Drop(Current, (Vector2)transform.position + Vector2.right * .65f);
            Slots[EquippedSlot] = staff;
            ApplyEquippedWeapon();
            Changed?.Invoke();
        }
        void ApplyEquippedWeapon()
        {
            executor.Cancel();
            if (owner.HeldWeapon) owner.HeldWeapon.sprite = Current.Sprite;
            ApplyPassives();
            // Slot selection keeps both cooldowns so switching cannot bypass them.
        }
        public bool PickUp(StaffPickup pickup)
        {
            if (!pickup || Time.time < pickup.AvailableAt || !owner.Vitals.Alive || Vector2.Distance(transform.position,pickup.transform.position) > 1.4f) return false;
            if (HasPendingWeapon) return false;
            int slot = Array.FindIndex(Slots, weapon => !weapon);
            if (slot < 0)
            {
                PendingPickup = pickup;
                owner.Session.InventoryModal = true;
                owner.Session.ApplyTimeScale();
                Changed?.Invoke();
                return true;
            }
            Slots[slot] = pickup.Definition;
            pickup.AvailableAt = float.PositiveInfinity;
            owner.Session.Effects.Pickup(pickup.transform.position);
            Destroy(pickup.gameObject);
            Changed?.Invoke();
            return true;
        }

        public bool SelectSlot(int slot)
        {
            if (slot < 0 || slot >= Slots.Length || !Slots[slot] || !owner.Vitals.Alive || !owner.Session.CanAct || HasPendingWeapon) return false;
            if (slot == EquippedSlot) { Changed?.Invoke(); return true; }
            EquippedSlot = slot;
            ApplyEquippedWeapon();
            Changed?.Invoke();
            owner.Session.Tutorial?.WeaponSelected();
            return true;
        }

        public int SalePrice(int slot)
        {
            if (slot < 0 || slot >= Slots.Length || !Slots[slot]) return 0;
            var balance = owner.Session.Balance;
            return Mathf.Max(balance.MinimumWeaponSale, Mathf.FloorToInt(Slots[slot].Price * balance.WeaponSaleFraction));
        }

        public bool CanSellSlot(int slot) => slot >= 0 && slot < Slots.Length && Slots[slot] &&
            owner && owner.Vitals.Alive && owner.Session.CanAct && !HasPendingWeapon && WeaponCount > 1;

        public bool ReceiveReward(StaffDefinition weapon)
        {
            Initialize();
            if (!weapon || !owner.Vitals.Alive || HasPendingWeapon) return false;
            int slot = Array.FindIndex(Slots, item => !item);
            if (slot >= 0)
            {
                Slots[slot] = weapon;
                owner.Session.Effects.Pickup(transform.position);
            }
            else
            {
                PendingReward = weapon;
                owner.Session.InventoryModal = true;
                owner.Session.ApplyTimeScale();
            }
            Changed?.Invoke();
            owner.Session.Refresh();
            return true;
        }

        public bool SellSlot(int slot)
        {
            if (!CanSellSlot(slot)) return false;
            int price = SalePrice(slot);
            Slots[slot] = null;
            if (slot == EquippedSlot)
            {
                for (int offset = 1; offset < Slots.Length; offset++)
                {
                    int next = (slot + offset) % Slots.Length;
                    if (!Slots[next]) continue;
                    EquippedSlot = next;
                    ApplyEquippedWeapon();
                    break;
                }
            }
            owner.Session.Wallet.Add(price);
            owner.Session.Refresh();
            Changed?.Invoke();
            return true;
        }

        public void ReplaceSlot(int slot)
        {
            if (!HasPendingWeapon) return;
            if (slot >= 0 && slot < Slots.Length && owner.Vitals.Alive)
            {
                Vector2 dropPoint = PendingPickup ? (Vector2)PendingPickup.transform.position : (Vector2)transform.position + owner.Facing * .65f;
                if (Slots[slot])
                {
                    if (PendingReward) owner.Session.Wallet.Add(SalePrice(slot));
                    else StaffPickup.Drop(Slots[slot], dropPoint);
                }
                Slots[slot] = PendingDefinition;
                EquippedSlot = slot;
                ApplyEquippedWeapon();
                if (PendingPickup)
                {
                    PendingPickup.AvailableAt = float.PositiveInfinity;
                    Destroy(PendingPickup.gameObject);
                }
            }
            PendingPickup = null;
            PendingReward = null;
            owner.Session.InventoryModal = false;
            owner.Session.ApplyTimeScale();
            Changed?.Invoke();
            owner.Session.Refresh();
        }
        public bool Cast()
        {
            if(Current && Current.Secondary){bool used=UseAttack(Current.Secondary,ref nextSpell);if(used)owner.Session.Tutorial?.AttackPerformed(true);return used;}
            if (!Current || !Current.Spell || Time.time < nextSpell || !owner.Session.CanAct) return false;
            var spell = Current.Spell;
            if (!owner.Vitals.SpendMana(spell.ManaCost)) { owner.Session.ShowNotice("notice.mana"); return false; }
            nextSpell = Time.time + spell.Cooldown*owner.Session.Run.WeaponCooldown;
            CombatProjectile.Launch(owner, owner.Facing, spell.Speed, spell.Damage * owner.Progression.Modifiers.Damage, spell.Radius, spell.HealAllies, spell.Sprite, spell.Animator, spell.ImpactEffect);
            owner.Session.Tutorial?.AttackPerformed(true);
            return true;
        }
        public void Melee()
        {
            if(Current && Current.Primary){if(UseAttack(Current.Primary,ref nextMelee))owner.Session.Tutorial?.AttackPerformed(false);return;}
            if (!Current || Time.time < nextMelee || !owner.Session.CanAct) return;
            nextMelee = Time.time + Current.MeleeCooldown*owner.Session.Run.WeaponCooldown;
            owner.Session.Tutorial?.AttackPerformed(false);
            owner.Swing();
            owner.Session.Rooms?.Current.Environment?.Melee(owner,transform.position,owner.Facing,Current.MeleeRange,Current.MeleeDamage*owner.Progression.Modifiers.Damage);
            UnitActor nearest=null;float distance=Current.MeleeRange;
            Vector2 center=(Vector2)transform.position+owner.Facing*.3f;
            owner.Session.Effects.Attack(center, owner.Facing, Color.cyan, false);
            WeaponVfx.Burst(owner.Session.Effects.Root,"slash",center+owner.Facing*(Current.MeleeRange*.4f),Current.MeleeRange*1.35f,Color.white,owner.Facing,growth:1.15f);
            foreach (var unit in owner.Session.Units)
                if (unit && unit.Team == Allegiance.Enemy && unit.Vitals.Alive && Vector2.Distance(center, unit.transform.position) < distance)
                    {nearest=unit;distance=Vector2.Distance(center,unit.transform.position);}
            if(nearest) {WeaponCombatRules.Deal(owner,nearest,Current.MeleeDamage*owner.Progression.Modifiers.Damage, melee: true);nearest.KnockBack(owner.Facing*Current.Knockback);}
        }
        bool UseAttack(WeaponAttackDefinition attack,ref float nextUse)
        {
            Initialize();
            if(!owner.Session || !owner.Session.CanAct || !owner.Vitals.Alive || Time.time<nextUse || !executor.CanExecute(attack))return false;
            if(!owner.Vitals.SpendMana(attack.Cost(owner.Vitals))){owner.Session.ShowNotice("notice.mana");return false;}
            nextUse=Time.time+attack.Cooldown*owner.Session.Run.WeaponCooldown;executor.Execute(attack);return true;
        }
        void ApplyPassives()
        {
            if(!owner || owner.Vitals==null || !Current)return;
            owner.Vitals.SetManaCapacity(owner.BaseMana * owner.Progression.Modifiers.Mana*Current.Passives.MaxManaMultiplier);
            owner.Vitals.ManaRegenBonus=Current.Passives.ManaRegenBonus;appliedPassives=Current;
        }
        void Update()
        {
            if(!owner || owner.Vitals==null || !Current)return;
            if(appliedPassives!=Current)ApplyPassives();
            if(!owner.Session.CanAct)return;
            if(!owner.Vitals.Alive){executor.Cancel();return;}
            if(Current.Passives.MinionRegenFraction>0)
                foreach(var unit in owner.Session.Units)if(unit&&unit.Team==Allegiance.Minion&&unit.Vitals.Alive)unit.Vitals.Heal(unit.Vitals.MaxHealth*Current.Passives.MinionRegenFraction*Time.deltaTime);
        }
        void OnDisable()
        {
            if(executor)executor.Cancel();
            if(owner && owner.Vitals!=null){owner.Vitals.ManaRegenBonus=0;if(owner.Progression!=null)owner.Vitals.SetManaCapacity(owner.BaseMana * owner.Progression.Modifiers.Mana);}
            appliedPassives=null;
        }
    }
}
