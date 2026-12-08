using Gmulator.Interfaces;
using System.ComponentModel.Design;

namespace Gmulator.Core.Snes;

public sealed class SnesMapper(MemoryMap map) : ISaveState
{
    public string Name { get; private set; }
    public int Map { get; private set; }
    public bool Speed { get; private set; }
    public bool SramEnabled { get; set; }
    public int Coprocessor { get; private set; } = 0;
    public byte[] Rom { get; private set; }
    public int RomSize { get; private set; }
    public int RamSize { get; private set; }
    public byte[] Sram { get; private set; }
    public SnesMmu Mmu { get; private set; }

    public List<MemoryHandler> MemoryHandler = map.Handlers;
    private Timer _saveTimer;
    private Mapmode Mapper;
    public enum Mapmode
    {
        LoROM, HiROM, ExHiROM = 5
    }

    public const int Gsu = 1;
    public const int Sa1 = 3;

    private readonly int[] offsets = [0x00000, 0x000200, 0x008000, 0x008200, 0x408000, 0x408200];

    public void Reset(Snes snes)
    {
        var CpuMap = snes.CpuMap;
        if (Mapper == Mapmode.LoROM)
        {
            CpuMap.LoRom(0x00, 0x7d, 0x8000, 0xffff, Read, Write);
            CpuMap.LoRom(0x80, 0xff, 0x8000, 0xffff, Read, Write);

            if (Coprocessor != Gsu)
            {
                CpuMap.Sram(0x70, 0x7d, 0x0000, 0x7fff, ReadSram, WriteSram);
                CpuMap.Sram(0xf0, 0xff, 0x0000, 0x7fff, ReadSram, WriteSram);
            }
        }
        else
        {
            if (Map == 0x25)
            {
                CpuMap.HiRom(0xc0, 0xff, 0x0000, 0xffff, Read, Write);
                CpuMap.HiRom(0x40, 0x7d, 0x0000, 0xffff, Read, Write, 0x400);
                CpuMap.HiRom(0x00, 0x3f, 0x8000, 0xffff, Read, Write, 0x400);
                CpuMap.HiRom(0x80, 0xbf, 0x8000, 0xffff, Read, Write);
            }
            else
            {
                CpuMap.HiRom(0x00, 0x3f, 0x8000, 0xffff, Read, Write);
                CpuMap.HiRom(0x80, 0xbf, 0x8000, 0xffff, Read, Write);
                CpuMap.HiRom(0x40, 0x7d, 0x0000, 0xffff, Read, Write);
                CpuMap.HiRom(0xc0, 0xff, 0x0000, 0xffff, Read, Write);
            }

            CpuMap.Sram(0x20, 0x3f, 0x6000, 0x7fff, ReadSram, WriteSram);
            CpuMap.Sram(0x70, 0x7d, 0x6000, 0x7fff, ReadSram, WriteSram);
            CpuMap.Sram(0xa0, 0xbf, 0x6000, 0x7fff, ReadSram, WriteSram);
        }

        if (Coprocessor == Sa1)
        {
            var Sa1Map = snes.Sa1.Sa1Map;
            var Cpu = snes.Cpu;
            var Sa1 = snes.Sa1;
            Sa1Map.LoRom(0x00, 0x7d, 0x8000, 0xffff, Read, Write);
            Sa1Map.LoRom(0x80, 0xff, 0x8000, 0xffff, Read, Write);

            CpuMap.LoRom(0x00, 0x3f, 0x8000, 0xffff, Read, Write);
            CpuMap.LoRom(0x80, 0xbf, 0x8000, 0xffff, Read, Write);

            Sa1Map.HiRom(0xc0, 0xff, 0x0000, 0xffff, Read, Write);
            CpuMap.HiRom(0xc0, 0xff, 0x0000, 0xffff, Read, Write);

            CpuMap.Sram(0x00, 0x3f, 0x6000, 0x7fff, Sa1.ReadCpuBwRam, Sa1.WriteCpuBwRam);
            CpuMap.Sram(0x80, 0xbf, 0x6000, 0x7fff, Sa1.ReadCpuBwRam, Sa1.WriteCpuBwRam);
            Sa1Map.Sram(0x00, 0x3f, 0x6000, 0x7fff, Sa1.ReadSa1BwRam, Sa1.WriteSa1BwRam);
            Sa1Map.Sram(0x80, 0xbf, 0x6000, 0x7fff, Sa1.ReadSa1BwRam, Sa1.WriteSa1BwRam);
        }
        else if (Coprocessor == Gsu)
        {
            var GsuMap = snes.Gsu.GsuMap;
            GsuMap.LoRom(0x00, 0x3f, 0x8000, 0xffff, Read, Write);
            GsuMap.LoRom(0x80, 0xff, 0x8000, 0xffff, Read, Write);

            CpuMap.LoRom(0x00, 0x3f, 0x8000, 0xffff, Read, Write);
            CpuMap.LoRom(0x80, 0xbf, 0x8000, 0xffff, Read, Write);

            CpuMap.Sram(0x00, 0x3f, 0x6000, 0x7fff, ReadSram, WriteSram);
            CpuMap.Sram(0x80, 0xbf, 0x6000, 0x7fff, ReadSram, WriteSram);
        }


    }

    public int Read(int addr)
    {
        if (Rom == null) return 0;
        int a = MemoryHandler[addr >> 12].Offset + (addr & 0xfff);
        return Rom[a % Rom.Length];
    }

    public static void Write(int addr, int value)
    {

    }

    public int ReadSram(int addr)
    {
        if (!SramEnabled || Sram == null)
            return 0;
        return Sram[addr & (Sram.Length - 1)];
    }

    public void WriteSram(int addr, int value)
    {
        if (!SramEnabled || Sram == null)
            return;
        Sram[addr & (Sram.Length - 1)] = (byte)value;
        _saveTimer ??= new Timer(SaveSram, null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));
    }

    public int ReadBwRam(int addr) => Sram[addr & Sram.Length - 1];

    public void WriteBwRam(int addr, int value) => Sram[addr & Sram.Length - 1] = (byte)value;

    public int ReadBwRamMirror(int addr) => Sram[addr & (Sram.Length - 1)];

    public void WriteBwRamMirror(int addr, int value) => Sram[addr & (Sram.Length - 1)] = (byte)value;

    public void LoadSram()
    {
        var name = Path.GetFileNameWithoutExtension($"{Name}");
        if (File.Exists($"{SaveDirectory}/{name}.srm"))
        {
            var data = File.ReadAllBytes($"{SaveDirectory}/{name}.srm");
            if (data?.Length > 0)
                Sram = data;
        }
    }

    private void SaveSram(object state)
    {
        try
        {
            var name = Path.GetFileNameWithoutExtension($"{Name}");
            File.WriteAllBytes($"{SaveDirectory}/{name}.srm", Sram);
        }
        catch (IOException)
        {
            _saveTimer?.Dispose();
            _saveTimer = null;
        }
    }

    public bool LoadRom(string name)
    {
        if (name == string.Empty) return false;
        Name = name;
        Rom = File.ReadAllBytes(Name);
        return Rom != null;
    }

    public bool GetMapper(Snes snes, byte[] rom)
    {
        int highscore = -1;
        Mmu = snes.Mmu;
        for (int i = 0; i < offsets.Length; i++)
        {
            int score = -1;
            int o = offsets[i];
            if (rom.Length < o + 0x7fff)
                continue;

            Rom = [.. rom.Skip(rom.Length % 1024)];
            Map = rom[o + 0x7fd5] & 0xef;
            Speed = (rom[o + 0x7fd5] & 0x10) != 0;
            SramEnabled = rom[o + 0x7fd6] != 0;
            Coprocessor = rom[o + 0x7fd6] & 0xf0;
            RomSize = 0x400 << rom[o + 0x7fd7];
            RamSize = 0x400 << rom[o + 0x7fd8];

            var map = Map & 0x37;

            var reset = rom[o + 0x7ffc] | rom[o + 0x7ffd] << 8;
            if (reset < 0x8000)
                continue;

            var complement = rom[o + 0x7fdc] | rom[o + 0x7fdd] << 8;
            var checksum = rom[o + 0x7fde] | rom[o + 0x7fdf] << 8;
            if (complement + checksum == 0xffff && complement != 0 && checksum != 0)
                score += 4;

            var op = rom[o + (reset & 0x7fff)];
            switch (op)
            {
                case 0x78 or 0x18 or 0x38 or 0x9c or 0x4c or 0x5c:
                    score += 8;
                    break;
                case 0xc2 or 0xe2 or 0xad or 0xae or 0xac or 0xaf or
                    0xa9 or 0xa2 or 0xa0 or 0x20 or 0x22:
                    score += 4;
                    break;
            }

            if (o <= 0x0200 && map == 0x20 || map == 0x30)
                score += 2;

            if (o <= 0x8200 && map == 0x21 || map == 0x31)
                score += 2;

            if (score > highscore)
            {
                if (o <= 0x0200)
                {
                    if (map == 0x23)
                    {
                        Coprocessor = Sa1;
                        Mapper = Mapmode.LoROM;
                        Sram = new byte[RamSize];
                        return true;
                    }
                    else
                    {
                        Mapper = Mapmode.LoROM;
                        if (Coprocessor == 0x10)
                        {
                            Coprocessor = Gsu;
                            RamSize = 0x400 << rom[o + 0x7fbd];
                            if (RamSize == 0)
                                RamSize = 0x10000;
                        }
                        else
                            Sram = new byte[RamSize];
                        return true;
                    }
                }
                else if (o <= 0x8200)
                {
                    Mapper = Mapmode.HiROM;
                    Sram = new byte[RamSize];
                    return true;
                }
                highscore = score;
            }
        }
        return false;
    }

    public void Save(BinaryWriter bw)
    {
        bw.Write(Sram);
    }

    public void Load(BinaryReader br)
    {
        Sram = ReadArray<byte>(br, Sram.Length);
    }

    private readonly Dictionary<int, string> RomTypes = new()
    {
        [0x00] = "LoRom",
        [0x01] = "HiRom",
        [0x03] = "SA-1 ROM",
        [0x10] = "LoROM + FastROM",
        [0x11] = "HiROM + FastROM",
        [0x12] = "SDD-1 ROM",
        [0x13] = "",
        [0x15] = "ExHiRom"
    };

    public Dictionary<string, string> GetCartInfo() => new()
    {
        ["Game"] = Path.GetFileNameWithoutExtension(Name),
        ["Type"] = $"{RomTypes.TryGetValue(Map, out _)}",
        ["Id"] = $"{Map:X2}"
    };
}
