using Gmulator.Core.Snes.Spc;
using Gmulator.Interfaces;
using System.Runtime.CompilerServices;

namespace Gmulator.Core.Snes;

public sealed class SnesApu : ISaveState, IApu
{
    public Timer[] Timers = new Timer[3];
    public ulong Cycles { get; private set; }
    private byte[] SpcIO;
    private byte[] CpuIO;
    private int[] TimerOut;
    public byte[] Ram { get => _ram; private set => _ram = value; }
    public bool WriteEnabled;
    private bool ReadEnabled;
    private bool IplEnabled;
    private int DspAddr;
    private byte[] _ram;
    private int _dspCycles = 32;

    public byte[] GetRam() => _ram;

    private const double apuCyclesPerMaster = 32040 * 32 / (1364 * 262 * 60.0);
    private const ulong ApuStepFixed = 879507596682829840UL;

    private Snes Snes;
    private SnesSpc Spc;
    private SnesDsp Dsp;
    private SnesPpu Ppu;
    private SnesSpcLogger Logger;

    private List<Breakpoint> Breakpoints;
    private Action<int, int, CpuType, bool> AccessCheckSpc;

    public SnesApu()
    {
        Ram = new byte[0x10000];
        TimerOut = new int[3];
        SpcIO = new byte[6];
        CpuIO = new byte[4];
    }

    public void SetSnes(Snes snes)
    {
        Snes = snes;
        Ppu = snes.Ppu;
        Spc = snes.Spc;
        Dsp = snes.Dsp;
        Logger = snes.SpcLogger;
        Breakpoints = snes.Breakpoints;
        if (snes.DebugWindow != null)
        {
            AccessCheckSpc = snes.Debugger.Watchpoint;
        }
    }

    public ulong GetMasterCycles()
    {
        if (Cycles == 0)
            return 0;

        return (ulong)((((UInt128)Cycles << 64) + (ApuStepFixed - 1)) / ApuStepFixed);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Step(ulong mastercycles)
    {
        SnesSpc spc = Spc;
        var syncto = Math.BigMul(mastercycles, ApuStepFixed, out _);
        if (Cycles >= syncto)
            return;

        while (Cycles < syncto)
        {
#if !DECKRELEASE && !DECKRELEASEAOT
            if (Snes.Debug)
            {
                DebugState state = Snes.DbgState;
                if (Logger.Logging)
                    Logger.Log();

                if (!Snes.Run && Breakpoints.Count > 0 && state == DebugState.Running)
                {
                    Snes.Debugger.Execute(Spc.PC, CpuType.Spc);
                    state = Snes.DbgState;
                }

                if (state == DebugState.Break || state == DebugState.StepSpc)
                    return;
            }
#endif
            spc.StepBatch(syncto);
            Snes.Run = false;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Cycle()
    {
        TickTimers();
        Cycles++;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void TickTimers()
    {
        // handle timers
        if (Timers[0].Cycles == 0)
        {
            Timers[0].Cycles = 128;
            if (Timers[0].Enabled && ++Timers[0].Divider == Timers[0].Target)
            {
                Timers[0].Divider = 0;
                Timers[0].Counter = (byte)((Timers[0].Counter + 1) & 0x0f);
            }
        }
        else
            Timers[0].Cycles--;

        if (Timers[1].Cycles == 0)
        {
            Timers[1].Cycles = 128;
            if (Timers[1].Enabled && ++Timers[1].Divider == Timers[1].Target)
            {
                Timers[1].Divider = 0;
                Timers[1].Counter = (byte)((Timers[1].Counter + 1) & 0x0f);
            }
        }
        else
            Timers[1].Cycles--;

        if (Timers[2].Cycles == 0)
        {
            Timers[2].Cycles = 16;
            if (Timers[2].Enabled && ++Timers[2].Divider == Timers[2].Target)
            {
                Timers[2].Divider = 0;
                Timers[2].Counter = (byte)((Timers[2].Counter + 1) & 0x0f);
            }
        }
        else
            Timers[2].Cycles--;

        if (--_dspCycles == 0)
        {
            _dspCycles = 32;
            Dsp.Cycle();
        }
    }

    public void Idle() => Cycle();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte Read(int addr)
    {
        addr &= 0xffff;
        Cycle();
#if DEBUG || RELEASE
        if (Snes.Debug)
            AccessCheckSpc(addr, -1, CpuType.Spc, false);
#endif

        if ((uint)(addr - 0xf0) >= 0x10 && addr < 0xffc0)
            return _ram[addr];

        return ReadSlow(addr);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte ReadSlow(int addr)
    {
        switch (addr)
        {
            case 0xf0 or 0xf1 or 0xfa or 0xfb or 0xfc:
                return 0x00;
            case 0xf2: return (byte)DspAddr;
            case 0xf3: return Dsp.Read(DspAddr & 0x7f);
            case >= 0xf4 and <= 0xf7:
                return CpuIO[(byte)addr - 0xf4];
            case >= 0xfd and <= 0xff:
                var v = Timers[addr - 0xfd].Counter;
                Timers[addr - 0xfd].Counter = 0;
                return v;
            case >= 0xffc0:
                if (IplEnabled)
                    return IplBootrom[addr & 0x3f];
                break;
        }
        return _ram[addr];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write(int addr, int value)
    {
        addr &= 0xffff;

        if ((uint)(addr - 0xf0) >= 0x10)
        {
            _ram[addr] = (byte)value;
            return;
        }

        WriteSlow(addr, (byte)value);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteSlow(int addr, byte value, bool debug = false)
    {

#if DEBUG || RELEASE
        if (Snes.Debug)
            AccessCheckSpc(addr, value, CpuType.Spc, true);
#endif

        switch (addr)
        {
            case 0xf0:
                return;
            case 0xf1:
                for (int i = 0; i < Timers.Length; i++)
                {
                    bool b = (value & (1 << i)) != 0;
                    if (!Timers[i].Enabled && b)
                    {
                        Timers[i].Divider = 0;
                        Timers[i].Counter = 0;
                    }
                    Timers[i].Enabled = b;
                }

                if ((value & 0x10) != 0)
                {
                    CpuIO[0] = 0;
                    CpuIO[1] = 0;
                }

                if ((value & 0x20) != 0)
                {
                    CpuIO[2] = 0;
                    CpuIO[3] = 0;
                }
                IplEnabled = (value & 0x80) != 0;
                return;
            case 0xf2:
                DspAddr = value;
                return;
            case 0xf3:
                if (DspAddr < 0x80)
                    Dsp.Write(DspAddr, value);
                return;
            case >= 0xf4 and <= 0xf7:
                SpcIO[addr - 0xf4] = value;
                return;
            case >= 0xfa and <= 0xfc:
                Timers[(addr - 0xfa) & 3].Target = value;
                return;
            case >= 0xfd and <= 0xff:
                return;
        }

        _ram[addr] = value;
    }

    public int ReadDebug(int addr)
    {
        if (addr >= 0xffc0)
            return IplBootrom[addr & 0x3f];
        return _ram[addr & 0xffff];
    }

    public int ReadFromSpu(int a)
    {
        Step(Ppu.Cycles);
        return SpcIO[a & 3];
    }

    public void WriteToSpu(int a, int v)
    {
        Step(Ppu.Cycles);
        CpuIO[a & 3] = (byte)v;
    }

    public void Reset()
    {
        for (int i = 0; i < Timers.Length; i++)
            Timers[i] = new();

        WriteEnabled = true;
        IplEnabled = true;
        Cycles = 0;
        Array.Fill<byte>(Ram, 0);
        Array.Fill<byte>(SpcIO, 0);
        Array.Fill<byte>(CpuIO, 0);
    }

    public record Timer
    {
        public byte Cycles;
        public byte Divider;
        public byte Target;
        public byte Counter;
        public bool Enabled;
    }

    public byte[] IplBootrom { get; private set; } =
    [
        0xcd,0xef,0xbd,0xe8,0x00,0xc6,0x1d,0xd0,
        0xfc,0x8f,0xaa,0xf4,0x8f,0xbb,0xf5,0x78,
        0xcc,0xf4,0xd0,0xfb,0x2f,0x19,0xeb,0xf4,
        0xd0,0xfc,0x7e,0xf4,0xd0,0x0b,0xe4,0xf5,
        0xcb,0xf4,0xd7,0x00,0xfc,0xd0,0xf3,0xab,
        0x01,0x10,0xef,0x7e,0xf4,0x10,0xeb,0xba,
        0xf6,0xda,0x00,0xba,0xf4,0xc4,0xf4,0xdd,
        0x5d,0xd0,0xdb,0x1f,0x00,0x00,0xc0,0xff,
    ];

    public List<RegisterInfo> GetState() =>
    [
        new("Port0","Cpu",$"{SpcIO[0]:X2}"),
        new("Port0","Spc",$"{CpuIO[0]:X2}"),
        new("Port1","Cpu",$"{SpcIO[1]:X2}"),
        new("Port1","Spc",$"{CpuIO[1]:X2}"),
        new("Port2","Cpu",$"{SpcIO[2]:X2}"),
        new("Port2","Spc",$"{CpuIO[2]:X2}"),
        new("Port3","Cpu",$"{SpcIO[3]:X2}"),
        new("Port3","Spc",$"{CpuIO[3]:X2}"),
    ];

    public void Save(BinaryWriter bw)
    {
        bw.Write(Cycles); WriteArray(bw, SpcIO);
        WriteArray(bw, CpuIO); WriteArray(bw, TimerOut);
        WriteArray(bw, Ram); bw.Write(WriteEnabled);
        bw.Write(ReadEnabled); bw.Write(IplEnabled);

        for (int i = 0; i < Timers.Length; i++)
        {
            var t = Timers[i];
            bw.Write(t.Cycles); bw.Write(t.Divider);
            bw.Write(t.Target); bw.Write(t.Counter);
            bw.Write(t.Enabled);
        }
    }

    public void Load(BinaryReader br)
    {
        Cycles = br.ReadUInt64(); SpcIO = ReadArray<byte>(br, SpcIO.Length);
        CpuIO = ReadArray<byte>(br, CpuIO.Length); TimerOut = ReadArray<int>(br, TimerOut.Length);
        Ram = ReadArray<byte>(br, Ram.Length); WriteEnabled = br.ReadBoolean();
        ReadEnabled = br.ReadBoolean(); IplEnabled = br.ReadBoolean();

        for (int i = 0; i < Timers.Length; i++)
        {
            var t = Timers[i];
            t.Cycles = br.ReadByte(); t.Divider = br.ReadByte();
            t.Target = br.ReadByte(); t.Counter = br.ReadByte();
            t.Enabled = br.ReadBoolean();
        }
    }
}