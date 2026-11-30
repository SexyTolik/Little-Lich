using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LittleLich.Reworked
{
    public sealed class TutorialDirector : MonoBehaviour
    {
        ArenaSession session;
        TutorialSequence sequence;
        Vector2 origin;
        bool primary,secondary,firstSummon,secondSummon,inventory,switched,reward,recovering,exitShown,wheelShown,moved;
        int kills,spawnedEnemies;
        public int LessonRevision { get; private set; }
        public float LastEnemyDeathAt { get; private set; }=-10;
        public bool HasMoved=>moved;
        public bool UsedSecondary=>secondary;
        public bool SummonedFirst=>firstSummon;
        public bool SummonedSecond=>secondSummon;
        public bool SawInventory=>inventory;
        public bool SwitchedWeapon=>switched;
        public bool TookReward=>reward;
        public bool EnemiesRemain=>session.Units.Any(x=>x&&x.Team==Allegiance.Enemy&&x.Vitals.Alive);
        public bool NeedsRetry
        {
            get
            {
                if(EnemiesRemain)return false;
                int slot=Goal==TutorialGoal.SummonFirst&&!firstSummon?0:Goal==TutorialGoal.SummonSecond&&!secondSummon?1:-1;
                if(slot<0)return false;
                int corpses=session.Units.Count(x=>x&&x.Corpse);
                return corpses<session.Summoning.Slots[slot].CorpseCost;
            }
        }
        public bool Active { get; private set; }
        public bool Replay { get; private set; }
        public int Room { get; private set; }
        public bool ReadyForPortal { get; private set; }
        public Vector2 MoveMarker=>origin+Vector2.right*sequence.MoveDistance;
        public TutorialGoal Goal=>sequence.Lessons[Room].Goal;
        public void Initialize(ArenaSession owner,TutorialSequence data,bool replay)
        {
            session=owner;sequence=data;Replay=replay;Active=true;
            Room=replay?0:Mathf.Clamp(PlayerProfile.Load().TutorialRoom,0,data.Lessons.Length-1);
            StartLesson();
        }
        public void AttackPerformed(bool special){if(!Active)return;if(special)secondary=true;else primary=true;}
        public void Summoned(int slot)
        {
            if(!Active)return;
            if(slot==0)firstSummon=true;else secondSummon=true;
            if((slot==0&&Goal==TutorialGoal.SummonFirst)||(slot==1&&Goal==TutorialGoal.SummonSecond))
                while(spawnedEnemies<sequence.Lessons[Room].Enemies.Length)SpawnEnemy();
        }
        public void InventoryOpened(){if(Active)inventory=true;}
        public void WeaponSelected(){if(Active)switched=true;}
        public void RewardClaimed(){if(Active)reward=true;}
        public void EnemyDied(UnitActor unit){if(Active){kills++;LastEnemyDeathAt=Time.unscaledTime;}}
        void Update()
        {
            if(!Active||recovering||!session.CanAct)return;
            bool clear=!session.Units.Any(x=>x&&x.Team==Allegiance.Enemy&&x.Vitals.Alive);
            moved|=Vector2.Distance(MoveMarker,session.Player.transform.position)<=.65f;
            switch(Goal)
            {
                case TutorialGoal.MoveAndAttack:ReadyForPortal=primary&&kills>0&&moved;break;
                case TutorialGoal.SummonFirst:ReadyForPortal=firstSummon&&kills>=sequence.Lessons[Room].Enemies.Length&&clear;break;
                case TutorialGoal.SecondaryAttack:ReadyForPortal=secondary&&clear;break;
                case TutorialGoal.SummonSecond:ReadyForPortal=secondSummon&&clear;break;
                case TutorialGoal.InventoryAndWheel:
                    if(clear&&!wheelShown){wheelShown=true;session.Wallet.Add(Mathf.Max(0,session.Shadow.Price-session.Wallet.Coins));session.Shadow.Arrive();}
                    ReadyForPortal=inventory&&switched&&reward&&clear;break;
            }
            if(ReadyForPortal&&!exitShown){exitShown=true;session.Rooms.ShowExit(false);session.Refresh();}
        }
        public string HintKey
        {
            get
            {
                if(ReadyForPortal)return "tutorial.portal";
                if(NeedsRetry)return "tutorial.retryNeeded";
                switch(Goal)
                {
                    case TutorialGoal.MoveAndAttack:return !moved?"tutorial.move":"tutorial.attack";
                    case TutorialGoal.SummonFirst:return firstSummon?"tutorial.army":SummonHint(0);
                    case TutorialGoal.SecondaryAttack:return secondary?"tutorial.finishFight":"tutorial.secondary";
                    case TutorialGoal.SummonSecond:return secondSummon?"tutorial.knight":SummonHint(1);
                    default:return EnemiesRemain?"tutorial.finishFight":!reward?"tutorial.wheel":!inventory?"tutorial.inventory":!switched?"tutorial.switchWeapon":"tutorial.portal";
                }
            }
        }
        string SummonHint(int slot)
        {
            int total=session.Units.Count(x=>x&&x.Corpse);
            if(total<session.Summoning.Slots[slot].CorpseCost)return slot==0?"tutorial.makeCorpse":"tutorial.makeCorpses";
            if(session.Summoning.NearbyCorpses<session.Summoning.Slots[slot].CorpseCost)return "tutorial.approachCorpse";
            return slot==0?"tutorial.q":"tutorial.e";
        }
        void StartLesson()
        {
            StopAllCoroutines();session.SetTutorialReading(false);LessonRevision++;LastEnemyDeathAt=-10;
            var lesson=sequence.Lessons[Room];
            session.Waves.ResetProgress();session.Shadow.LeaveRoom();
            if(session.InventoryModal)session.Player.GetComponent<StaffEquipment>().ReplaceSlot(-1);
            foreach(var unit in session.Units.ToArray())if(unit&&unit!=session.Player){session.Unregister(unit);unit.gameObject.SetActive(false);Destroy(unit.gameObject);}
            foreach(var pickup in FindObjectsByType<StaffPickup>(FindObjectsSortMode.None))Destroy(pickup.gameObject);
            session.Effects.ClearRoom();session.Run.Clear();session.MinionProgression.Clear();
            var equipment=session.Player.GetComponent<StaffEquipment>();equipment.CancelAttacks();
            equipment.ResetTutorialInventory(sequence.StarterWeapon);
            if(Goal==TutorialGoal.InventoryAndWheel)equipment.ReceiveReward(sequence.TrialWeapon);
            session.Player.Revive();equipment.RefreshPassives();session.Player.Vitals.RestoreMana(session.Player.Vitals.MaxMana);
            session.Summoning.EquipReward(0,sequence.Zombie);session.Summoning.EquipReward(1,Room>=3?sequence.Skeleton:sequence.Zombie);session.Summoning.ResetCooldowns();
            session.Wallet.RestoreCheckpoint(lesson.StartingSouls);session.Rooms.HideExit();session.Rooms.LoadRoom(lesson.Room);
            origin=session.Player.transform.position;
            primary=secondary=firstSummon=secondSummon=inventory=switched=reward=recovering=exitShown=wheelShown=moved=ReadyForPortal=false;kills=0;
            for(int i=0;i<lesson.Zombies;i++)session.Spawn(sequence.Zombie,origin+new Vector2(-.7f-i*.4f,1),Allegiance.Minion);
            for(int i=0;i<lesson.Skeletons;i++)session.Spawn(sequence.Skeleton,origin+new Vector2(.7f+i*.4f,1),Allegiance.Minion);
            spawnedEnemies=0;
            int initial=Goal==TutorialGoal.SummonFirst?1:Goal==TutorialGoal.SummonSecond?Mathf.Max(1,lesson.Enemies.Length-1):lesson.Enemies.Length;
            while(spawnedEnemies<Mathf.Min(initial,lesson.Enemies.Length))SpawnEnemy();
            if(!Replay){var profile=PlayerProfile.Load();profile.TutorialRoom=Room;profile.Save();}
            session.SetPhase(ArenaPhase.Combat);session.ApplyTimeScale();session.Refresh();
        }
        void SpawnEnemy()
        {
            int index=spawnedEnemies++;
            Vector2 point=origin+new Vector2((index%3-1)*1.5f,2.6f+index/3*1.3f);
            var unit=session.Spawn(sequence.Lessons[Room].Enemies[index],point,Allegiance.Enemy);
            unit.WaveDamage=sequence.EnemyDamageMultiplier;unit.SoulReward=1;
        }
        public void RestartLesson()
        {
            if(!Active)return;
            if(session.Paused)session.TogglePause();
            StartLesson();
        }
        public void PlayerDied()
        {
            if(recovering)return;recovering=true;session.SetPhase(ArenaPhase.Loadout);StartCoroutine(Recover());
        }
        IEnumerator Recover(){yield return new WaitForSecondsRealtime(.5f);if(Active)StartLesson();}
        public void EnterPortal()
        {
            if(!Active||!ReadyForPortal)return;
            if(Room+1<sequence.Lessons.Length){Room++;StartLesson();}
            else Finish();
        }
        public void Skip(){if(Active)Finish();}
        void Finish()
        {
            bool replay=Replay;
            if(session.Paused)session.TogglePause();
            if(session.Player.GetComponent<StaffEquipment>().HasPendingWeapon)session.Player.GetComponent<StaffEquipment>().ReplaceSlot(-1);
            session.SetTutorialReading(false);session.Shadow.LeaveRoom();StopAllCoroutines();Active=false;
            if(replay){RunLaunch.ReplayTutorial=false;RunLaunch.ReturningFromReplay=true;Time.timeScale=1;SceneManager.LoadScene("ReworkedMenu");return;}
            var profile=PlayerProfile.Load();profile.TutorialCompleted=true;profile.TutorialRoom=0;profile.Save();
            foreach(var enemy in session.Units.Where(x=>x&&x.Team==Allegiance.Enemy).ToArray()){session.Unregister(enemy);enemy.gameObject.SetActive(false);Destroy(enemy.gameObject);}
            session.Player.Revive();session.Player.GetComponent<StaffEquipment>().RefreshPassives();session.Player.Vitals.RestoreMana(session.Player.Vitals.MaxMana);
            session.Player.GetComponent<StaffEquipment>().CancelAttacks();session.Effects.ClearRoom();
            session.Rooms.HideExit();session.Rooms.LoadRoom();session.Waves.ResetProgress();session.SetPhase(ArenaPhase.Intermission);session.Waves.StartWave();
        }
    }
}
