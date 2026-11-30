using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class UnitStatuses : MonoBehaviour
    {
        UnitActor actor, poisonSource;
        float slowedUntil, slowFactor = 1, brokenUntil, vulnerability = 1;
        float poisonedUntil, poisonDamage, poisonTick;
        float birdUntil, birdTick, birdDamage;
        int birds;
        float markedUntil;
        public bool Marked => Time.time < markedUntil;
        public void Mark(float seconds) => markedUntil=Time.time+seconds;
        UnitActor birdSource;
        readonly SpriteRenderer[] birdVisuals = new SpriteRenderer[3];
        public float SpeedMultiplier => Time.time < slowedUntil ? slowFactor : 1;
        public float DamageTakenMultiplier => Time.time < brokenUntil ? vulnerability : 1;
        public int BirdStacks => Time.time < birdUntil ? birds : 0;
        public bool Poisoned => Time.time < poisonedUntil;
        public void Clear()
        {
            slowedUntil=brokenUntil=poisonedUntil=birdUntil=markedUntil=0;birds=0;
            foreach(var visual in birdVisuals)if(visual)visual.enabled=false;
        }
        public void Initialize(UnitActor owner) { actor = owner; }
        public void Slow(float multiplier, float duration) { slowFactor = Mathf.Clamp01(multiplier); slowedUntil = Time.time + duration; }
        public void BreakArmor(float multiplier, float duration) { vulnerability = Mathf.Max(1, multiplier); brokenUntil = Time.time + duration; }
        public void Poison(UnitActor source, float damagePerSecond, float duration)
        { poisonSource = source; poisonDamage = damagePerSecond; poisonedUntil = Time.time + duration; poisonTick = Time.time + 1; }
        public void AddBird(UnitActor source, float damagePerSecond, float duration)
        {
            birdSource = source; birds = Mathf.Min(3, BirdStacks + 1); birdDamage = damagePerSecond; birdUntil = Time.time + duration; if (birdTick < Time.time) birdTick = Time.time + 1;
            for(int i=0;i<birds;i++)if(!birdVisuals[i]){var go=new GameObject("Golden bird stack",typeof(SpriteRenderer));go.transform.SetParent(transform,false);birdVisuals[i]=go.GetComponent<SpriteRenderer>();birdVisuals[i].sprite=WeaponVfx.PixelSprite("bird");birdVisuals[i].sortingOrder=450;WeaponVfx.Apply(birdVisuals[i],"bird");go.transform.localScale*=.65f;}
        }
        void Update()
        {
            if (!actor || !actor.Session.CanAct || !actor.Vitals.Alive) return;
            while (poisonSource && poisonTick <= poisonedUntil && Time.time >= poisonTick) { poisonTick += 1; WeaponCombatRules.Deal(poisonSource, actor, poisonDamage, 0, false, periodic: true); }
            while (birdSource && birdTick <= birdUntil && Time.time >= birdTick) { birdTick += 1; WeaponCombatRules.Deal(birdSource, actor, birdDamage * birds, 0, false, periodic: true); }
            for(int i=0;i<3;i++)if(birdVisuals[i]){birdVisuals[i].enabled=i<BirdStacks;float angle=Time.time*3+i*Mathf.PI*2/3;birdVisuals[i].transform.localPosition=new Vector3(Mathf.Cos(angle)*.5f,.5f+Mathf.Sin(angle)*.25f);}
        }
    }
}
