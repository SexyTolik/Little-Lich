using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace LittleLich.Reworked
{
    public enum SummonBlock { None, Inactive, Cooldown, ArmyFull, Corpses, Mana }

    public readonly struct SummonStatus
    {
        public readonly SummonBlock Block;
        public readonly int CorpsesNearby, CorpsesRequired;
        public readonly float Mana, Cooldown;
        public bool Ready => Block == SummonBlock.None;
        public SummonStatus(SummonBlock block, int nearby, int required, float mana, float cooldown)
        { Block = block; CorpsesNearby = nearby; CorpsesRequired = required; Mana = mana; Cooldown = cooldown; }
    }

    public sealed class SummoningService : MonoBehaviour
    {
        public int Capacity=5;
        public float Radius=3;
        public UnitDefinition[] Slots { get; } = new UnitDefinition[2];
        readonly float[] readyAt = new float[2];
        ArenaSession session;
        public int Count => session.Units.Count(x=>x && x.Team==Allegiance.Minion && x.Vitals.Alive);
        public void Initialize(ArenaSession value)
        {
            session = value;
            Slots[0] = Slots[1] = session.Balance ? session.Balance.StarterMinion : session.MinionTypes[0];
            if (!session.Balance) return;
            Capacity = session.Balance.ArmyCapacity;
            Radius = session.Balance.CorpseRange + session.CorpseRadiusBonus;
        }

        public void EquipReward(int slot, UnitDefinition type)
        {
            if (slot < 0 || slot >= Slots.Length || !type) return;
            Slots[slot] = type;
        }
        public void Select(int slot,UnitDefinition type)
        {
            if(slot<0||slot>1||!type||session.Phase!=ArenaPhase.Loadout) return;
            Slots[slot]=type; session.Refresh();
        }
        public float Remaining(int slot) => Mathf.Max(0,readyAt[slot]-Time.time);
        public float ManaCost(UnitDefinition definition)
        {
            var passive=WeaponCombatRules.Passives(session.Player);
            return definition.ManaCost * (1 - (passive == null ? 0 : passive.SummonDiscount));
        }
        public int NearbyCorpses => session.Units.Count(x=>x && x.Corpse && Vector2.Distance(x.transform.position,session.Player.transform.position)<=Radius);
        public SummonStatus Status(int slot)
        {
            var definition = slot >= 0 && slot < Slots.Length ? Slots[slot] : null;
            int nearby = NearbyCorpses;
            if (!definition) return new SummonStatus(SummonBlock.Inactive, nearby, 0, 0, 0);
            float mana = ManaCost(definition), cooldown = Remaining(slot);
            var block = !session.CanAct ? SummonBlock.Inactive : cooldown > 0 ? SummonBlock.Cooldown :
                Count >= Capacity && !(session.Tutorial&&session.Tutorial.SkeletonReplacement(slot)) ? SummonBlock.ArmyFull : nearby < definition.CorpseCost ? SummonBlock.Corpses :
                !session.Player.Vitals.CanAfford(mana) ? SummonBlock.Mana : SummonBlock.None;
            return new SummonStatus(block, nearby, definition.CorpseCost, mana, cooldown);
        }
        public bool Summon(int slot)
        {
            if(slot<0||slot>1||!session.CanAct) return false;
            var status = Status(slot);
            if (!status.Ready)
            {
                if (status.Block == SummonBlock.ArmyFull) session.ShowNotice("notice.army");
                else if (status.Block == SummonBlock.Corpses) session.ShowNotice("summon.missingCorpses", status.CorpsesRequired - status.CorpsesNearby);
                else if (status.Block == SummonBlock.Mana) session.ShowNotice("summon.missingMana", status.Mana - session.Player.Vitals.Mana);
                return false;
            }
            var definition=Slots[slot];
            var corpses=session.Units.Where(x=>x && x.Corpse && Vector2.Distance(x.transform.position,session.Player.transform.position)<=Radius).OrderBy(x=>(x.transform.position-session.Player.transform.position).sqrMagnitude).Take(definition.CorpseCost).ToArray();
            if(corpses.Length<definition.CorpseCost) {session.ShowNotice("notice.corpses", definition.CorpseCost);return false;}
            if(!session.Player.Vitals.SpendMana(ManaCost(definition))) {session.ShowNotice("notice.mana");return false;}
            // Only the required skeleton lesson may replace a zombie, after every summon check succeeds.
            var replacement=session.Tutorial?session.Tutorial.SkeletonReplacement(slot):null;
            if(replacement)replacement.Vitals.Kill();
            var position = corpses.Length == 0 ? session.Player.transform.position : corpses[corpses.Length - 1].transform.position;
            foreach(var corpse in corpses) {session.Unregister(corpse);Destroy(corpse.gameObject);}
            session.Spawn(definition,position,Allegiance.Minion);if(session.Effects)session.Effects.Summon(position);readyAt[slot]=Time.time+definition.SummonCooldown;session.Tutorial?.Summoned(slot);session.Refresh();return true;
        }
        public void ResetCooldowns(){readyAt[0]=readyAt[1]=0;}
    }
}
