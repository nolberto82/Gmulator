using System;
using System.Collections.Generic;
using System.IO.Hashing;
using System.Text;
using System.Text.Json;
using static Smb3Rando.Rom;

namespace Smb3Rando;

internal class Main
{
    private readonly uint CRC = 0x0B742B33;

    public void Start(string filename)
    {
        if (!File.Exists(LevelsPath) || !File.Exists(WorldsPath))
            return;

        if (!File.Exists(filename))
            return;

        byte[] rom = File.ReadAllBytes(filename);

        uint result = Crc32.HashToUInt32(rom);

        if (result != CRC)
            return;

        (bool, string) res = Randomize(rom);
        if (res.Item1)
        {
            File.WriteAllBytes($"{filename}{res.Item2}.nes", rom);
        }
    }

    private static (bool, string) Randomize(byte[] ROM)
    {
        Rom rom = new();
        Random random = new();
        int seed = random.Next();
        Shuffle shuffle = new(rom, seed);

        int[] flags = [0, 0];
        shuffle.RegularStages(ROM);
        flags[0] |= 1 << 0;

        shuffle.Fortresses(ROM);
        flags[0] |= 1 << 2;

        shuffle.Castles(ROM);
        flags[0] |= 1 << 4;

        shuffle.WorldOrder(ROM);
        flags[0] |= 1 << 10;

        shuffle.WorldPalettes(ROM);
        flags[0] |= 1 << 13;

        shuffle.StagePalettes(ROM);
        flags[1] |= 1 << 2;

        byte[] bytes = Encoding.ASCII.GetBytes($"{flags[0]} {flags[1]}");
        string flagString = Convert.ToBase64String(bytes);

        return (true, $"_{seed}_{flagString}");
    }
}


public class WorldData
{
    public string Name { get; set; }
    public int Index { get; set; }
    public int MapLocationPointer { get; set; }
    public int[] Header { get; set; }
    public int count { get; set; }
    public List<List<int>> dataPointer { get; set; }
    public List<List<dynamic>> data { get; set; }
    public List<float?> tiles { get; set; }


    public WorldData(byte[] ROM, int world, Rom rom)
    {
        Name = $"{world + 1}";
        Index = world;
        MapLocationPointer = rom.Worlds[world].mapLocationPointer;
        Header =
        [
            ROM[MapLocationPointer],
            ROM[MapLocationPointer+1],
            ROM[MapLocationPointer+2],
            ROM[MapLocationPointer+3],
        ];
        count = rom.Worlds[world].mapLocationCount;

        dataPointer = [[], [], [], []];
        data = [[], [], [], []];
        tiles = [];

        var startPtr = MapLocationPointer + 4;

        for (int i = 0; i < count; i++)
        {
            var datasetWPointer = startPtr + i; // 1 byte per count
            var datasetXPointer = startPtr + count + i;  // 1 byte per count
            var datasetYPointer = startPtr + count + count + (i * 2);  // 2 bytes per count
            var datasetZPointer = startPtr + count + count + (count * 2) + (i * 2); // 2 bytes per count

            dataPointer[0].Add(datasetWPointer);
            dataPointer[1].Add(datasetXPointer);
            dataPointer[2].Add(datasetYPointer);
            dataPointer[3].Add(datasetZPointer);

            // copy level pointer data
            data[0].Add(ROM[datasetWPointer]);
            data[1].Add(ROM[datasetXPointer]);
            data[2].Add(new[] { ROM[datasetYPointer], ROM[datasetYPointer + 1] });
            data[3].Add(new[] { ROM[datasetZPointer], ROM[datasetZPointer + 1] });
        }

        var offset = rom.Worlds[world].mapSpritePointer;
        var reachedEnd = false;
        for (var z = 0; z < 4; z++)
        {
            List<float?> screen = [];
            for (var y = 0; y < 9; y++)
            {
                List<float?> row = [];
                for (var x = 0; x < 16; x++)
                {
                    var index = Utility.To1D(x, y, z, 16, 9);
                    var tileSpriteOffset = offset + index;

                    if (!reachedEnd)
                    {
                        if (ROM[(int)tileSpriteOffset] == 0xFF)
                        {
                            reachedEnd = true;
                        }
                    }

                    if (reachedEnd)
                    {
                        row.Add(null);
                    }
                    else
                    {
                        row.Add(tileSpriteOffset);
                    }
                }

                if (reachedEnd)
                    screen.Add(null);
                else
                    screen.AddRange(row);
            }

            if (reachedEnd)
                tiles.Add(null);
            else
                tiles.AddRange(screen);
        }
    }
}
