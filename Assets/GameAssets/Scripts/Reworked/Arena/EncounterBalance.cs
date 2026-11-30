using System;
using System.Collections.Generic;
using UnityEngine;
namespace LittleLich.Reworked
{
    [CreateAssetMenu(menuName="Little Lich/Encounters")]
    public sealed class EncounterBalance : ScriptableObject
    {
        [Serializable] public sealed class Group { public UnitDefinition Unit; [Min(1)] public int Count=1; }
        [Serializable] public sealed class Encounter { public string Id; [Min(1)] public int FirstRoom=1; public Group[] Groups; }
        public Encounter[] FirstEight, Endless;
        [Min(1)] public int MaxAlive=8,MaxTotal=18,MaxBlueMages=1,MaxRanged=2;
        [Min(1)] public float MaxHealthMultiplier=1.5f;
        [Min(0)] public float HealthGrowth=.03f,DamageGrowth=.03f;
        [Min(1)] public int RoomsPerReinforcement=3;
        public List<UnitDefinition> Compose(int room)
        {
            Encounter encounter=null;
            if(room<=FirstEight.Length)encounter=FirstEight[room-1];
            else
            {
                var available=Array.FindAll(Endless,x=>x!=null&&x.FirstRoom<=room);
                if(available.Length>0)encounter=available[UnityEngine.Random.Range(0,available.Length)];
            }
            var result=new List<UnitDefinition>();
            if(encounter?.Groups!=null)foreach(var group in encounter.Groups)if(group.Unit)
                for(int i=0;i<group.Count&&result.Count<MaxTotal;i++)result.Add(group.Unit);
            if(room>FirstEight.Length&&encounter?.Groups!=null)
            {
                var reinforcement=Array.Find(encounter.Groups,x=>x.Unit&&!IsRanged(x.Unit));
                if(reinforcement!=null)for(int i=0;i<(room-FirstEight.Length)/Mathf.Max(1,RoomsPerReinforcement)&&result.Count<MaxTotal;i++)result.Add(reinforcement.Unit);
            }
            return result;
        }
        public bool CanSpawn(UnitDefinition definition,ArenaSession session)
        {
            int blue=0,ranged=0;
            foreach(var unit in session.Units)
            {
                if(!unit||unit.Team!=Allegiance.Enemy||!unit.Vitals.Alive)continue;
                if(unit.Definition.Ability==UnitAbility.Fireball)blue++;
                if(IsRanged(unit.Definition))ranged++;
            }
            return (definition.Ability!=UnitAbility.Fireball||blue<MaxBlueMages)&&(!IsRanged(definition)||ranged<MaxRanged);
        }
        public static bool IsRanged(UnitDefinition unit)=>unit.Ranged||unit.Ability==UnitAbility.Fireball||unit.Ability==UnitAbility.ChainLightning||unit.Ability==UnitAbility.ArrowVolley;
    }
}
