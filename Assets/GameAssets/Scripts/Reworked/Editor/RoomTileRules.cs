using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LittleLich.Reworked.Editor
{
    public static class RoomTileRules
    {
        // Verified in the source sheet: these contain only a 4-5 pixel bottom trim.
        // Match the source ID as well as the room-specific recoloured sprite wrappers.
        static readonly HashSet<int> wallTrim=new(){544,558,562,611,619,684,685,758,760,761,762,763,764,820,825,864};
        static readonly Regex sourceId=new Regex(@"01_tILESET_NEcro_and_deco_(\d+)(?:_|$)");
        static readonly Regex smallStone=new Regex(@"(?:Stones|SmallRock|Rubble|Chips)(?:_\d+x\d+)?$");
        public static bool WalkableWallTrim(string name)
        {
            var match=sourceId.Match(name??"");return match.Success&&wallTrim.Contains(int.Parse(match.Groups[1].Value));
        }
        public static bool SmallStone(string name)=>smallStone.IsMatch(name??"");
        public static bool GroundDetailsMap(string name)=>name.StartsWith("08 Ground details (");
        public static bool WallTrimMap(string name)=>name.StartsWith("09 Wall trim (");
    }
}
