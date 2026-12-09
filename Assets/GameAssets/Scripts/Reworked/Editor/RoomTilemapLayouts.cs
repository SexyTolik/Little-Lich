namespace LittleLich.Reworked.Editor
{
    // Hand-authored visual layouts, following the supplied room concept sheets.
    // Coordinates are cells on the room's one-unit grid; no gameplay is created here.
    public static partial class RoomTilemapAuthoring
    {
        static void Layout(string theme)
        {
            switch (theme)
            {
                case "OvergrownRuins": OvergrownRuinsVisual(); break;
                case "CursedSwamp": CursedSwampVisual(); break;
                case "AncientNecropolis": AncientNecropolisVisual(); break;
                case "CorruptedFields": CorruptedFieldsVisual(); break;
                case "DesecratedCemetery": DesecratedCemeteryVisual(); break;
                case "RitualCircle": RitualCircleVisual(); break;
                case "RuinedManor": RuinedManorVisual(); break;
                case "InfectedFields": InfectedFieldsVisual(); break;
                case "AbandonedFortress": AbandonedFortressVisual(); break;
                case "SanctuaryRuins": SanctuaryRuinsVisual(); break;
                case "AbandonedCemetery": AbandonedCemeteryVisual(); break;
                case "OldQuarry": OldQuarryVisual(); break;
                case "DefiledTemple": DefiledTempleVisual(); break;
            }
        }

        static void CornerGrowth(bool dead = false)
        {
            foreach (int x in new[] {-10, 7})
            foreach (int y in new[] {-8, 10})
            {
                Patch("Moss", x + 1, y, 3, 2, x * 7 + y);
                Prop(dead ? "DeadTree" : "Shrub", x, y, 3, 3);
                Prop("Shrub", x + 2, y - 1, 2, 2);
            }
        }

        static void OvergrownRuinsVisual()
        {
            // Three architectural islands form a diagonal route, as in the reference.
            CornerGrowth();
            Patch("Dirt", -6, 7, 4, 3, 1);
            Patch("Dirt", 5, 2, 4, 3, 2);
            Patch("Dirt", -3, -4, 4, 3, 3);
            Ruin(-8, 6);
            Ruin(3, 1, true);
            Ruin(-5, -5);
            foreach (int side in new[] {-1, 1})
            {
                int x = side < 0 ? -11 : 8;
                foreach (int y in new[] {-5, 0, 5})
                {
                    Prop("Shrub", x, y, 3, 3);
                    Patch("Moss", x + 1, y, 2, 2, y + 31);
                }
            }
            Prop("Column", 6, 8, 1, 3);
            Prop("Column", -7, 0, 1, 3);
            Prop("ColumnBroken", 5, -5, 1, 2);
            Prop("Rubble", -3, 8, 2, 1);
            Prop("Rubble", 2, -3, 2, 1);
            Prop("Shrub", -6, 5, 3, 2);
            Prop("Shrub", 7, 3, 3, 3);
            Prop("Shrub", -2, -6, 3, 2);
            Prop("Fungi", -8, -3, 2, 1);
        }

        static void CursedSwampVisual()
        {
            CornerGrowth();
            Pool(-8, 6, 6, 5);
            Pool(3, 7, 6, 5);
            Pool(-9, -6, 7, 6);
            Pool(4, -6, 6, 6);
            // Banks, reeds and small dirt islands interrupt the four water masses.
            foreach (var p in new[] {(-8, 5), (-3, 9), (3, 6), (8, 10), (-9, -5), (-3, -2), (4, -6), (8, -1)})
                Prop("Reeds", p.Item1, p.Item2, 2, 2);
            foreach (var p in new[] {(-6, 8), (-4, 7), (5, 9), (7, 8), (-7, -3), (-5, -5), (6, -4), (8, -3)})
                Prop("Lily", p.Item1, p.Item2, 1, 1);
            foreach (var p in new[] {(-9, 3), (-2, 4), (4, 2), (8, 3), (-1, -3), (2, -7)})
            {
                Patch("Dirt", p.Item1, p.Item2, 2, 1, p.Item1 + 80);
                Prop("Reeds", p.Item1, p.Item2, 1, 2);
            }
            Patch("Dirt", 0, 2, 2, 2, 11);
            Prop("Statue", -1, 1, 2, 3);
            Prop("Stump", -10, 10, 2, 1);
            Prop("DeadTree", 8, 2, 2, 3);
            Prop("Fungi", 1, -2, 1, 1);
        }

        static void GraveGroup(int x, int y)
        {
            Patch("Dirt", x + 1, y + 1, 3, 2, x * 13 + y);
            Prop("Grave1", x, y, 1, 2);
            Prop("Grave2", x + 2, y + 1, 1, 2);
            Prop("Grave3", x + 1, y - 1, 1, 2);
            Prop("Grave4", x + 3, y - 1, 1, 2);
            Prop("Bones", x + 2, y - 1, 1, 1);
            Prop("Shrub", x - 1, y - 1, 1, 1);
        }

        static void AncientNecropolisVisual()
        {
            CornerGrowth();
            GravelPath(-1, -8, 2, 17);
            Prop("SkullGate", -5, 9, 10, 4);
            Prop("Torch", -7, 10, 1, 2);
            Prop("Torch", 6, 10, 1, 2);
            Ground("Stone", -4, -1, 8, 7);
            Prop("PurpleSigil", -2, 0, 4, 4);
            foreach (int x in new[] {-4, 3})
            foreach (int y in new[] {-1, 5})
                Prop("SoulBrazier", x, y, 1, 2);
            GraveGroup(-9, 6);
            GraveGroup(6, 6);
            GraveGroup(-9, -4);
            GraveGroup(6, -4);
            Prop("Torch", -10, 0, 1, 2);
            Prop("Torch", 9, 0, 1, 2);
            Prop("Rubble", -4, -7, 2, 1);
            Prop("Rubble", 4, -7, 2, 1);
        }

        static void CorruptedFieldsVisual()
        {
            CornerGrowth();
            GravelPath(-1, -9, 2, 21);
            GravelPath(-10, 1, 20, 2);
            Field(-9, 6, 6, 5);
            Field(4, 6, 6, 5);
            Field(-9, -6, 6, 5);
            Field(4, -6, 6, 5);
            // A broken cross of corruption reaches from the central crystal to the plots.
            Patch("CorruptGround", 0, 2, 4, 3, 12);
            Patch("CorruptGround", -4, 2, 3, 1, 13);
            Patch("CorruptGround", 4, 2, 3, 1, 14);
            Patch("CorruptGround", 0, 7, 1, 3, 15);
            Patch("CorruptGround", 0, -4, 1, 3, 16);
            Prop("Crystal", -1, 1, 2, 3);
            foreach (var p in new[] {(-10, 4), (8, 4), (-10, -8), (8, -8)})
            {
                Prop("Crate", p.Item1, p.Item2, 1, 1);
                Prop("Barrel", p.Item1 + 1, p.Item2, 1, 1);
            }
            Prop("Scarecrow", -5, 10, 1, 2);
            Prop("Scarecrow", 7, -5, 1, 2);
            Prop("Fungi", -3, 0, 1, 1);
            Prop("Fungi", 3, 3, 1, 1);
        }

        static void DesecratedCemeteryVisual()
        {
            CornerGrowth(true);
            Prop("SkullGate", -5, 9, 10, 4);
            Prop("Crypt", -10, 7, 3, 4);
            Prop("Crypt", 7, 7, 3, 4);
            GravelPath(-1, -9, 2, 18);
            Patch("Stone", 0, 2, 3, 3, 22);
            Patch("Miasma", 0, 2, 4, 3, 23);
            Prop("Altar", -1, 1, 2, 4);
            Prop("SoulBrazier", -3, 1, 1, 2);
            Prop("SoulBrazier", 2, 1, 1, 2);
            GraveGroup(-9, 4);
            GraveGroup(6, 4);
            GraveGroup(-9, -4);
            GraveGroup(6, -4);
            Prop("Grave5", -2, 7, 1, 2);
            Prop("Grave2", 1, 7, 1, 2);
            Prop("ColumnBroken", -5, -7, 1, 2);
            Prop("ColumnBroken", 5, -7, 1, 2);
            Prop("Stump", -10, -1, 2, 1);
            Prop("Stump", 8, -1, 2, 1);
            Prop("Bones", -4, -5, 1, 1);
            Prop("Bones", 4, 5, 1, 1);
        }

        static void RitualCircleVisual()
        {
            CornerGrowth();
            // Stepped stone court dominates, with four separate ruined corners framing it.
            Ground("Stone", -4, -2, 8, 9);
            Ground("Stone", -5, 0, 10, 5);
            RitualMark(-4, 0, 3);
            Prop("RitualCenter", -1, 1, 3, 4);
            foreach (var p in new[] {(-4, -1), (3, -1), (-4, 5), (3, 5)})
                Prop("RedBrazier", p.Item1, p.Item2, 1, 2);
            foreach (var p in new[] {(-10, 8), (6, 8), (-10, -7), (6, -7)})
            {
                WallRun(p.Item1, p.Item2, 4);
                WallRun(p.Item1, p.Item2, 3, true);
                Prop("Rubble", p.Item1 + 2, p.Item2 - 1, 2, 1);
            }
            Prop("Banner", -7, 4, 1, 3);
            Prop("Banner", 6, 4, 1, 3);
            Prop("Banner", -1, 9, 1, 3);
            GravelPath(-1, -9, 2, 7);
            Prop("Bones", -7, -3, 1, 1);
            Prop("Bones", 7, 1, 1, 1);
        }

        static void RuinedManorVisual()
        {
            CornerGrowth();
            // The north facade and formal four-part garden carry the manor identity.
            for(int x=-9;x<9;x+=3){Prop("House",x,9,3,2);Prop("Roof",x,11,3,1);}
            GravelPath(-1, -9, 2, 18);
            GravelPath(-10, 1, 20, 2);
            Ground("Stone", -4, -1, 8, 7);
            Pool(-3, 0, 6, 5);
            // Keep the garden approach outside the fountain basin.
            for(int x=-3;x<3;x++)for(int y=0;y<5;y++)paths.SetTile(new UnityEngine.Vector3Int(x,y,0),null);
            Prop("Statue", -1, 1, 2, 4);
            foreach (int x in new[] {-9, 5})
            foreach (int y in new[] {-6, 5})
            {
                Ground("Moss", x, y, 5, 3);
                Hedge(x, y, 5);
                Hedge(x, y + 2, 5);
                Hedge(x, y, 3, true);
                Prop("FlowerShrub", x + 1, y + 1, 2, 2);
            }
            foreach (var p in new[] {(-5, -5), (4, -5), (-5, 6), (4, 6)})
                Prop("Torch", p.Item1, p.Item2, 1, 2);
            Prop("Bench", -11, 4, 2, 1);
            Prop("Bench", 9, 4, 2, 1);
            Prop("Bench", -11, -3, 2, 1);
            Prop("Bench", 9, -3, 2, 1);
        }

        static void InfectedFieldsVisual()
        {
            CornerGrowth();
            // Offset crop islands leave a winding central opening, rather than a grid of plots.
            Field(-8, 7, 5, 4, true);
            Field(5, 8, 4, 3, true);
            Field(-10, 1, 3, 4, true);
            Field(7, 1, 3, 4, true);
            Field(-2, -1, 5, 3, true);
            Field(0, -3, 5, 3, true);
            Field(-9, -7, 6, 3, true);
            Field(5, -7, 5, 3, true);
            foreach (var p in new[] {(-5, 3), (4, 3), (-8, -3), (7, -3), (0, 9)})
                Prop("Scarecrow", p.Item1, p.Item2, 1, 2);
            foreach (var p in new[] {(-2, 9), (3, 9), (-10, -5), (-3, -7), (9, -5)})
                Prop("Barrel", p.Item1, p.Item2, 1, 1);
            Prop("Crate", -3, 10, 1, 1);
            Prop("Crate", 3, 10, 1, 1);
            Prop("Pumpkin", 6, 5, 1, 1);
            Prop("Pumpkin", -6, -6, 1, 1);
            Patch("CorruptGround", -10, -7, 2, 2, 31);
            Patch("CorruptGround", 9, 10, 2, 2, 32);
            Prop("Fungi", -10, -6, 1, 1);
            Prop("Fungi", 9, 9, 1, 1);
        }

        static void AbandonedFortressVisual()
        {
            CornerGrowth();
            GravelPath(-1, -9, 2, 22);
            // Four corner quarters and a central broken wall produce the reference's lanes.
            foreach (int side in new[] {-1, 1})
            {
                int x = side < 0 ? -10 : 5;
                WallRun(x, 10, 6);
                WallRun(side < 0 ? -10 : 10, 6, 5, true);
                WallRun(x, -8, 6);
                WallRun(side < 0 ? -10 : 10, -8, 5, true);
                Prop("Arch", x + 1, 8, 3, 3);
                Prop("Arch", x + 1, -7, 3, 3);
                Prop("Torch", x + 3, 7, 1, 2);
                Prop("Torch", x + 3, -6, 1, 2);
                Prop("Barrel", x + 2, 6, 1, 1);
                Prop("Barrel", x + 3, 6, 1, 1);
                Prop("Barrel", x + 2, -4, 1, 1);
                Prop("Crate", x + 1, -4, 1, 1);
            }
            WallRun(-4, 1, 7);
            WallRun(-4, 1, 4, true);
            WallRun(2, 3, 3);
            Prop("Rubble", -4, 4, 2, 2);
            Prop("Rubble", 2, 4, 2, 2);
            Prop("Barrel", -2, 0, 1, 1);
            Prop("Barrel", -1, 0, 1, 1);
            Prop("ColumnBroken", -7, 1, 1, 2);
            Prop("ColumnBroken", 7, -2, 1, 2);
            Prop("Rubble", 2, -6, 2, 2);
            Prop("Rubble", -2, 7, 2, 2);
        }

        static void SanctuaryRuinsVisual()
        {
            CornerGrowth();
            Pool(-10, 7, 6, 5);
            Pool(5, 7, 5, 5);
            Pool(-10, -7, 6, 6);
            Pool(5, -7, 5, 6);
            Ground("Stone", -3, 0, 6, 5);
            Prop("BlueShrine", -2, 1, 4, 3);
            Prop("Crystal", -1, 2, 2, 3);
            foreach (var p in new[] {(-4, 7), (3, 7), (-5, 2), (4, 2), (-4, -4), (3, -4)})
            {
                Prop("ShrineColumn", p.Item1, p.Item2, 1, 3);
                Prop("BlueCrystal", p.Item1 + 1, p.Item2 - 1, 1, 1);
            }
            foreach (var p in new[] {(-2, 6), (1, 6), (-3, -2), (2, -2)})
                Prop("Crystal", p.Item1, p.Item2, 1, 1);
            foreach (var p in new[] {(-8, 9), (7, 9), (-8, -4), (7, -4)})
                Prop("Lily", p.Item1, p.Item2, 1, 1);
            GravelPath(-1, -9, 2, 8);
            GravelPath(-1, 6, 2, 7);
            Prop("Rubble", -2, 10, 2, 1);
            Prop("Rubble", 1, -7, 2, 1);
        }

        static void RitualMark(int x, int y, int size)
        {
            Prop("RitualSW", x, y, size, size);
            Prop("RitualS", x + size, y, size, size);
            Prop("RitualSE", x + size * 2, y, size, size);
            Prop("RitualNW", x, y + size, size, size);
            Prop("RitualN", x + size, y + size, size, size);
            Prop("RitualNE", x + size * 2, y + size, size, size);
        }

        static void AbandonedCemeteryVisual()
        {
            CornerGrowth();
            Prop("Crypt", -10, 6, 4, 4);
            Prop("Crypt", 6, 6, 4, 4);
            GravelPath(-1, -8, 2, 20);
            Patch("Dirt", 0, 2, 5, 5, 41);
            Prop("Altar", -1, 0, 3, 5);
            // The altar sits inside a loose ring of graves and small soul flames.
            foreach (var p in new[] {(-5, 5), (-3, 7), (2, 7), (4, 5), (-6, 1), (5, 1), (-4, -2), (3, -2)})
            {
                Prop("Grave1", p.Item1, p.Item2, 1, 2);
                Prop("SoulBrazier", p.Item1 + 1, p.Item2, 1, 1);
            }
            foreach (var p in new[] {(-9, -6), (6, -6)})
            {
                WallRun(p.Item1, p.Item2, 4);
                Prop("Column", p.Item1, p.Item2, 1, 3);
                Prop("ColumnBroken", p.Item1 + 3, p.Item2, 1, 2);
            }
            Prop("Stump", -10, 1, 2, 1);
            Prop("Stump", 8, 1, 2, 1);
            Prop("Stump", -1, -6, 2, 1);
            foreach (var p in new[] {(-9, 10), (7, 10), (-9, -3), (8, -3), (-4, -7), (4, -7)})
            {
                Prop("Rock", p.Item1, p.Item2, 1, 1);
                Prop("Bones", p.Item1 + 1, p.Item2, 1, 1);
            }
        }

        static void OldQuarryVisual()
        {
            CornerGrowth();
            // Uneven large masonry masses define a diagonal, open working yard.
            Ground("Stone", -10, 5, 5, 4);
            for(int x=-10;x<-5;x+=2)for(int y=6;y<9;y+=2)Prop("Rock",x,y,2,2);
            WallRun(-10, 5, 5);
            WallRun(-6, 5, 4, true);
            Ground("Stone", 4, 9, 6, 3);
            for(int x=4;x<10;x+=2)Prop("Rock",x,10,2,2);
            WallRun(4, 9, 6);
            WallRun(9, 7, 4, true);
            Ground("Stone", 7, 0, 3, 5);
            for(int y=1;y<5;y+=2)Prop("Rock",7,y,2,2);
            WallRun(7, 0, 3);
            WallRun(9, 0, 5, true);
            Ground("Stone", -10, -8, 6, 3);
            for(int x=-10;x<-4;x+=2)Prop("Rock",x,-8,2,2);
            WallRun(-10, -6, 6);
            Ground("Stone", 3, -7, 4, 4);
            for(int x=3;x<7;x+=2)for(int y=-7;y<-4;y+=2)Prop("Rock",x,y,2,2);
            WallRun(3, -7, 4);
            WallRun(6, -7, 4, true);
            foreach (var p in new[] {(-2, 5), (1, 3), (-1, -1)})
                Prop("Column", p.Item1, p.Item2, 1, 3);
            foreach (var p in new[] {(-8, 10), (6, 7), (-8, -4), (8, -8), (4, 1)})
            {
                Prop("Crate", p.Item1, p.Item2, 1, 1);
                Prop("Crate", p.Item1 + 1, p.Item2, 1, 1);
            }
            foreach (var p in new[] {(-7, 2), (-4, 10), (1, 10), (7, 5), (-7, -2), (2, -3), (0, -7), (8, -3)})
            {
                Prop("Rock", p.Item1, p.Item2, 1, 1);
                Prop("Rubble", p.Item1 + 1, p.Item2 - 1, 1, 1);
            }
            Patch("Dirt", -1, 1, 3, 5, 51);
            Prop("Barrel", -9, -3, 1, 1);
            Prop("Barrel", 8, 6, 1, 1);
        }

        static void DefiledTempleVisual()
        {
            CornerGrowth();
            Prop("SkullGate", -6, 9, 12, 4);
            GravelPath(-1, -9, 2, 18);
            Ground("Stone", -4, -1, 8, 7);
            RitualMark(-3, 0, 2);
            Prop("Column", -1, 1, 2, 4);
            Prop("RedBrazier", -1, 4, 2, 2);
            foreach (var p in new[] {(-4, 2), (3, 2), (-1, -2)})
                Prop("RedBrazier", p.Item1, p.Item2, 1, 2);
            foreach (int x in new[] {-10, 9})
            foreach (int y in new[] {-6, 2, 7})
            {
                Prop("Column", x, y, 1, 3);
                Prop("Banner", x < 0 ? x + 1 : x - 1, y, 1, 3);
            }
            Prop("ColumnBroken", -4, -7, 1, 3);
            Prop("ColumnBroken", 3, -7, 1, 3);
            Prop("Torch", -5, 8, 1, 2);
            Prop("Torch", 4, 8, 1, 2);
            Prop("Rubble", -7, -2, 2, 1);
            Prop("Rubble", 6, -3, 2, 1);
        }
    }
}
