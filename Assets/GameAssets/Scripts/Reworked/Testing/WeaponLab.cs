using System.Collections;
using System.Linq;
using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class WeaponLab : MonoBehaviour
    {
        public ArenaSession Session;
        public StaffDefinition[] Weapons;
        public bool FreezeBrains = true;
        public int Selected { get; private set; }
        public StaffEquipment Equipment => Session.Player.GetComponent<StaffEquipment>();
        public bool Ready { get; private set; }
        IEnumerator Start()
        {
#if !UNITY_EDITOR
            gameObject.SetActive(false);
            yield break;
#else
            while(Session.Summoning==null)yield return null;
            Session.IsWeaponLab=true;Session.Begin();Ready=true;ResetRoom();Select(0);
#endif
        }
        public void Select(int index)
        {
            if(!Ready||index<0||index>=Weapons.Length)return;
            Selected=index;Equipment.Equip(Weapons[index],false);ClearDrops();Session.Notify(Weapons[index].DisplayName);
        }
        public void Refill()
        {
            if(!Ready)return;
            Session.Player.Vitals.Heal(Session.Player.Vitals.MaxHealth);Session.Player.Vitals.RestoreMana(Session.Player.Vitals.MaxMana);
        }
        public UnitActor SpawnEnemy(Vector2 point,float health=300)
        {
            var actor=Session.Spawn(Session.EnemyTypes[0],point,Allegiance.Enemy);actor.Vitals.Initialize(health);
            SetBrain(actor);return actor;
        }
        public UnitActor SpawnAlly(int type,Vector2 point)
        {
            var actor=Session.Spawn(Session.MinionTypes[type],point,Allegiance.Minion);SetBrain(actor);return actor;
        }
        void SetBrain(UnitActor actor){var brain=actor.GetComponent<UnitBrain>();if(brain)brain.enabled=!FreezeBrains;actor.Move(Vector2.zero);actor.Body.linearVelocity=Vector2.zero;}
        public void ToggleBrains(){FreezeBrains=!FreezeBrains;foreach(var unit in Session.Units)if(unit&&unit.Team!=Allegiance.Player)SetBrain(unit);}
        public void ResetRoom()
        {
            if(!Ready)return;
            Equipment.GetComponent<WeaponAttackExecutor>()?.Cancel();
            foreach(var unit in Session.Units.ToArray())if(unit&&unit!=Session.Player){Session.Unregister(unit);unit.gameObject.SetActive(false);Destroy(unit.gameObject);}
            foreach(var projectile in FindObjectsByType<WeaponProjectile>(FindObjectsSortMode.None))Destroy(projectile.gameObject);
            foreach(var rune in FindObjectsByType<ConversionRune>(FindObjectsSortMode.None))Destroy(rune.gameObject);
            ClearDrops();
            Session.Player.Revive();Equipment.Equip(Weapons[Selected],false);Equipment.ResetCooldowns();
            Session.Player.transform.position=new Vector2(0,-4);Session.Player.Move(Vector2.zero);Session.Player.Body.linearVelocity=Vector2.zero;
            for(int i=0;i<4;i++)SpawnEnemy(new Vector2(-1.5f+i,-.5f+i%2));
            SpawnAlly(0,new Vector2(-2,-3));SpawnAlly(1,new Vector2(-1,-2.5f));SpawnAlly(2,new Vector2(-2,-2));
            Session.SetPhase(ArenaPhase.Intermission);Refill();Session.Notify("ЛКМ / ПКМ — атаки. Выберите оружие слева. Противники имеют по 300 HP.");
        }
        public void DamageParty()
        {
            foreach(var unit in Session.Units)if(unit&&unit.Team!=Allegiance.Enemy&&unit.Vitals.Alive)unit.Vitals.Damage(unit.Vitals.MaxHealth*.4f);
        }
        public void MakeCorpses()
        {
            for(int i=0;i<5;i++){var enemy=SpawnEnemy((Vector2)Session.Player.transform.position+new Vector2((i-2)*.4f,1),1);enemy.Vitals.Damage(10);}
        }
        public void ClearDrops(){foreach(var item in FindObjectsByType<StaffPickup>(FindObjectsSortMode.None))Destroy(item.gameObject);}
    }
}
