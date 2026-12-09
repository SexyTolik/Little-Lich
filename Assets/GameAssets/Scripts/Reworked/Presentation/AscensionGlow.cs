using System.Collections.Generic;
using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class AscensionGlow:MonoBehaviour
    {
        UnitActor actor;readonly List<SpriteRenderer> halos=new();Material glowMaterial;
        void Start()
        {
            actor=GetComponent<UnitActor>();glowMaterial=new Material(Resources.Load<Shader>("JuiceSprite"));glowMaterial.SetColor("_HitFlash",new Color(.65f,.12f,1,1));
            for(int i=0;i<5;i++){var child=new GameObject("Ascended violet glow "+i);child.transform.SetParent(actor.Graphics.transform,false);var renderer=child.AddComponent<SpriteRenderer>();renderer.sharedMaterial=glowMaterial;halos.Add(renderer);}
        }
        void LateUpdate()
        {
            if(!actor)return;
            for(int i=0;i<halos.Count;i++)
            {
                var glow=halos[i];glow.enabled=actor.Vitals.Alive;glow.sprite=actor.Graphics.sprite;glow.flipX=actor.Graphics.flipX;glow.flipY=actor.Graphics.flipY;
                glow.sortingLayerID=actor.Graphics.sortingLayerID;glow.sortingOrder=actor.Graphics.sortingOrder-(i==0?3:2);
                glow.color=new Color(1,1,1,(i==0?.24f:.48f)+.05f*Mathf.Sin(Time.time*3));
                glow.transform.localScale=Vector3.one*(i==0?1.32f:1.04f);
                if(i>0){float a=(i-1)*Mathf.PI*.5f;glow.transform.localPosition=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(.05f+.008f*Mathf.Sin(Time.time*3));}
            }
        }
        void OnDestroy(){if(glowMaterial)Destroy(glowMaterial);}
    }
    public sealed class AscensionCrown:MonoBehaviour
    {
        Mesh mesh;Material material;
        void Start()
        {
            var actor=GetComponent<UnitActor>();var go=new GameObject("Crown");go.transform.SetParent(actor.Graphics.transform,false);go.transform.localPosition=new Vector3(0,.65f,0);
            var renderer=go.AddComponent<MeshRenderer>();material=new Material(Shader.Find("Sprites/Default"));renderer.sharedMaterial=material;
            renderer.sortingLayerID=actor.Graphics.sortingLayerID;renderer.sortingOrder=actor.Graphics.sortingOrder+2;
            mesh=new Mesh{name="Pixel crown"};var vertices=new List<Vector3>();var colors=new List<Color>();var indices=new List<int>();
            string[] rows={"1010101","1111111","0111110","0111110"};
            for(int y=0;y<4;y++)for(int x=0;x<7;x++)if(rows[y][x]=='1')
            {
                int n=vertices.Count;Vector3 p=new Vector3((x-3.5f)/16,(3-y)/16f);
                vertices.Add(p);vertices.Add(p+Vector3.right/16);vertices.Add(p+new Vector3(1,1)/16);vertices.Add(p+Vector3.up/16);
                Color c=y==3?new Color(.55f,.29f,.08f):x==3&&y==2?new Color(.8f,.2f,.35f):new Color(1,.8f,.25f);
                for(int i=0;i<4;i++)colors.Add(c);indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);go.AddComponent<MeshFilter>().sharedMesh=mesh;
        }
        void OnDestroy(){if(mesh)Destroy(mesh);if(material)Destroy(material);}
    }
}
