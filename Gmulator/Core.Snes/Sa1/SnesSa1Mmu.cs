using Gmulator.Interfaces;
using Smb3Rando;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;

namespace Gmulator.Core.Snes.Sa1;

public class SnesSa1Mmu : ISaveState
{
    private byte[] _ram;
    private readonly Snes Snes;

    public object RamType { get; private set; }

    private MemoryMap _sa1Map;
    private int[] _mmcBanks;
    private byte[] _rom;
    private readonly int _romMask;

    public SnesSa1Mmu(Snes snes)
    {
        Snes = snes;
        _ram = new byte[0x800];
        _rom = snes.Mapper.Rom;
        _romMask = _rom.Length - 1;
    }

    public void SetMemoryMap(MemoryMap sa1Map, int[] mmcbanks)
    {
        _sa1Map = sa1Map;
        _mmcBanks = mmcbanks;
    }

    public byte[] GetIram() => _ram;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte ReadByte(int addr)
    {
        addr &= 0xffffff;
        int bank = addr >> 16;
        int offset = addr & 0xffff;
        byte value;

        if ((bank & 0x40) == 0)
        {
            if (offset < 0x800 || (offset >= 0x3000 && offset <= 0x37ff))
                value = _ram[offset & 0x7ff];
            else if (offset >= 0x8000)
            {
                int group = ((bank >> 6) & 2) | ((bank >> 5) & 1);
                int mmc = _mmcBanks[group];
                int romBase = (mmc & 0x80) != 0 ? (mmc & 7) << 20 : group << 20;
                value = _rom[(romBase + ((bank & 0x1f) << 15) + (offset & 0x7fff)) % _rom.Length];
            }
            else
            {
                ref readonly var h = ref _sa1Map.Handlers[addr >> 12];
                RamType = h.Type;

                value = h.Kind switch
                {
                    Kind.Sram => Snes.Mapper.Sram.Length > 0 ?
                        Snes.Mapper.Sram[(h.Offset + (addr & 0xfff)) & (Snes.Mapper.Sram.Length - 1)] : (byte)0,
                    Kind.Sa1Reg => (byte)Snes.Sa1.ReadRegister(addr),
                    _ => 0
                };
            }
        }
        else if (bank >= 0xc0)
        {
            int romBase = (_mmcBanks[(bank >> 4) & 3] & 7) << 20;
            value = _rom[(romBase + ((bank & 0x0f) << 16) + offset) % _rom.Length];
        }
        else
        {
            ref readonly var h = ref _sa1Map.Handlers[addr >> 12];
            if (Snes.Debug)
                RamType = h.Type;

            value = h.Kind switch
            {
                Kind.Sram => Snes.Mapper.Sram.Length > 0 ?
                    Snes.Mapper.Sram[(h.Offset + (addr & 0xfff)) & (Snes.Mapper.Sram.Length - 1)] : (byte)0,
                _ => 0
            };
        }

        if (Snes.Debug)
            Snes.Debugger.Watchpoint(addr, value, CpuType.Sa1, false);

        return Snes.ApplyGameGenieCheats(addr, value);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteByte(int addr, byte value)
    {
        addr &= 0xffffff;
        int bank = addr >> 16;
        int offset = addr & 0xffff;

        if ((bank & 0x40) == 0 && (offset < 0x800 || (offset >= 0x3000 && offset <= 0x37ff)))
        {
            _ram[offset & 0x7ff] = value;
        }
        else
        {
            ref readonly var h = ref _sa1Map.Handlers[addr >> 12];
            if (Snes.Debug)
                RamType = h.Type;

            switch (h.Kind)
            {
                case Kind.Sram:
                    if (Snes.Mapper.Sram.Length > 0)
                        Snes.Mapper.Sram[(h.Offset + (addr & 0xfff)) & (Snes.Mapper.Sram.Length - 1)] = value;
                    break;
                case Kind.Sa1Reg:
                    Snes.Sa1.WriteSa1Register(addr, value);
                    break;
            }
        }

        if (Snes.Debug)
            Snes.Debugger.Watchpoint(addr, value, CpuType.Sa1, true);
    }

    public int ReadIram(int addr) => _ram[addr & 0x7ff];

    public void WriteIram(int addr, int value) => _ram[addr & 0x7ff] = (byte)value;

    internal void Reset() => Array.Fill<byte>(_ram, 0);

    public void Save(BinaryWriter bw)
    {
        WriteArray(bw, _ram);
    }

    public void Load(BinaryReader br)
    {
        _ram = ReadArray<byte>(br, _ram.Length);
        _rom = Snes.Mapper.Rom;
    }
}
