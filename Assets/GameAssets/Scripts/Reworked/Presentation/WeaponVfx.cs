using System.Collections.Generic;
using UnityEngine;

namespace LittleLich.Reworked
{
    public static class WeaponVfx
    {
        static Material lineMaterial;
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static WeaponVfxLibrary library;
        public static WeaponVfxLibrary Library => library ? library : library = Resources.Load<WeaponVfxLibrary>("WeaponVfxLibrary");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLibrary() { library = null; }

        public static bool Apply(SpriteRenderer renderer, string id)
        {
            var entry = Library ? Library.Find(id) : null;
            if (entry == null || !entry.Sprite) return false;
            renderer.sprite = entry.Sprite;
            renderer.color = Color.white;
            renderer.transform.localScale = Vector3.one * (entry.WorldSize / Mathf.Max(entry.Sprite.bounds.size.x, entry.Sprite.bounds.size.y));
            return true;
        }

        public static string ProjectileKey(WeaponAttackKind kind)
        {
            switch (kind)
            {
                case WeaponAttackKind.GoldenBird: return "bird";
                case WeaponAttackKind.Scarab: case WeaponAttackKind.ScarabVolley: return "scarab";
                case WeaponAttackKind.MetalPipe: return "pipe";
                case WeaponAttackKind.ObsidianBolt: return "obsidian";
                case WeaponAttackKind.CursedBall: return "cursed";
                default: return "poison";
            }
        }

        public static void Burst(Transform root, string id, Vector2 position, float size = 0, Color? tint = null,
            Vector2 direction = default, float growth = 1.3f, int order = 500, Vector2 drift = default, float lifetime=0)
        {
            var entry = Library ? Library.Find(id) : null;
            if (!root || entry == null || !entry.Sprite) return;
            var pool = root.GetComponent<WeaponVfxPool>();
            if (!pool) pool = root.gameObject.AddComponent<WeaponVfxPool>();
            pool.Emit(entry, position, size, tint ?? Color.white, direction, growth, order, drift,lifetime);
        }

        public static void PlayerSlash(UnitActor owner,float range,Color tint,bool sweep=false,Vector2? origin=null,float angle=180)
        {
            var pool=owner.Session.Effects.Root.GetComponent<WeaponVfxPool>();
            if(!pool)pool=owner.Session.Effects.Root.gameObject.AddComponent<WeaponVfxPool>();
            pool.EmitMeleeTrail(owner.Session,origin??(Vector2)owner.transform.position,owner.Facing,range,angle,tint,sweep);
        }

        public static Sprite PixelSprite(string kind)
        {
            var entry = Library ? Library.Find(kind) : null;
            if (entry != null && entry.Sprite) return entry.Sprite;
            if (sprites.TryGetValue(kind, out var sprite) && sprite) return sprite;
            string[] pattern;
            Color color;
            switch (kind)
            {
                case "fireball": pattern = new[] { "0011100", "0111110", "1111111", "1111111", "0111110", "0011100" }; color = new Color(1,.33f,.08f); break;
                case "bird": pattern = new[] { "1000001", "1100011", "0111110", "0011100", "0001000" }; color = new Color(1,.78f,.15f); break;
                case "scarab": pattern = new[] { "0010100", "1011101", "0111110", "1011101", "0111110", "1011101", "0010100" }; color = new Color(.6f,.85f,.25f); break;
                case "spike": pattern = new[] { "0001000", "0011100", "0011100", "0111110", "0111110", "1111111" }; color = new Color(.5f,.25f,.8f); break;
                case "charge": pattern = new[] { "00110", "01100", "11110", "00110", "01100", "01000" }; color = Color.white; break;
                case "rune": pattern = new[] { "0001000", "0010100", "0101010", "1011101", "0101010", "0010100", "0001000" }; color = Color.white; break;
                case "portal": pattern = new[]
                {
                    "0000111110000", "0001100011000", "0011000001100", "0110011100110",
                    "0100110110010", "1100100010011", "1001101111001", "1001010011001",
                    "1001011011001", "1001100011001", "1000111110001", "1100001000011",
                    "0100000000010", "0110000000110", "0011000001100", "0001100011000", "0000111110000"
                }; color = Color.white; break;
                case "pipe": pattern = new[] { "111111111111", "111111111111", "011111111110" }; color = new Color(.75f,.8f,.9f); break;
                default: pattern = new[] { "01110", "11111", "11111", "11111", "01110" }; color = new Color(.3f,1,.25f); break;
            }
            var texture = new Texture2D(pattern[0].Length, pattern.Length, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            var pixels = new Color[texture.width * texture.height];
            for (int y=0;y<texture.height;y++) for (int x=0;x<texture.width;x++) pixels[y*texture.width+x] = pattern[texture.height-1-y][x]=='1' ? color : Color.clear;
            texture.SetPixels(pixels);texture.Apply();
            sprite = Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),16);
            sprites[kind]=sprite;return sprite;
        }

        public static void Lightning(Vector2 from, Vector2 to, Color color, Transform root = null)
        {
            var go=new GameObject("Lightning");var line=go.AddComponent<LineRenderer>();Setup(line,color,.065f);
            if(root)go.transform.SetParent(root,false);
            line.startWidth=line.endWidth=.12f;
            int points=Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(from,to)/.25f),7,40);
            line.positionCount=points;
            var normal=Vector2.Perpendicular((to-from).normalized);
            for(int i=0;i<points;i++)line.SetPosition(i,Vector2.Lerp(from,to,i/(points-1f))+(i==0||i==points-1?Vector2.zero:normal*((i%2==0?1:-1)*.12f)));
            var core=new GameObject("Lightning core").AddComponent<LineRenderer>();core.transform.SetParent(go.transform,false);
            Setup(core,Color.Lerp(color,Color.white,.8f),.04f);core.sortingOrder=501;core.positionCount=points;
            var positions=new Vector3[points];line.GetPositions(positions);core.SetPositions(positions);
            Object.Destroy(go,.18f);
        }
        public static SpriteRenderer Marker(string name, string sprite, Vector2 position, Color color)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.position = position;
            var marker = go.GetComponent<SpriteRenderer>();
            marker.sprite = PixelSprite(sprite);
            marker.color = color;
            marker.sortingOrder = 500;
            return marker;
        }
        static void Setup(LineRenderer line,Color color,float width)
        {
            if(!lineMaterial)lineMaterial=new Material(Shader.Find("Sprites/Default"));
            line.sharedMaterial=lineMaterial;line.startColor=line.endColor=color;line.startWidth=line.endWidth=width;line.sortingOrder=500;
        }
    }
}
