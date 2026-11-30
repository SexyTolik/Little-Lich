using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PrimeTween;
using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class ArenaShop : MonoBehaviour
    {
        public enum Stage { Hidden, Available, Open, Spinning, ChoosingSlot, Result }
        public readonly struct Reward
        {
            public readonly StaffDefinition Weapon;
            public readonly UnitDefinition Minion;
            public readonly RunUpgradeDefinition Upgrade;
            public Reward(StaffDefinition weapon){Weapon=weapon;Minion=null;Upgrade=null;}
            public Reward(UnitDefinition minion){Weapon=null;Minion=minion;Upgrade=null;}
            public Reward(RunUpgradeDefinition upgrade){Weapon=null;Minion=null;Upgrade=upgrade;}
            public string Name=>Upgrade?ReworkedText.Get("run."+Upgrade.Id):Weapon?ReworkedText.Name(Weapon):ReworkedText.Name(Minion);
            public string Description=>Upgrade?ReworkedText.Format("run."+Upgrade.Id+".desc",Upgrade.Kind==RunUpgradeKind.ManaOnMinionKill?Upgrade.Amount:Upgrade.Amount*100,Upgrade.DurationSeconds):ReworkedText.Get(Weapon?"wheel.weaponInfo":"wheel.minionInfo");
        }
        public Stage State { get; private set; }
        public IReadOnlyList<Reward> Sectors=>sectors;
        public int Winner { get; private set; }=-1;
        public float Rotation { get; private set; }
        public bool Rerolled { get; private set; }
        public bool FreeUsed { get; private set; }
        public int Price=>(int)Math.Min(int.MaxValue,session.Balance.SpinPrice+(long)Mathf.Max(0,session.Waves.Wave-1)*session.Balance.SpinPricePerWave);
        public bool IsModal=>State>=Stage.Open;

        public Reward Preview=>Winner>=0&&Winner<sectors.Count?sectors[Winner]:default;
        public bool CanReroll=>State==Stage.Result&&!Rerolled&&session.Wallet.Coins>=Price;
        readonly List<Reward> sectors=new List<Reward>(4);
        ArenaSession session;Tween spinMotion;bool claimed,offered;
        public void Initialize(ArenaSession owner)
        {
            session=owner;
        }
        public void Arrive()
        {
            // One offer per cleared room; re-entrant clear notifications cannot reset a spin.
            if(offered)return;offered=true;
            sectors.Clear();Rotation=0;Winner=-1;FreeUsed=Rerolled=claimed=false;
            Draw();State=Stage.Open;session.SetPhase(ArenaPhase.Intermission);session.ApplyTimeScale();session.Refresh();
        }
        void Draw()
        {
            sectors.Clear();var config=session.Balance.WheelRewards;
            if(config)
            {
                sectors.Add(new Reward(Pick(config.Weapon,config.Fallback)));
                sectors.Add(new Reward(Pick(config.Army,config.Fallback)));
                sectors.Add(new Reward(Pick(config.Runes,config.Fallback)));
                var gear=EquipmentReward(config.WeaponEquipmentChance);sectors.Add(gear.Weapon||gear.Minion?gear:new Reward(config.Fallback));
            }
            else for(int i=0;i<4;i++)sectors.Add(EquipmentReward(.5f));
        }
        RunUpgradeDefinition Pick(RunUpgradeDefinition[] list,RunUpgradeDefinition fallback)
        {
            var options=list==null?Array.Empty<RunUpgradeDefinition>():Array.FindAll(list,x=>x&&!session.Run.Owns(x)&&(x.Kind!=RunUpgradeKind.WeaponCooldown||session.Run.WeaponCooldown>session.Balance.WheelRewards.MinimumCooldownMultiplier+.0001f));
            return options.Length>0?options[UnityEngine.Random.Range(0,options.Length)]:fallback;
        }
        Reward EquipmentReward(float weaponChance)
        {
            var equipment=session.Player.GetComponent<StaffEquipment>();
            var weapons=Array.FindAll(session.Balance.Weapons,x=>x&&!equipment.Slots.Contains(x));
            var minions=session.Balance.Minions.Select(x=>x.Unit).Where(x=>x&&!session.Summoning.Slots.Contains(x)).ToArray();
            if(weapons.Length>0&&(minions.Length==0||UnityEngine.Random.value<weaponChance))return new Reward(weapons[UnityEngine.Random.Range(0,weapons.Length)]);
            if(minions.Length>0)return new Reward(minions[UnityEngine.Random.Range(0,minions.Length)]);return default;
        }
        public void Spin(){if(State!=Stage.Open||FreeUsed||sectors.Count!=4)return;FreeUsed=true;BeginSpin();}
        public void Reroll(){if(!CanReroll||!session.Wallet.Spend(Price))return;Rerolled=true;Winner=-1;Draw();BeginSpin();}
        void BeginSpin(){State=Stage.Spinning;Winner=UnityEngine.Random.Range(0,4);session.Refresh();StartCoroutine(Animate());}
        IEnumerator Animate()
        {
            float from=Rotation,target=from-1080-(Winner*90+from%360+360)%360;
            spinMotion=Tween.Custom(this,from,target,Mathf.Max(.1f,session.Balance.SpinSeconds),(shop,value)=>shop.Rotation=value,Ease.OutCubic,useUnscaledTime:true);
            while(spinMotion.isAlive)yield return null;
            if(!session.Player.Vitals.Alive)yield break;
            Rotation=target;State=Stage.Result;session.Effects.Play(JuiceSound.Pickup,.55f);session.Refresh();
        }
        public void Claim()
        {
            if(State!=Stage.Result||claimed)return;claimed=true;var reward=Preview;
            if(reward.Minion){State=Stage.ChoosingSlot;session.Refresh();return;}
            Continue();if(reward.Upgrade)session.Run.Apply(reward.Upgrade,session);
            if(reward.Weapon)session.Player.GetComponent<StaffEquipment>().ReceiveReward(reward.Weapon);
            session.Tutorial?.RewardClaimed();
        }
        public void ChooseSlot(int slot){if(State!=Stage.ChoosingSlot||slot< -1||slot>1)return;if(slot>=0)session.Summoning.EquipReward(slot,Preview.Minion);Continue();session.Tutorial?.RewardClaimed();}
        public void Skip(){if(State!=Stage.Open)return;claimed=true;Continue();session.Tutorial?.RewardClaimed();}
        void Continue(){State=Stage.Hidden;session.ApplyTimeScale();session.Refresh();}
        public void LeaveRoom(){StopAllCoroutines();if(spinMotion.isAlive)spinMotion.Stop();State=Stage.Hidden;offered=false;sectors.Clear();session.ApplyTimeScale();}
        void OnDestroy(){if(spinMotion.isAlive)spinMotion.Stop();}
    }
}
