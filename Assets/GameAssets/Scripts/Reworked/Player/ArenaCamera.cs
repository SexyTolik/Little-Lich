using PrimeTween;
using UnityEngine;
using UnityEngine.U2D;
namespace LittleLich.Reworked
{
    [RequireComponent(typeof(Camera),typeof(PixelPerfectCamera))]
    public sealed class ArenaCamera : MonoBehaviour
    {
        public Transform Target;
        [Min(1)] public int AssetsPixelsPerUnit=16;
        // The lab panel reserves part of the screen. PixelPerfectCamera requires a full rect,
        // so keep the player centred in the visible play area through the camera position.
        public Rect Viewport {get;set;}=new Rect(0,0,1,1);
        Camera view;
        PixelPerfectCamera pixelGrid;
        float referenceSize;
        TransparencySortMode originalSortMode;
        Vector3 originalSortAxis;
        Vector2 follow;
        bool initialized;
        float shake;
        Tween shakeTween;
        public static bool ShakeEnabled
        {
            get=>PlayerPrefs.GetInt("LittleLich.CameraShake",0)==1;
            set{PlayerPrefs.SetInt("LittleLich.CameraShake",value?1:0);PlayerPrefs.Save();}
        }
        void Awake()
        {
            view=GetComponent<Camera>();view.allowMSAA=false;view.allowHDR=false;view.allowDynamicResolution=false;
            referenceSize=view.orthographicSize;
            originalSortMode=view.transparencySortMode;originalSortAxis=view.transparencySortAxis;
            pixelGrid=GetComponent<PixelPerfectCamera>();
            if(!pixelGrid)pixelGrid=gameObject.AddComponent<PixelPerfectCamera>();
            pixelGrid.assetsPPU=AssetsPixelsPerUnit;
            // Render at the window resolution: low-resolution upscaling also quantizes
            // walking characters and rotating weapons to large source-art pixels.
            pixelGrid.upscaleRT=false;pixelGrid.pixelSnapping=false;
            pixelGrid.cropFrameX=pixelGrid.cropFrameY=pixelGrid.stretchFill=false;
            ConfigurePixelGrid();
        }

        void ConfigurePixelGrid()
        {
            int width=Mathf.Max(1,Screen.width),height=Mathf.Max(1,Screen.height),ppu=Mathf.Max(1,AssetsPixelsPerUnit);
            // Choose the nearest whole-pixel magnification to the authored framing.
            // Match the current aspect ratio instead of imposing a fixed 16:9 viewport.
            int zoom=Mathf.Max(1,Mathf.RoundToInt(height/(2*Mathf.Max(.01f,referenceSize)*ppu)));
            pixelGrid.assetsPPU=ppu;
            pixelGrid.refResolutionX=Mathf.Max(1,width/zoom);pixelGrid.refResolutionY=Mathf.Max(1,height/zoom);
            view.rect=new Rect(0,0,1,1);
        }

        public void Impact(float strength)
        {
            if (!ShakeEnabled || strength <= 0 || (shakeTween.isAlive && shake > strength)) return;
            if (shakeTween.isAlive) shakeTween.Stop();
            shake = strength;
            shakeTween = Tween.Custom(this, strength, 0f, .21f, (camera, value) => camera.shake = value,
                Ease.OutQuad, useUnscaledTime: true);
        }

        public void SetDepthSorting(bool active)
        {
            view.transparencySortMode=active?TransparencySortMode.CustomAxis:originalSortMode;
            view.transparencySortAxis=active?Vector3.up:originalSortAxis;
        }

        void LateUpdate()
        {
            view.ResetProjectionMatrix();
            ConfigurePixelGrid();
            if(!Target) return;
            Vector2 target = Target.position;
            if (!initialized || (target - follow).sqrMagnitude > 9)
            {
                follow = target;
                initialized = true;
            }
            else follow = target;
            float time = Time.unscaledTime * 95;
            Vector2 position = follow + shake * new Vector2(Mathf.Sin(time), Mathf.Sin(time * .73f + 1));
            position+=new Vector2((.5f-Viewport.center.x)*view.orthographicSize*2*view.aspect,(.5f-Viewport.center.y)*view.orthographicSize*2);
            transform.position = new Vector3(position.x,position.y,-10);
        }

        void OnPreRender()
        {
            // PixelPerfectCamera aligns the view to output pixels. On odd-sized targets
            // the origin otherwise lies on a pixel centre, making tile edges sample
            // neighbouring atlas texels. Shift to pixel corners without moving sprites
            // or rounding their transforms to the source-art grid.
            int width=Mathf.Max(1,view.pixelWidth),height=Mathf.Max(1,view.pixelHeight);
            var projection=view.projectionMatrix;
            projection.m03=(width%2)/(float)width;
            projection.m13=(height%2)/(float)height;
            view.projectionMatrix=projection;
        }

        void OnDisable()
        {
            if(view)view.ResetProjectionMatrix();
            if (shakeTween.isAlive) shakeTween.Stop();
            shake = 0;
            initialized = false;
        }
    }
}
