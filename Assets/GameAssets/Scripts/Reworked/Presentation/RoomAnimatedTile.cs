using UnityEngine;
using UnityEngine.Tilemaps;

namespace LittleLich.Reworked
{
    [CreateAssetMenu(menuName="Little Lich/Room animated tile")]
    public sealed class RoomAnimatedTile:Tile
    {
        public Sprite[] Frames=new Sprite[3];
        [Min(.1f)]public float FramesPerSecond=4;
        public override bool GetTileAnimationData(Vector3Int position,ITilemap tilemap,ref TileAnimationData data)
        {
            if(Frames==null||Frames.Length!=3||!Frames[0]||!Frames[1]||!Frames[2])return false;
            data.animatedSprites=Frames;data.animationSpeed=FramesPerSecond;
            uint hash=unchecked((uint)(position.x*73856093^position.y*19349663));
            data.animationStartTime=-(hash%997)/997f*(3/FramesPerSecond);
            return true;
        }
    }
}
