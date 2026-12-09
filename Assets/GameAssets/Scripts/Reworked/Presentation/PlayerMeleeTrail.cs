using System.Collections.Generic;
using UnityEngine;

namespace LittleLich.Reworked
{
    // Three painted poses of a slash, rasterised at the environment's 16 PPU.
    // The stroke sweeps around the hit origin; its tip reaches the actual attack radius.
    public sealed class PlayerMeleeTrail : MonoBehaviour
    {
        const float Pixel=1f/16;
        static readonly int ColorId=Shader.PropertyToID("_Color");
        readonly List<Vector3> vertices=new(4096);
        readonly List<Color32> colors=new(4096);
        readonly List<int> triangles=new(6144);
        readonly List<Bounds> blockers=new();
        MaterialPropertyBlock properties;
        WeaponVfxPool pool;
        readonly Mesh[] frames=new Mesh[3];
        MeshFilter filter;
        MeshRenderer graphics;
        float age,lifetime;
        int startedFrame,pose;

        public void Initialize(WeaponVfxPool owner,Material material)
        {
            pool=owner;properties=new MaterialPropertyBlock();filter=GetComponent<MeshFilter>();
            for(int i=0;i<frames.Length;i++){frames[i]=new Mesh{name="Melee brush stroke "+i};frames[i].MarkDynamic();}
            graphics=GetComponent<MeshRenderer>();graphics.sharedMaterial=material;
        }

        public void Show(ArenaSession session,Vector2 origin,Vector2 facing,float range,float angle,Color tint,bool sweep)
        {
            age=0;lifetime=Mathf.Max(.01f,session.Feedback.PlayerSlashSeconds);startedFrame=Time.frameCount;pose=0;
            transform.SetPositionAndRotation(origin,Quaternion.identity);transform.localScale=Vector3.one;
            graphics.sortingLayerID=0;graphics.sortingOrder=499;
            RoomVisualSorting.Assign(graphics,session,RoomVisualSorting.Feedback,499);
            properties.SetColor(ColorId,Color.white);graphics.SetPropertyBlock(properties);
            blockers.Clear();
            facing=facing.sqrMagnitude>.001f?facing.normalized:Vector2.down;
            float cosine=angle>=360?-1:Mathf.Cos(angle*.5f*Mathf.Deg2Rad);
            // Match ArenaNavigation.ClearShot, including its clearance around solid walls.
            // Cull distant bounds once, rather than querying every room collider for every pixel.
            if(session.Navigation)
            {
                foreach(var obstacle in session.Navigation.Obstacles)
                {
                    if(!obstacle||!obstacle.enabled)continue;
                    var bounds=obstacle.bounds;bounds.Expand(.4f);
                    if(bounds.SqrDistance(origin)<=range*range)blockers.Add(bounds);
                }
                var gate=session.Navigation.Gate;
                if(gate&&gate.enabled&&gate.bounds.SqrDistance(origin)<=range*range)blockers.Add(gate.bounds);
            }
            float size=sweep?session.Feedback.PlayerSweepSize:session.Feedback.PlayerSlashSize;
            float width=Mathf.Min(range*.27f,Mathf.Max(.1f,size)*.42f);
            float opacity=Mathf.Clamp01(session.Feedback.PlayerRangeOpacity);
            for(int frame=0;frame<frames.Length;frame++)
                PaintFrame(frame,origin,facing,range,cosine,width,tint,opacity);
            filter.sharedMesh=frames[0];
        }

        void PaintFrame(int frame,Vector2 origin,Vector2 facing,float range,float cosine,float width,Color tint,float opacity)
        {
            vertices.Clear();colors.Clear();triangles.Clear();var mesh=frames[frame];mesh.Clear();
            // Unequal poses, rather than a rotating copy of a geometrically perfect arc.
            float head=(frame==0?-14:frame==1?40:89)*Mathf.Deg2Rad;
            float tail=head-(frame==0?112:frame==1?136:118)*Mathf.Deg2Rad;
            Color ink=Color.Lerp(new Color(.16f,.15f,.25f),tint,.12f);
            Color shade=Color.Lerp(tint,new Color(.38f,.26f,.53f),.72f);
            Color body=Color.Lerp(tint,new Color(.73f,.57f,.88f),.65f);
            Color light=Color.Lerp(tint,new Color(.96f,.91f,1),.88f);
            int minX=Mathf.FloorToInt((origin.x-range)/Pixel),maxX=Mathf.CeilToInt((origin.x+range)/Pixel);
            int minY=Mathf.FloorToInt((origin.y-range)/Pixel),maxY=Mathf.CeilToInt((origin.y+range)/Pixel);
            for(int y=minY;y<maxY;y++)for(int x=minX;x<maxX;x++)
            {
                var point=new Vector2((x+.5f)*Pixel,(y+.5f)*Pixel);
                var delta=point-origin;float distance=delta.magnitude;
                if(distance<=0||distance>range)continue;
                float forward=Vector2.Dot(facing,delta/distance);
                if(forward<cosine-.00001f)continue;
                float theta=Mathf.Atan2(facing.x*delta.y-facing.y*delta.x,Vector2.Dot(facing,delta));
                float progress=(theta-tail)/(head-tail);
                Color color=Color.clear;
                if(progress>0&&progress<1)
                {
                    float taper=Mathf.Pow(Mathf.Sin(progress*Mathf.PI),.65f);
                    float outer=range-Pixel*1.25f*(1-progress);
                    // The torn inner edge and changing width make a brush mark, not a range outline.
                    float tear=Mathf.Max(0,Mathf.Sin(theta*17+frame*1.9f))*Pixel*(1-progress);
                    float thickness=width*taper+Pixel*.25f-tear;
                    float inset=outer-distance;
                    if(inset>=0&&inset<thickness)
                    {
                        float across=inset/Mathf.Max(Pixel*.25f,thickness);
                        color=across>.82f?ink:across>.58f?shade:across<.25f&&progress>.32f?light:body;
                        float tailFade=Mathf.SmoothStep(.12f,1,Mathf.Clamp01(progress*2));
                        color.a=opacity*tailFade*(frame==2?.65f:1);
                        if(across>.82f)color.a*=.7f;
                    }
                }
                // Two tapered inward scratches connect the outer cut to the weapon motion.
                if(color.a==0)
                {
                    for(int scratch=0;scratch<2;scratch++)
                    {
                        float end=head-(scratch==0?.18f:.48f);
                        float start=tail+.22f+scratch*.18f;
                        float t=(theta-start)/(end-start);
                        if(t<=0||t>=1)continue;
                        float radius=range*Mathf.Lerp(.34f+scratch*.12f,.79f+scratch*.05f,t);
                        float thickness=Pixel*(scratch==0?1.5f:1)*Mathf.Sin(t*Mathf.PI);
                        if(Mathf.Abs(distance-radius)>thickness)continue;
                        color=scratch==0?body:shade;color.a=opacity*(scratch==0?.55f:.25f)*Mathf.Sin(t*Mathf.PI)*(frame==2?.5f:1);
                        break;
                    }
                }
                if(color.a<.02f)continue;
                var ray=new Ray(origin,delta/distance);bool blocked=false;
                foreach(var bounds in blockers)
                    if(bounds.IntersectRay(ray,out float hit)&&hit<distance){blocked=true;break;}
                if(blocked)continue;
                AddPixel(new Vector2(x*Pixel,y*Pixel)-origin,color);
            }
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
            mesh.RecalculateBounds();
        }

        void AddPixel(Vector2 corner,Color32 color)
        {
            int index=vertices.Count;
            vertices.Add(corner);vertices.Add(corner+Vector2.right*Pixel);
            vertices.Add(corner+Vector2.one*Pixel);vertices.Add(corner+Vector2.up*Pixel);
            for(int i=0;i<4;i++)colors.Add(color);
            triangles.Add(index);triangles.Add(index+1);triangles.Add(index+2);
            triangles.Add(index);triangles.Add(index+2);triangles.Add(index+3);
        }

        void Update()
        {
            if(Time.frameCount==startedFrame)return;
            age+=Time.deltaTime;if(age>=lifetime){pool.Release(this);return;}
            float t=age/lifetime;
            int next=Mathf.Min(frames.Length-1,Mathf.FloorToInt(t*frames.Length));
            if(next!=pose){pose=next;filter.sharedMesh=frames[pose];}
            properties.SetColor(ColorId,new Color(1,1,1,1-t*t));graphics.SetPropertyBlock(properties);
        }
        void OnDestroy(){foreach(var frame in frames)if(frame)Destroy(frame);}
    }
}
