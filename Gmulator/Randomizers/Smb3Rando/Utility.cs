using System;
using System.Collections.Generic;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using static Smb3Rando.Rom;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Smb3Rando;

internal class Utility
{
    public static float To1D(int x, int y, int z, int width, int height)
    {
        return (float)Math.Floor((decimal)x + y * width + z * width * height);
    }

    public static void writeMapLevelPointers(byte[] ROM, WorldData oldWorldData, Level oldLevel, WorldData newWorldData, Level newLevel)
    {
        //console.log(newLevel);

        var oldV1 = oldWorldData.data[0][oldLevel.mapOffset[0]];
        var randomV1 = newWorldData.data[0][newLevel.mapOffset[0]];
        ROM[oldWorldData.dataPointer[0][oldLevel.mapOffset[0]]] = (byte)((oldV1 & 0xF0) | (randomV1 & 0x0F));

        // not sure what this does but appears to have something 
        // to do with the location of the level on the world map
        // shuffling this value will make some levels appear as
        // hammer bro stages without enemies (i.e. empty tiles
        // where hammer bros can march to but there is no hammer bro)
        //var oldV2 = oldWorldData.data[1][oldLevel.mapOffset];
        //var randomV2 = newWorldData.data[1][newLevel.mapOffset];
        //ROM[oldWorldData.dataPointer[1][oldLevel.mapOffset]] = oldV2;

        var randomB1V3 = newWorldData.data[2][newLevel.mapOffset[0]][0];
        var randomB2V3 = newWorldData.data[2][newLevel.mapOffset[0]][1];
        ROM[oldWorldData.dataPointer[2][oldLevel.mapOffset[0]]] = randomB1V3;
        ROM[oldWorldData.dataPointer[2][oldLevel.mapOffset[0]] + 1] = randomB2V3;

        var randomB1V4 = newWorldData.data[3][newLevel.mapOffset[0]][0];
        var randomB2V4 = newWorldData.data[3][newLevel.mapOffset[0]][1];
        ROM[oldWorldData.dataPointer[3][oldLevel.mapOffset[0]]] = randomB1V4;
        ROM[oldWorldData.dataPointer[3][oldLevel.mapOffset[0]] + 1] = randomB2V4;
    }

    public static void Patch(dynamic patchObj, byte[] target)
    {
        foreach (var k in patchObj)
        {
            var key = k.Key;
            var addr = Convert.ToInt32(key, 16);

            for (int i = 0; i < patchObj[key].Length; i++)
            {
                byte? value = null;
                if (patchObj[key][i].GetType() == typeof(string))
                    value = Convert.ToByte(patchObj[key][i], 16);
                else if (patchObj[key][i].GetType() == typeof(byte))
                    value = patchObj[key][i];

                if (value != null)
                    target[addr + i] = (byte)value;
            }
        }
    }

    public static List<List<int>> getNESColorPalette()
    {
        List<List<int>> palette = [];
        for (var i = 0; i < 4; i++)
        {
            List<int> row = [];
            if (i == 0 || i == 1)
            {
                for (var j = 0; j < 12; j++)
                {
                    var paletteIndex = (i << 4) | (j + 1);
                    row.Add(paletteIndex);
                }
            }
            else
            {
                for (var j = 0; j < 13; j++)
                {
                    var paletteIndex = (i << 4) | (j + 1);
                    row.Add(paletteIndex);
                }
            }

            palette.AddRange(row);
        }

        return palette;
    }

    public static int getRandomNESPaletteColor(List<List<int>> palette,Random random)
    {
        var row = random.Next(4);
        var col = -1;
        if (row == 0 || row == 1)
        {
            col = random.Next(12);
        }
        else
        {
            col = random.Next(13);
        }

        return palette[row][col];
    }
}
