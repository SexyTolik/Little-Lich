using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    // A small vector arrow stays sharp independently of the world's pixel render target.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TutorialArrowGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect=rectTransform.rect;
            Vector2 Point(float x,float y)=>new Vector2(rect.center.x+x*rect.width,rect.yMin+y*rect.height);
            void Quad(float left,float bottom,float right,float top,Color tint)
            {
                int start=mesh.currentVertCount;
                mesh.AddVert(Point(left,bottom),tint,Vector2.zero);mesh.AddVert(Point(left,top),tint,Vector2.zero);
                mesh.AddVert(Point(right,top),tint,Vector2.zero);mesh.AddVert(Point(right,bottom),tint,Vector2.zero);
                mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
            }
            void Triangle(float halfWidth,float bottom,float top,Color tint)
            {
                int start=mesh.currentVertCount;
                mesh.AddVert(Point(-halfWidth,top),tint,Vector2.zero);mesh.AddVert(Point(halfWidth,top),tint,Vector2.zero);mesh.AddVert(Point(0,bottom),tint,Vector2.zero);
                mesh.AddTriangle(start,start+1,start+2);
            }
            var outline=new Color(.08f,.06f,.10f,color.a);
            Quad(-.17f,.35f,.17f,.98f,outline);Triangle(.5f,0,.55f,outline);
            Quad(-.10f,.42f,.10f,.91f,color);Triangle(.38f,.10f,.49f,color);
            Quad(-.06f,.62f,-.015f,.86f,new Color(1,.95f,.72f,color.a));
        }
    }
}
