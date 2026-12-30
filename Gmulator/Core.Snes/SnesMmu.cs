using Gmulator.Interfaces;
using System.Runtime.CompilerServices;

namespace Gmulator.Core.Snes;

public sealed class SnesMmu(Snes snes) : IMmu, ISaveState
{
    private byte[] _wram = new byte[0x20000];

    public int RamAddr { get; private set; }
    public RamType RamType { get; private set; }
    private MemoryMap CpuMap => Snes.CpuMap;

    private readonly Snes Snes = snes;
    public byte[] Wram => _wram;

    public int GetOffset(int addr)
    {
        var handler = CpuMap.Handlers[(addr >> 12) & 0xfff];
        return handler.Offset + (addr & 0xfff);
    }

    public int ReadPrg(int addr)
    {
        addr &= 0xffffff;
        ref readonly var h = ref CpuMap.Handlers[addr >> 12];
        int romAddr = h.Offset + (addr & 0xfff);
        return Snes.Mapper.Rom[romAddr & h.Mask];
    }

    public int ReadWram(int addr)
    {
        return _wram[(CpuMap.Handlers[(addr >> 12) & 0xfff].Offset + (addr & 0xfff)) & 0x1ffff];
    }

    public void WriteWram(int addr, int value)
    {
        _wram[(CpuMap.Handlers[(addr >> 12) & 0xfff].Offset + (addr & 0xfff)) & 0x1ffff] = (byte)value;
    }

    public byte[] GetWram() => _wram;
    public int ReadVram(int addr) => Snes.Ppu.ReadVram(addr);
    public int ReadSram(int addr)
    {
        if (Snes.Mapper.Sram.Length > 0)
            return Snes.Mapper.Sram[addr & (Snes.Mapper.Sram.Length - 1)];

        return 0;
    }

    public void Reset()
    {
        RamAddr = 0;
        RamType = RamType.None;
        _wram.AsSpan().Clear();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ReadByte(int addr)
    {
        addr &= 0xffffff;
        int bank = addr >> 16;
        int offset = addr & 0xffff;

        if ((bank & 0x40) == 0 && offset < 0x2000)
        {
#if !DECKRELEASE && !DECKRELEASEAOT
            if (Snes.Debug) RamType = RamType.Wram;
#endif
            return _wram[offset];
        }

        if ((bank & 0xfe) == 0x7e)
        {
#if !DECKRELEASE && !DECKRELEASEAOT
            if (Snes.Debug) RamType = RamType.Wram;
#endif
            return _wram[(bank & 1) << 16 | offset];
        }

        ref readonly var h = ref CpuMap.Handlers[addr >> 12];
#if !DECKRELEASE && !DECKRELEASEAOT
        if (Snes.Debug) RamType = h.Type;
#endif

        return ReadByteSlow(addr, h);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private int ReadByteSlow(int addr, MemoryHandler h)
    {
        switch (h.Kind)
        {
            case Kind.Sram:
                if (Snes.Ppu.IsSa1Enabled)
                    Snes.Ppu.FlushCycles();
                return Snes.Mapper.Sram.Length > 0 ? Snes.Mapper.Sram[(h.Offset + (addr & 0xfff)) & (Snes.Mapper.Sram.Length - 1)] : 0;
            case Kind.Iram:
                Snes.Ppu.FlushCycles();
                return Snes.Sa1.ReadIram(addr);
            case Kind.Ppu:
                Snes.Ppu.FlushCycles();
                return Snes.Ppu.Read(addr);
            case Kind.IoReg:
                Snes.Ppu.FlushCycles();
                return Snes.Ppu.ReadIO(addr);
            case Kind.Sa1Reg:
                Snes.Ppu.FlushCycles();
                return Snes.Ppu.Read(addr);
            case Kind.GsuReg:
                Snes.Ppu.FlushCycles();
                return Snes.Gsu.ReadRegister(addr);
            case Kind.DspReg:
                return Snes.Dsp.Read(addr);
            case Kind.Rom:
                int romAddr = h.Offset + (addr & 0xfff);
                return Snes.Mapper.Rom[romAddr & h.Mask];
            case Kind.CheatRom:
                byte value = Snes.Mapper.Rom[h.Offset + (addr & 0xfff) & h.Mask];
                return Snes.ApplyGameGenieCheats(addr, value);
            default:
                return (byte)Snes.Cpu.OpenBus;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteByte(int addr, int value)
    {
        addr &= 0xffffff;
        int bank = addr >> 16;
        int offset = addr & 0xffff;

        if ((bank & 0x40) == 0 && offset < 0x2000)
        {

#if !DECKRELEASE && !DECKRELEASEAOT
            if (Snes.Debug) RamType = RamType.Wram;
#endif
            _wram[offset] = (byte)value;
            return;
        }

        if ((bank & 0xfe) == 0x7e)
        {
#if !DECKRELEASE && !DECKRELEASEAOT
            if (Snes.Debug) RamType = RamType.Wram;
#endif
            _wram[(bank & 1) << 16 | offset] = (byte)value;
            return;
        }

        ref readonly var h = ref CpuMap.Handlers[addr >> 12];
#if !DECKRELEASE && !DECKRELEASEAOT
        if (Snes.Debug) RamType = h.Type;
#endif

        WriteByteSlow(addr, value, h);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void WriteByteSlow(int addr, int value, MemoryHandler h)
    {
        switch (h.Kind)
        {
            case Kind.Sram:
                if (Snes.Mapper.Sram.Length > 0)
                {
                    Snes.Mapper.Sram[(h.Offset + (addr & 0xfff)) & (Snes.Mapper.Sram.Length - 1)] = (byte)value;
                    Snes.Mapper.SaveSram();
                }
                return;
            case Kind.Iram:
                Snes.Sa1.WriteIram(addr, value);
                return;
            case Kind.Ppu:
                Snes.Ppu.FlushCycles();
                Snes.Ppu.Write(addr, value);
                return;
            case Kind.IoReg:
                Snes.Ppu.FlushCycles();
                Snes.Ppu.WriteIO(addr, value);
                return;
            case Kind.Sa1Reg:
                Snes.Ppu.FlushCycles();
                Snes.Ppu.Write(addr, value);
                return;
            case Kind.GsuReg:
                Snes.Ppu.FlushCycles();
                Snes.Ppu.Write(addr, value);
                break;
            case Kind.DspReg:
                Snes.Dsp.Write(addr, value);
                return;
        }
    }

    public int ReadDma()
    {
        int value = _wram[RamAddr];
        RamAddr = (RamAddr + 1) & 0x1ffff;
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteDma(int value)
    {
        _wram[RamAddr] = (byte)value;
#if !DECKRELEASE && !DECKRELEASEAOT
        if (Snes.Debug)
            Snes.Debugger.Watchpoint(RamAddr, value, CpuType.Snes, true);
#endif
        RamAddr = (RamAddr + 1) & 0x1ffff;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetRamType(int addr, int value, RamType type)
    {
        RamType = type;
        Snes.Debugger.Watchpoint(addr, value, CpuType.Snes, true);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void UpdateWramAddress(int addr, int value)
    {
        value &= 0xff;

        switch (addr)
        {
            case 0x2181:
                RamAddr = (RamAddr & 0xffff00) | value;
                break;
            case 0x2182:
                RamAddr = (RamAddr & 0xff00ff) | (value << 8);
                break;
            case 0x2183:
                RamAddr = (RamAddr & 0x00ffff) | ((value & 1) << 16);
                break;
        }
    }

    public int ReadWord(int addr)
    {
        int low = ReadByte(addr);
        int high = ReadByte(addr + 1);
        return low | high << 8;
    }

    public void WriteWord(int addr, int value)
    {
        WriteByte(addr, (byte)value);
        WriteByte(addr + 1, (byte)(value >> 8));
    }

    public int ReadLong(int addr)
    {
        int low = ReadByte(addr);
        int mid = ReadByte(addr + 1);
        int high = ReadByte(addr + 2);
        return low | mid << 8 | high << 16;
    }

    public void WriteLong(int addr, int value)
    {
        WriteByte(addr, (byte)value);
        WriteByte(addr + 1, (byte)(value >> 8));
        WriteByte(addr + 2, (byte)(value >> 16));
    }

    public void Load(BinaryReader br)
    {
        _wram = ReadArray<byte>(br, _wram.Length);
        RamAddr = br.ReadInt32();
    }

    public void Save(BinaryWriter bw)
    {
        bw.Write(_wram);
        bw.Write(RamAddr);
    }

    public RegisterInfo GetRegisters() => new("2181-3", "Wram Address", $"{RamAddr:X6}");
}
