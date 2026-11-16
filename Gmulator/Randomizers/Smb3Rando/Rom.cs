using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Smb3Rando;

public class Rom
{
    public enum LevelType
    {
        None = 0,
        Start = 1 << 0,
        Regular = 1 << 1,
        Fortress = 1 << 2,
        Ship = 1 << 3,
        HammerBro = 1 << 4,
        Castle = 1 << 5,
        Lost = 1 << 6,
        Boss = 1 << 7,
        CoinShip = 1 << 8,
        Pipe = 1 << 9,
        Hidden = 1 << 10,
        Tower = 1 << 11,
        ToadHouse = 1 << 12,
        Spade = 1 << 13,
        Entrance = 1 << 14,
        Exit = 1 << 15,
        Any = -1
    };
    public enum LevelEnemyType
    { // type used for enemy randomizations
        None = 0,
        Normal = 1 << 0,
        Amphibious = 1 << 1,
        Submerged = 1 << 2,
        Arial = 1 << 3,
        Plant = 1 << 4,
        Fortress = 1 << 5,
        Ship = 1 << 6,
        HammerBro = 1 << 7,
        Boss = 1 << 8,
        Bowser = 1 << 9,
        CoinShip = 1 << 10,
        Undefined = 1 << 11,
        Any = -1
    };
    public enum EnemyType
    { // type used for enemy randomizations
        None = 0,
        Enemy = 1 << 0,
        Piranha = 1 << 1,
        Platform = 1 << 2,
        HammerBro = 1 << 3,
        Koopaling = 1 << 4,
        Special = 1 << 5,
        Water = 1 << 6,
        Event = 1 << 7,
        Spawner = 1 << 8,
        Unique = 1 << 9,
        NonEnemy = 1 << 10,
        Any = -1
    };
    public enum WorldFlag
    {
        Null = 0,
        World1 = 1 << 0,
        World2 = 1 << 1,
        World3 = 1 << 2,
        World4 = 1 << 3,
        World5 = 1 << 4,
        World6 = 1 << 5,
        World7 = 1 << 6,
        World8 = 1 << 7,
        WorldLost = 1 << 8,
        Any = -1
    };
    public enum WorldIndex
    { // warp values
        World1 = 0,
        World2 = 1 << 0,
        World3 = 1 << 1,
        World4 = 1 << 2,
        World5 = 1 << 3,
        World6 = 1 << 4,
        World7 = 1 << 5,
        World8 = 1 << 6,
        Any = -1
    };

    public readonly List<World> Worlds;
    public readonly List<List<Level>> Levels;
    public const string WorldsPath = "Rando/Smb3Worlds.json";
    public const string LevelsPath = "Rando/Smb3Levels.json";

    // to change the world the pipes warp you to, set the world number to the bottom 4 bits
    public readonly int[] warpZonePointer =
    [
        0x19C51, 0x19C52, 0x19C53, // entrances to worlds 2, 3, and 4
        0x19C55, 0x19C56, 0x19C57, // entrances to worlds 5, 6, and 7
                          0x19C59, // entrance to world 8
    ];

    // position where to land in warp world based on the world the player came from
    public readonly int[] warpZoneLandingY =
    [
        0x50, 0x70, 0x70,
        0x70, 0x70, 0x70,
        0x90, 0x90, 0x90
    ];

    public readonly int[] warpZoneLandingX =
    [
        0x40, 0x40, 0x40,
        0x40, 0x40, 0x40,
        0x80, 0x80, 0x80
    ];

    public readonly int warpZoneLandingYPointer = 0x1630A; // 1 byte per world (including warp world)
    public readonly int warpZoneLandingXPointer = 0x1631C; // 1 byte per world (including warp world)
    public readonly int mapPalettePointer = 0x36BE2;

    public readonly int mapPaletteIndexPointer = 0x1842D;

    //worldStartPointer= 0x3DFE3,
    // must apply patch.addWorldOrderArray for this to have any effect
    public readonly int worldOrderPointer = 0x3DFC6; // 7 bytes

    // 28 bytes, 4 bytes for each world number
    // y position, sprite, palette (?), x position
    public readonly int warpZoneNumberSpritePointer = 0x15194;
    // uses the mario coin for the world 1 number since there is no sprite for the number 1
    public int[] warpZoneNumberSprite = [0x63, 0x91, 0x93, 0x95, 0x97, 0x99, 0x9B, 0x9D];

    public int[] mapTilePointer = [
        0x185BA, // world 1
        0x1864B, // world 2
        0x1876C, // world 3
        0x1891D, // world 4
        0x18A3E, // world 5
        0x18B5F, // world 6
        0x18D10, // world 7
        0x18E31, // world 8
        0x19072 // warp zone
    ];

    public int[] levelStylePalettePointer =
    [
        // 8 groups of 16 bytes for bg palettes
        // 4 groups of 16 bytes for sprite palettes
        0x36CA2, // plains
        0x36D62, // fortress
        0x36E22, // HillsUnder
        0x36EE2, // HighUp
        0x36FA2, // Plant
        0x37062, // Water
        0x37122, // Toad
        0x371E2, // PipeMaze
        0x372A2, // Desert
        0x37362, // Airship
        0x37422, // Giant
        0x374E2, // Ice
        0x375A2, // Sky
        0x37662, // underground/2p vs
        0x37722 // bonus
    ];

    public Rom()
    {
        var options = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenReading
        };

        Levels = JsonSerializer.Deserialize<List<List<Level>>>(File.ReadAllText(LevelsPath));
        Worlds = JsonSerializer.Deserialize<List<World>>(File.ReadAllText(WorldsPath), options);
    }

    public List<List<Level>> GetLevelsWithProperty(Func<Level, LevelType, bool> propFunc, LevelType type, WorldFlag world = WorldFlag.Any)
    {
        List<List<Level>> lvls =
        [
            [],[],[],[],[],[],[],[],[],
        ];

        if ((world & WorldFlag.World1) != 0)
        {
            for (int i = 0; i < Levels[0].Count; i++)
            {
                Level level = Levels[0][i];
                if (propFunc(level, type))
                {
                    lvls[0].Add(level);
                }
            }
        }

        if ((world & WorldFlag.World2) != 0)
        {
            for (int i = 0; i < Levels[1].Count; i++)
            {
                Level level = Levels[1][i];
                if (propFunc(level, type))
                {
                    lvls[1].Add(level);
                }
            }
        }

        if ((world & WorldFlag.World3) != 0)
        {
            for (int i = 0; i < Levels[2].Count; i++)
            {
                Level level = Levels[2][i];
                if (propFunc(level, type))
                {
                    lvls[2].Add(level);
                }
            }
        }

        if ((world & WorldFlag.World4) != 0)
        {
            for (int i = 0; i < Levels[3].Count; i++)
            {
                Level level = Levels[3][i];
                if (propFunc(level, type))
                {
                    lvls[3].Add(level);
                }
            }
        }

        if ((world & WorldFlag.World5) != 0)
        {
            for (int i = 0; i < Levels[4].Count; i++)
            {
                Level level = Levels[4][i];
                if (propFunc(level, type))
                {
                    lvls[4].Add(level);
                }
            }
        }

        if ((world & WorldFlag.World6) != 0)
        {
            for (int i = 0; i < Levels[5].Count; i++)
            {
                Level level = Levels[5][i];
                if (propFunc(level, type))
                {
                    lvls[5].Add(level);
                }
            }
        }

        if ((world & WorldFlag.World7) != 0)
        {
            for (int i = 0; i < Levels[6].Count; i++)
            {
                Level level = Levels[6][i];
                if (propFunc(level, type))
                {
                    lvls[6].Add(level);
                }
            }
        }

        if ((world & WorldFlag.World8) != 0)
        {
            for (int i = 0; i < Levels[7].Count; i++)
            {
                Level level = Levels[7][i];
                if (propFunc(level, type))
                {
                    lvls[7].Add(level);
                }
            }
        }

        if ((world & WorldFlag.WorldLost) != 0)
        {
            for (int i = 0; i < Levels[8].Count; i++)
            {
                Level level = Levels[8][i];
                if (propFunc(level, type))
                {
                    lvls[8].Add(level);
                }
            }
        }

        return lvls;
    }

    public class Level
    {
        public int bytes3 { get; set; }
        public int bytes4 { get; set; }
        public int enemyCount { get; set; }
        public int enemyPointer { get; set; }
        public int objectPointer { get; set; }
        public LevelType type { get; set; }
        public EnemyType enemyType { get; set; }
        public string name { get; set; }
        public int[] mapOffset { get; set; }
    }

    public class World
    {
        public int mapTilePointer { get; set; }
        public int mapLocationPointer { get; set; }
        public int mapLocationCount { get; set; }
        public int? mapAirshipLayoutPointer { get; set; }
        public int? mapAirshipObjectPointer { get; set; }
        public int? hammerBroItemsPointer { get; set; }
        public int mapSpritePointer { get; set; }
    }
}
