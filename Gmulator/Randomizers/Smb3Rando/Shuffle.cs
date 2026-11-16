
using Microsoft.VisualBasic;
using System.Runtime.Intrinsics.Arm;
using System.Text.RegularExpressions;
using static Smb3Rando.Rom;

namespace Smb3Rando;

public class Shuffle
{
    private readonly Rom Rom;
    private readonly Random _random;

    public Shuffle(Rom rom, int seed)
    {
        Rom = rom;
        _random = new Random(seed);
    }

    private static bool PropertyFunc(Level level, LevelType type)
    {
        if ((level.type & type) != 0 && ((level.type & LevelType.Entrance) != 0))
            return true;

        return false;
    }

    public void RegularStages(byte[] ROM)
    {
        var leveList = Rom.GetLevelsWithProperty(PropertyFunc, LevelType.Regular);

        List<List<Level>> levelPool = [];
        List<WorldData> worldData = [];
        for (int i = 0; i < 8; i++)
        {
            worldData.Add(new WorldData(ROM, i, Rom));

            List<Level> worldLevels = [];
            for (int j = 0; j < leveList[i].Count; j++)
                worldLevels.Add(leveList[i][j]);

            levelPool.Add(worldLevels);
        }

        for (int i = 0; i < 8; i++)
        {
            for (int j = 0; j < leveList[i].Count; j++)
            {
                var level = leveList[i][j];

                var randomWorld = _random.Next(8);
                while (levelPool[randomWorld].Count == 0)
                    randomWorld = _random.Next(8);

                var randomLevelIndex = _random.Next(levelPool[randomWorld].Count);
                var randomLevel = levelPool[randomWorld][randomLevelIndex];

                Utility.writeMapLevelPointers(ROM, worldData[i], level, worldData[randomWorld], randomLevel);
                levelPool[randomWorld].Slice(randomLevelIndex, 1);
            }
        }
    }

    public void Fortresses(byte[] ROM)
    {
        var leveList = Rom.GetLevelsWithProperty(PropertyFunc, LevelType.Fortress);

        List<List<Level>> levelPool = [];
        List<WorldData> worldData = [];
        for (int i = 0; i < 8; i++)
        {
            worldData.Add(new WorldData(ROM, i, Rom));

            List<Level> worldLevels = [];
            for (int j = 0; j < leveList[i].Count; j++)
                worldLevels.Add(leveList[i][j]);

            levelPool.Add(worldLevels);
        }

        for (int i = 0; i < 8; i++)
        {
            for (int j = 0; j < leveList[i].Count; j++)
            {
                var level = leveList[i][j];

                var randomWorld = _random.Next(8);
                while (levelPool[randomWorld].Count == 0)
                    randomWorld = _random.Next(8);

                var randomLevelIndex = _random.Next(levelPool[randomWorld].Count);
                var randomLevel = levelPool[randomWorld][randomLevelIndex];

                Utility.writeMapLevelPointers(ROM, worldData[i], level, worldData[randomWorld], randomLevel);
                levelPool[randomWorld].Slice(randomLevelIndex, 1);
            }
        }
    }

    public void Castles(byte[] ROM)
    {
        var levelList = Rom.GetLevelsWithProperty(PropertyFunc, LevelType.Castle,
        WorldFlag.World1 | WorldFlag.World2 | WorldFlag.World3 | WorldFlag.World4 | WorldFlag.World5 | WorldFlag.World6 | WorldFlag.World7);

        // copy airship layout pointers
        int[][] airshipL =
        [
            [ROM[(int)Rom.Worlds[0].mapAirshipLayoutPointer], ROM[(int)(Rom.Worlds[0].mapAirshipLayoutPointer + 1)]],
            [ROM[(int)Rom.Worlds[1].mapAirshipLayoutPointer], ROM[(int)(Rom.Worlds[1].mapAirshipLayoutPointer + 1)]],
            [ROM[(int)Rom.Worlds[2].mapAirshipLayoutPointer], ROM[(int)(Rom.Worlds[2].mapAirshipLayoutPointer + 1)]],
            [ROM[(int)Rom.Worlds[3].mapAirshipLayoutPointer], ROM[(int)(Rom.Worlds[3].mapAirshipLayoutPointer + 1)]],
            [ROM[(int)Rom.Worlds[4].mapAirshipLayoutPointer], ROM[(int)(Rom.Worlds[4].mapAirshipLayoutPointer + 1)]],
            [ROM[(int)Rom.Worlds[5].mapAirshipLayoutPointer], ROM[(int)(Rom.Worlds[5].mapAirshipLayoutPointer + 1)]],
            [ROM[(int)Rom.Worlds[6].mapAirshipLayoutPointer], ROM[(int)(Rom.Worlds[6].mapAirshipLayoutPointer + 1)]],
        ];

        int[][] airshipO =
        [
            [ROM[(int)Rom.Worlds[0].mapAirshipObjectPointer], ROM[(int)(Rom.Worlds[0].mapAirshipObjectPointer+1)]],
            [ROM[(int)Rom.Worlds[1].mapAirshipObjectPointer], ROM[(int)(Rom.Worlds[1].mapAirshipObjectPointer+1)]],
            [ROM[(int)Rom.Worlds[2].mapAirshipObjectPointer], ROM[(int)(Rom.Worlds[2].mapAirshipObjectPointer+1)]],
            [ROM[(int)Rom.Worlds[3].mapAirshipObjectPointer], ROM[(int)(Rom.Worlds[3].mapAirshipObjectPointer+1)]],
            [ROM[(int)Rom.Worlds[4].mapAirshipObjectPointer], ROM[(int)(Rom.Worlds[4].mapAirshipObjectPointer+1)]],
            [ROM[(int)Rom.Worlds[5].mapAirshipObjectPointer], ROM[(int)(Rom.Worlds[5].mapAirshipObjectPointer+1)]],
            [ROM[(int)Rom.Worlds[6].mapAirshipObjectPointer], ROM[(int)(Rom.Worlds[6].mapAirshipObjectPointer+1)]],
        ];

        List<List<Level>> levelPool = [];
        List<WorldData> worldData = [];
        for (var i = 0; i < 7; i++)
        {
            // initialize world data
            worldData.Add(new WorldData(ROM, i, Rom));

            // copy level list
            List<Level> worldLevels = [];
            for (var j = 0; j < levelList[i].Count; j++)
            {
                worldLevels.Add(levelList[i][j]);
            }
            levelPool.Add(worldLevels);
        }

        for (var i = 0; i < 7; i++)
        {
            for (var j = 0; j < levelList[i].Count; j++)
            {
                var level = levelList[i][j];

                var randomWorld = _random.Next(7);
                while (levelPool[randomWorld].Count == 0)
                    randomWorld = _random.Next(7);

                var randomLevelIndex = _random.Next(levelPool[randomWorld].Count);
                var randomLevel = levelPool[randomWorld][randomLevelIndex];

                Utility.writeMapLevelPointers(ROM, worldData[i], level, worldData[randomWorld], randomLevel);

                // swap airship pointers for when it flys off
                ROM[(int)Rom.Worlds[i].mapAirshipLayoutPointer] = (byte)airshipL[randomWorld][0];
                ROM[(int)(Rom.Worlds[i].mapAirshipLayoutPointer + 1)] = (byte)airshipL[randomWorld][1];

                ROM[(int)Rom.Worlds[i].mapAirshipObjectPointer] = (byte)airshipO[randomWorld][0];
                ROM[(int)(Rom.Worlds[i].mapAirshipObjectPointer + 1)] = (byte)airshipO[randomWorld][1];

                levelPool[randomWorld].RemoveRange(randomLevelIndex, 1);
            }
        }
    }

    public void WorldOrder(byte[] ROM)
    {
        Utility.Patch(addWorldOrderArray, ROM);

        List<int> worldPool = [0, 1, 2, 3, 4, 5, 6];
        List<int> randomWorldOrder = [];
        for (var i = 0; i < 7; i++)
        {
            var randomWorldIndex = _random.Next(worldPool.Count);
            var randomWorld = worldPool[randomWorldIndex];
            randomWorldOrder.Add(randomWorld);

            ROM[Rom.worldOrderPointer + i] = (byte)randomWorld;

            worldPool.RemoveRange(randomWorldIndex, 1);
        }

        // update warp pipe destinations
        for (var i = 0; i < Rom.warpZonePointer.Length - 1; i++)
        {
            var worldWarpZone = randomWorldOrder[i + 1];

            ROM[Rom.warpZonePointer[i]] = (byte)((ROM[Rom.warpZonePointer[i]] & 0xF0) | worldWarpZone);

            var numberSpriteOffset = i * 4;
            ROM[Rom.warpZoneNumberSpritePointer + numberSpriteOffset + 1] = (byte)Rom.warpZoneNumberSprite[worldWarpZone];
        }

        for (var i = 0; i < randomWorldOrder.Count; i++)
        {
            var randomWorld = randomWorldOrder[i];

            // set random world warp zone landing point to the point of the world it replaces
            ROM[Rom.warpZoneLandingYPointer + randomWorld] = (byte)Rom.warpZoneLandingY[i];
            ROM[Rom.warpZoneLandingXPointer + randomWorld] = (byte)Rom.warpZoneLandingX[i];
        }
    }

    public void WorldPalettes(byte[] ROM)
    {
        // give world 3 and warp zone their own palettes
        ROM[Rom.mapPaletteIndexPointer + 2] = 0x0A; // world 1
        ROM[Rom.mapPaletteIndexPointer + 8] = 0x0B; // world 1

        var palette = Utility.getNESColorPalette();

        for (var i = 0; i < 12; i++)
        {
            var paletteOffset = i * 16;

            for (var j = 0; j < 16; j++)
            {
                var colorOffset = paletteOffset + j;
                var orginalColor = ROM[Rom.mapPalettePointer + colorOffset];

                if (orginalColor == 0x0F || (orginalColor & 0x0F) == 0x0)
                {
                    // skip black which is *probably* an outline
                    // also skip black or white/grey
                    continue;
                }

                var color = Utility.getRandomNESPaletteColor(palette, _random);
                // this is just a workaround until i fix all my palette stuff
                // allowing black and white/grey to be generated should be a parameter
                // right now i have no idea what getRandomNESPaletteColor will do MonkaS
                while ((color & 0x0F) > 0xC || (color & 0x0F) == 0x0)
                {
                    color = Utility.getRandomNESPaletteColor(palette, _random);
                }

                // completely random colors
                //ROM[rom.mapPalettePointer+colorOffset] = color;

                // keeps shading completely the same
                ROM[Rom.mapPalettePointer + colorOffset] = (byte)((ROM[Rom.mapPalettePointer + colorOffset] & 0xF0) | (color & 0x0F));
            }
        }
    }

    public void StagePalettes(byte[] ROM)
    {
        var palette = Utility.getNESColorPalette();
        for (var style = 0; style < Rom.levelStylePalettePointer.Length; style++)
        {
            for (var i = 0; i < 8; i++)
            {
                var iOffset = i * 16;

                for (var j = 0; j < 16; j++)
                {
                    if (ROM[Rom.levelStylePalettePointer[style] + iOffset + j] == 0x0F)
                    {
                        // skip black which is *probably* an outline
                        continue;
                    }

                    var color = Utility.getRandomNESPaletteColor(palette, _random);

                    // this is just a workaround until i fix all my palette stuff
                    // allowing black and white to be generated should be a parameter
                    // right now i have no idea what getRandomNESPaletteColor will do MonkaS
                    while ((color & 0x0F) > 0xC || (color & 0x0F) == 0x0)
                    {
                        color = Utility.getRandomNESPaletteColor(palette, _random);
                    }

                    // completely random colors
                    //ROM[rom.levelStylePalettePointer[style]+iOffset+j] = color; 

                    // keeps shading completely the same
                    ROM[Rom.levelStylePalettePointer[style] + iOffset + j] = (byte)((ROM[Rom.levelStylePalettePointer[style] + iOffset + j] & 0xF0) | (color & 0x0F));
                }
            }
        }
    }

    private readonly Dictionary<string, string[]> addWorldOrderArray = new()
    {
        ["30cc2"] = [
            "20", "bd", "9f", // JSR Set_Init_World
            "ea", "ea" // NOP (*2)
        ],
        ["30d85"] = [
            "20", "c9", "9f", // JSR Set_Init_World_Debug
            "ea", "ea", "ea" // NOP (*3)
        ],
        ["3d0a1"] = [
            "20", "da", "9f" // JSR Set_Next_World
        ],
        ["3dfc6"] = [
            "0", "1", "2", "3", "4", "5", "6", // .byte $00, $01, $02, $03, $04, $05, $06
            "a2", "0", // LDX #$00
            "8e", "2a", "7", // STX World_Num_Index
            "bd", "b6", "9f", // LDA World_Nums,X
            "8d", "27", "7", // STA World_Num
            "60", // RTS

            "ae", "c8", "3", // LDX World_Num_Debug
            "e0", "7", // CPX #$07
            "f0", "19", // BEQ Set_World_8

            "8e", "2a", "7", // LDX World_Num_Debug
            "bd", "b6", "9f", // CPX #$07
            "8d", "27", "7", // BEQ Set_World_8
            "60", // RTS

            "ae", "2a", "7", // LDX World_Num_Index
            "e0", "6", // CPX #$06
            "f0", "8", // BEQ Set_World_8

            "e8", // INX ; Go to next world!
            "bd", "b6", "9f", // LDA World_Nums,X
            "8d", "27", "7", // STA World_Num
            "60", // RTS

            "a9", "7", // LDA #$07
            "8d", "27", "7", // STA World_Num
            "60" // RTS
        ],
    };
}
