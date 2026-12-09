using PrimeTween;
using TMPro;
using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class ArenaEffects : MonoBehaviour
    {
        public GameObject EnemyGhost, PlayerGhost, DeathBurst, SummonBurst;
        static readonly Color DustColor = new Color(.73f, .67f, .51f, .64f);
        static readonly Color SoulColor = new Color(.76f, .39f, 1);
        static readonly Color FireColor = new Color(1, .39f, .15f);
        readonly System.Random variation = new System.Random();
        ArenaSession session;
        ArenaCamera arenaCamera;
        TMP_FontAsset font;
        JuiceAudio feedbackAudio;
        ParticleSystem pixels;
        Material particleMaterial, numberMaterial;
        int damageNumbers, roomGeneration;
        float nextStep;
        public RisingGhost PlayerDeathGhost { get; private set; }
        public Transform Root { get; private set; }

        internal void Initialize(ArenaSession owner)
        {
            session = owner;
            Root = new GameObject("Transient Room Effects").transform;
            Root.SetParent(transform, false);
            if (Camera.main) arenaCamera = Camera.main.GetComponent<ArenaCamera>();
            var hud = FindAnyObjectByType<ArenaHud>();
            font = hud && hud.Font ? hud.Font : TMP_Settings.defaultFontAsset;
            feedbackAudio = JuiceAudio.On(gameObject);
            feedbackAudio.Volume = session.Feedback.SoundVolume;
        }

        public void Hit(UnitActor target, UnitActor source, float amount, bool melee)
        {
            if (amount <= 0) return;
            var settings = session.Feedback;
            bool killed = !target.Vitals.Alive;
            bool heavy = melee && amount >= settings.HeavyMeleeDamage;
            bool armor = target.Definition && (target.Definition.Id == "KnightData" || target.Definition.Ability == UnitAbility.Lunge);
            Vector2 point = target.transform.position;
            Vector2 away = source ? (point - (Vector2)source.transform.position).normalized : -target.Facing;
            if (away == Vector2.zero) away = Vector2.right;
            target.ReactToDamage(settings);
            target.AnimateSprite(away, heavy || killed ? -.27f : -.16f, 0, heavy || killed ? .16f : .10f);

            Color color = armor ? new Color(.84f, .9f, 1) : new Color(1, .56f, .24f);
            Emit(point + Vector2.up * .15f, color, heavy || killed ? 11 : 5, away * 2, 3, .24f, .095f);
            Emit(point, new Color(.73f, .17f, .24f), armor ? 0 : 4, away, 1.8f, .32f, .075f);
            if (settings.DamageNumbers) DamageNumber(target, point, amount, heavy || killed);

            Play(armor ? JuiceSound.Armor : JuiceSound.Impact, target.Team == Allegiance.Player ? .7f : .43f);
            if (heavy || killed) Play(JuiceSound.Bass, heavy ? .64f : .43f);
            if (killed || heavy)
                session.RequestHitStop(killed ? settings.FinisherHitStopFrames : settings.HeavyHitStopFrames);
            if (arenaCamera && (heavy || (target.Team == Allegiance.Player && (killed || amount >= settings.HeavyPlayerDamage))))
                arenaCamera.Impact(settings.CameraShake * (target.Team == Allegiance.Player ? .85f : .55f));
        }

        public void Attack(Vector2 point, Vector2 direction, Color color, bool ranged)
        {
            Emit(point, Color.Lerp(color, Color.white, .7f), 1, direction * .25f, 0, .085f, .25f);
            Emit(point, Color.Lerp(color, Color.white, .45f), ranged ? 7 : 4, direction * 3, 1.6f, .14f, .12f);
            Play(ranged ? JuiceSound.Cast : JuiceSound.Swing, ranged ? .35f : .32f);
        }

        public void Trail(Vector2 point, Vector2 direction, Color tint)
        {
            var smoke = Color.Lerp(tint, new Color(.37f, .34f, .43f), .68f);
            smoke.a = .65f;
            Emit(point, smoke, 2, -direction * .7f, .45f, .27f, .09f);
        }

        public void Recovery(Vector2 point)
        {
            WeaponVfx.Burst(Root,"healing",point + Vector2.up * .3f,drift:Vector2.up*.7f,growth:1.1f);
            Emit(point, new Color(.43f, 1, .6f), 8, Vector2.up * 1.8f, .8f, .4f, .1f);
        }

        public void Debris(Vector2 point, Color color)
        {
            Emit(point, color, 6, Vector2.zero, 2.8f, .29f, .1f);
        }

        public void Crumble(GameObject prop, float lifetime, Color color)
        {
            Tween.Scale(prop.transform, Vector3.zero, .12f, Ease.InQuad,
                startDelay: Mathf.Max(0, lifetime - .12f))
                .OnComplete(() =>
                {
                    if (!prop) return;
                    Debris(prop.transform.position, color);
                    Destroy(prop);
                });
        }

        public void Dust(Vector2 point, Vector2 direction, bool landing)
        {
            Emit(point, DustColor, landing ? 12 : 5, direction * -.7f, landing ? 2.7f : 1.5f, .34f, .15f);
            if (landing) Play(JuiceSound.Bass, .46f);
        }

        public void Footstep(Vector2 point, Vector2 direction)
        {
            if (Time.time < nextStep) return;
            nextStep = Time.time + .29f;
            Emit(point, DustColor, 3, direction * -.6f, .65f, .22f, .08f);
            Play(JuiceSound.Step, .25f);
        }

        public void Explosion(Vector2 point, float radius, Color? tint = null)
        {
            WeaponVfx.Burst(Root,"impact",point,Mathf.Clamp(radius, .7f, 2.5f),Color.Lerp(tint ?? FireColor,Color.white,.5f),growth:1.7f);
            Emit(point, tint ?? FireColor, 23, Vector2.zero, Mathf.Clamp(radius * 4, 4, 11), .39f, .18f);
            Emit(point, DustColor, 18, Vector2.zero, Mathf.Clamp(radius * 2, 2, 7), .5f, .24f);
            if (arenaCamera) arenaCamera.Impact(session.Feedback.CameraShake);
            Play(JuiceSound.Bass, .85f);
            Play(JuiceSound.Burst, .73f);
        }

        public void Soul(Vector2 point)
        {
            Emit(point, SoulColor, 6, Vector2.up * 1.7f, 1.1f, .44f, .095f);
            Play(JuiceSound.Soul, .48f);
        }

        public void Pickup(Vector2 point)
        {
            Emit(point, new Color(1, .78f, .35f), 11, Vector2.up * 2, 2.2f, .36f, .11f);
            Play(JuiceSound.Pickup, .65f);
        }

        public void Play(JuiceSound sound, float volume)
        {
            feedbackAudio.Volume = session.Feedback.SoundVolume;
            feedbackAudio.Play(sound, volume);
        }

        public void Death(UnitActor unit)
        {
            if (!unit || unit.Vitals.Alive) return;
            bool player = unit.Team == Allegiance.Player;
            var ghostPrefab = player && PlayerGhost ? PlayerGhost : EnemyGhost;
            var ghostClip = unit.Definition ? unit.Definition.DeathGhostAnimation : null;
            if (ghostClip)
            {
                var ghost = new GameObject("Rising Ghost", typeof(SpriteRenderer), typeof(Animator));
                ghost.transform.SetParent(Root, false);
                ghost.transform.position = unit.transform.position;
                ghost.AddComponent<RisingGhost>().PlaySpriteAnimation(ghostClip);
            }
            else if (ghostPrefab)
            {
                var ghost = Instantiate(ghostPrefab, unit.transform.position, Quaternion.identity, Root)
                    .AddComponent<RisingGhost>();
                if (player) PlayerDeathGhost = ghost;
            }
            Burst(DeathBurst,unit.transform.position);
            Debris(unit.transform.position, new Color(.7f, .56f, .49f));
            if (player) Play(JuiceSound.Defeat, .8f);
        }
        public void Summon(Vector2 point)
        {
            Burst(SummonBurst, point);
            Emit(point, SoulColor, 13, Vector2.up, 2.5f, .41f, .14f);
            Play(JuiceSound.Summon, .55f);
        }
        void Burst(GameObject prefab,Vector2 point) {if(prefab){var fx=Instantiate(prefab,point,Quaternion.identity,Root);Destroy(fx,3);}}

        public void ClearRoom()
        {
            var vfxPool = Root.GetComponent<WeaponVfxPool>();
            if (vfxPool) vfxPool.Clear();
            if (pixels) pixels.Clear();
            foreach (Transform child in Root)
            {
                if (pixels && child == pixels.transform) continue;
                Tween.StopAll(child);
                var label = child.GetComponent<TMP_Text>();
                if (label) Tween.StopAll(label);
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            damageNumbers = 0;
            roomGeneration++;
        }

        void Emit(Vector2 point, Color color, int count, Vector2 drift, float spread, float life, float size)
        {
            count = Mathf.RoundToInt(count * Mathf.Clamp(session.Feedback.ParticleAmount, 0, 2));
            if (count <= 0) return;
            if (!pixels) CreateParticles();
            for (int i = 0; i < count; i++)
            {
                float angle = (float)variation.NextDouble() * Mathf.PI * 2;
                var velocity = drift + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spread * RandomFactor();
                pixels.Emit(new ParticleSystem.EmitParams
                {
                    position = point,
                    velocity = velocity,
                    startColor = color,
                    startLifetime = life * RandomFactor(),
                    startSize = size * RandomFactor()
                }, 1);
            }
        }

        float RandomFactor() => .68f + (float)variation.NextDouble() * .64f;

        void CreateParticles()
        {
            var go = new GameObject("Feedback Particles");
            go.transform.SetParent(Root, false);
            go.SetActive(false);
            pixels = go.AddComponent<ParticleSystem>();
            var main = pixels.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.maxParticles = 360;
            var emission = pixels.emission;
            emission.enabled = false;
            var shape = pixels.shape;
            shape.enabled = false;
            var colors = pixels.colorOverLifetime;
            colors.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.8f, .5f), new GradientAlphaKey(0, 1) });
            colors.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            particleMaterial = new Material(Resources.Load<Shader>("JuiceSprite"));
            renderer.sharedMaterial = particleMaterial;
            renderer.sortingOrder = 540;
            go.SetActive(true);
            pixels.Play();
        }

        void DamageNumber(UnitActor target, Vector2 point, float amount, bool emphatic)
        {
            if (!font || damageNumbers >= 22) return;
            damageNumbers++;
            int generation = roomGeneration;
            var go = new GameObject("Damage Number");
            go.transform.SetParent(Root, false);
            int lane = target.NextDamageNumberLane();
            float offset = lane == 0 ? 0 : lane % 2 == 1 ? -.4f : .4f;
            go.transform.position = point + new Vector2(offset, .62f + .15f * lane);
            var textLayer=WorldTextLayer.FindOrCreate();
            var number = WorldTextLabel.Create(go,font,new Vector2(120,52),emphatic?textLayer.EmphaticDamageFontSize:textLayer.DamageFontSize,true).Text;
            if (!numberMaterial)
            {
                numberMaterial = new Material(number.font.material);
                numberMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, .16f);
                numberMaterial.SetColor(ShaderUtilities.ID_OutlineColor, new Color(.06f, .04f, .08f, .9f));
            }
            number.fontSharedMaterial = numberMaterial;
            number.text = amount < .01f ? "<0.01" : amount < 1 ? amount.ToString("0.##") : Mathf.RoundToInt(amount).ToString();
            number.alignment = TextAlignmentOptions.Center;
            number.fontStyle = FontStyles.Bold;
            number.color = target.Team == Allegiance.Player ? new Color(1, .38f, .32f) :
                emphatic ? new Color(1, .77f, .28f) : Color.white;
            Tween.Scale(go.transform, .55f, 1f, .22f, Ease.OutBack, useUnscaledTime: true);
            Tween.Position(go.transform, go.transform.position + new Vector3(offset * .45f, .65f), .65f, Ease.OutCubic, useUnscaledTime: true);
            Tween.Custom(number, 1f, 0f, .25f, (label, alpha) => label.alpha = alpha,
                Ease.InQuad, startDelay: .4f, useUnscaledTime: true)
                .OnComplete(() =>
                {
                    if (generation == roomGeneration) damageNumbers--;
                    Destroy(go);
                });
        }

        void OnDestroy()
        {
            if (particleMaterial) Destroy(particleMaterial);
            if (numberMaterial) Destroy(numberMaterial);
        }
    }
}
