using System.Collections.Generic;
using UnityEngine;
namespace LittleLich.Reworked
{
    // Static arena occupancy, shared by every AI. Gate is queried per path.
    public sealed class ArenaNavigation : MonoBehaviour
    {
        public BoxCollider2D[] Obstacles;
        public BoxCollider2D Gate;
        const int Width = 49, Height = 49;
        readonly bool[] blocked = new bool[Width*Height];
        readonly int[] parent = new int[Width*Height];
        readonly Queue<int> queue = new Queue<int>();
        static Vector2 World(int index) => new Vector2(index%Width*.5f-12,index/Width*.5f-10);
        static int Cell(Vector2 p) => Mathf.Clamp(Mathf.RoundToInt((p.y+10)*2),0,Height-1)*Width + Mathf.Clamp(Mathf.RoundToInt((p.x+12)*2),0,Width-1);
        public void Initialize()
        {
            System.Array.Clear(blocked, 0, blocked.Length);
            for (int i=0;i<blocked.Length;i++)
                    foreach (var obstacle in Obstacles) if (obstacle && obstacle.enabled && Inside(obstacle,World(i))) { blocked[i] = true; break; }
        }
        static bool Inside(BoxCollider2D box, Vector2 p) { var bounds = box.bounds; bounds.Expand(.4f); return bounds.Contains(new Vector3(p.x,p.y,bounds.center.z)); }
        public Vector2 FormationPosition(Vector2 preferred,Vector2 arrival,IReadOnlyList<Vector2> occupied)
        {
            bool Available(Vector2 point)
            {
                foreach(var obstacle in Obstacles)
                {
                    if(!obstacle||!obstacle.enabled||!obstacle.gameObject.activeInHierarchy)continue;
                    var bounds=obstacle.bounds;bounds.Expand(.5f);if(bounds.Contains(new Vector3(point.x,point.y,bounds.center.z)))return false;
                }
                foreach(var other in occupied)if((point-other).sqrMagnitude<.55f*.55f)return false;
                return ClearShot(arrival,point);
            }
            if(Available(preferred))return preferred;
            for(float radius=.5f;radius<=4;radius+=.5f)for(int i=0;i<32;i++)
            {
                float angle=i*Mathf.PI/16;var point=preferred+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                if(Available(point))return point;
            }
            return arrival;
        }
        public Vector2 Direction(Vector2 from, Vector2 to)
        {
            if (ClearShot(from, to)) return (to - from).normalized;
            int start=Cell(from), end=Cell(to); if (start==end) return (to-from).normalized;
            for(int i=0;i<parent.Length;i++) parent[i]=-1;
            queue.Clear(); queue.Enqueue(start); parent[start]=start;
            while(queue.Count>0 && parent[end]<0)
            {
                int cell=queue.Dequeue(), x=cell%Width,y=cell/Width;
                Visit(cell,x-1,y); Visit(cell,x+1,y); Visit(cell,x,y-1); Visit(cell,x,y+1);
            }
            if(parent[end]<0) return Vector2.zero;
            int next=end; while(parent[next]!=start && next!=start) next=parent[next];
            return (World(next)-from).normalized;
        }
        void Visit(int previous,int x,int y)
        {
            if(x<0||x>=Width||y<0||y>=Height) return;
            int index=y*Width+x;
            if(parent[index]>=0||blocked[index]||(Gate && Gate.enabled && Inside(Gate,World(index)))) return;
            parent[index]=previous;queue.Enqueue(index);
        }
        public bool ClearShot(Vector2 from,Vector2 to)
        {
            var delta = to - from;
            var ray = new Ray(from, delta.normalized);
            foreach (var obstacle in Obstacles)
            {
                if (!obstacle || !obstacle.enabled) continue;
                var bounds = obstacle.bounds;
                bounds.Expand(.4f);
                if (bounds.IntersectRay(ray, out float distance) && distance < delta.magnitude) return false;
            }
            if (Gate && Gate.enabled && Gate.bounds.IntersectRay(ray, out float gateDistance) && gateDistance < delta.magnitude)
                return false;
            return true;
        }
    }
}
