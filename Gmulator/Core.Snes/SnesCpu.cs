using Gmulator.Interfaces;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Gmulator.Core.Snes;

public partial class SnesCpu : ISaveState, ICpu
{
    #region State
    protected ushort _pc, _sp, _ra, _rx, _ry, _dpr;
    protected byte _ps, _dbr, _pbr;
    protected bool _emulationMode;
    public bool FastMem { get; set; }

    private byte[] _activeSpeedTable;

    protected bool NmiEnabled;
    public bool IrqEnabled;
    public bool IrqActive { get; set; }

    private ulong cycles;
    #endregion

    public ushort A { set => _ra = (ushort)(value & 0xff); }
    public ushort X => _rx;
    public ushort Y => _ry;
    public bool EmulationMode => _emulationMode;
    public byte DataBank => _dbr;
    public ushort DirectPageReg => _dpr;
    public ulong Cycles { get => cycles; set => cycles = value; }
    public bool XMem => (_ps & FX) != 0;
    public bool MMem => (_ps & FM) != 0;
    public int FlagC => _ps & FC;
    public bool I => (_ps & FI) != 0;
    public int PBPC => _pbr << 16 | _pc;
    private int Pbr16 => _pbr << 16;
    private int Dbr16 => _dbr << 16;
    public Action Tick { get; set; }

    public int OpenBus { get; set; }
    public int StepOverAddr { get; set; }

    private Snes Snes;
    private SnesPpu Ppu;
    private SnesMapper Mapper;

    public bool Sa1Wait;
    private IMmu Mmu;

    public int TestAddr { get; private set; }

    public readonly int[] AddrModeLut;

    private static readonly byte[] _fastRomSpeedTable = new byte[0x10000];
    private static readonly byte[] _slowRomSpeedTable = new byte[0x10000];

    public readonly struct OpcodeEntry(int mode)
    {
        public readonly byte Mode = (byte)mode;
        public readonly bool HasMemAddr = mode is not (
                Accumulator or ProgramCounterRelative or StackInterrupt or
                ProgramCounterRelativeLong or Implied or BlockMove or
                StackPush or StackPull or StackRTI or
                StackRTL or StackRTS or NoMode
        );
    }

    internal static readonly OpcodeEntry[] ExecLut = new OpcodeEntry[256];

    private void InitExecLut()
    {
        for (int i = 0; i < 256; i++)
            ExecLut[i] = new OpcodeEntry(Disasm[i].Mode);
    }

    public SnesCpu()
    {
        CreateOpcodes();
        InitExecLut();
        GenerateOpcodeTable();

        AddrModeLut = new int[256];
        for (int i = 0; i < 256; i++)
            AddrModeLut[i] = Disasm[i].Mode;

        for (int i = 0; i < 0x10000; i++)
        {
            int bank = i >> 8;
            int offset = (i & 0xff) << 8;

            byte slow;
            byte fast;

            if ((bank & 0x7f) < 0x40 && offset < 0x8000)
            {
                if (offset < 0x2000)
                    slow = 8;
                else if (offset < 0x4000)
                    slow = 6;
                else if (offset < 0x4200)
                    slow = 12;
                else if (offset < 0x6000)
                    slow = 6;
                else
                    slow = 8;

                fast = slow;
            }
            else if (bank == 0x7e || bank == 0x7f)
            {
                slow = fast = 8;
            }
            else
            {
                slow = 8;
                fast = (byte)(bank >= 0x80 ? 6 : 8);
            }

            _slowRomSpeedTable[i] = slow;
            _fastRomSpeedTable[i] = fast;
        }
        _activeSpeedTable = _slowRomSpeedTable;
    }

    public bool StepEnd(DebugState debugState)
    {
        var pc = PBPC;
        if (StepOverAddr == pc)
        {
            StepOverAddr = -1;
            return true;
        }

        if (debugState == DebugState.StepMain)
        {
            Step();
            return true;
        }
        else if (debugState == DebugState.StepSa1)
        {
            //if (Snes.Sa1?.Cpu.DebugStep() == true)
            //    StepOneCycle();
            return true;
        }
        else if (debugState == DebugState.StepGsu)
        {
            Step();
            //Snes.Gsu.Step();
            return true;
        }
        return false;
    }

    public void SetSnes(Snes snes)
    {
        Snes = snes;
        Mmu = Snes.Mmu;
        Ppu = snes.Ppu;
        Mapper = snes.Mapper;
    }

    public void SetSa1(Snes snes)
    {
        Snes = snes;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public virtual void Idle()
    {
        Ppu.AddCycles(6);
        cycles++;
    }

    public virtual byte Read(int addr)
    {
        Ppu.AddCycles(_activeSpeedTable[(addr >> 8) & 0xffff]);
        if (Snes.DmaEnabled)
            Snes.Dma.HandleDma();
        cycles++;
        byte value = (byte)Mmu.ReadByte(addr);
        value = Snes.ApplyGameGenieCheats(addr, value);

#if !DECKRELEASE && !DECKRELEASEAOT
        if (Snes.Debug)
            Snes.Debugger.Watchpoint(addr, value, CpuType.Snes, false);
#endif

        OpenBus = value;
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte ReadOpcode()
    {
        int pc = _pbr << 16 | _pc;
        _pc++;
        Ppu.AddCycles(_activeSpeedTable[(pc >> 8) & 0xffff]);
        if (Snes.DmaEnabled)
            Snes.Dma.HandleDma();
        cycles++;
        byte value = (byte)Mmu.ReadByte(pc);
        OpenBus = value;
        return value;
    }

    public virtual void Write(int addr, byte value)
    {
        Ppu.AddCycles(_activeSpeedTable[(addr >> 8) & 0xffff]);
        if (Snes.DmaEnabled)
            Snes.Dma.HandleDma();
        cycles++;
        Mmu.WriteByte(addr, value);

#if !DECKRELEASE && !DECKRELEASEAOT
        if (Snes.Debug)
            Snes.Debugger.Watchpoint(addr, value, CpuType.Snes, true);
#endif
    }

    public void SetFastMem(int value)
    {
        bool enabled = (value & 1) != 0;
        FastMem = enabled;
        _activeSpeedTable = enabled ? _fastRomSpeedTable : _slowRomSpeedTable;
    }

    public ushort ReadWord(int addr)
    {
        int low = Read(addr);
        int high = Read(addr + 1);
        return (ushort)(((high << 8) | low) & 0xffff);
    }

    private int ReadLong(int addr)
    {
        int low = Read(addr);
        int mid = Read(addr + 1);
        int high = Read(addr + 2);
        return (high << 16 | mid << 8 | low) & 0xffffff;
    }

    private void WriteWord(int addr, int value)
    {
        Write(addr, (byte)value);
        Write(addr + 1, (byte)(value >> 8));
    }

    private byte GetGet8bitImm(int addr, int op)
    {
        return (byte)(Disasm[op].Immediate ? addr & 0xff : Read(addr));
    }

    private ushort GetGet16bitImm(int addr, int op)
    {
        return (ushort)(Disasm[op].Immediate ? addr & 0xffff : ReadWord(addr));
    }

    private void WrapStackPointer()
    {
        if (_emulationMode)
            _sp = (ushort)(0x100 | (_sp & 0xff));
    }

    private void SetSp(int addr, bool isEmulation)
    {
        if (isEmulation && _emulationMode)
            _sp = (ushort)(0x100 | (addr & 0xff));
        else
            _sp = (ushort)addr;
    }

    public void SetNmi() => NmiEnabled = true;

    public void SetIrq()
    {
        IrqEnabled = true;
        IrqActive = true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public unsafe void Step()
    {
        if (NmiEnabled)
        {
            Nmi();
            NmiEnabled = false;
            return;
        }

        if (!I && IrqEnabled)
        {
            Irq();
            IrqEnabled = false;
            return;
        }

#if DEBUG
        GetTestAddr();
#endif

        byte op = ReadOpcode();
        ref readonly OpcodeEntry entry = ref ExecLut[op];
        int addr = entry.HasMemAddr ? GetAddressMode(entry.Mode) : 0;
        _opcodeTable[op](this, addr, op);
    }

    public void Reset(bool isSa1 = false)
    {
        if (!isSa1)
        {
            _sp = 0x0200;
            Read(0);
            Idle();
            Read(0x100 | _sp--);
            Read(0x100 | _sp--);
            _pc = (ushort)(Read(RESETe) | Read(RESETe + 1) << 8);
        }
        else
        {
            _pc = 0;
            _sp = 0x1ff;
        }

        _ra = _rx = _ry = 0;
        _ps = 0x34;
        _dbr = 0x00;
        _pbr = 0x00;
        _dpr = 0x0000;
        _emulationMode = true;
        FastMem = false;
        NmiEnabled = false;
        IrqEnabled = false;
        Cycles = 0;
        StepOverAddr = -1;
    }

    private void SetFlagC(bool flag)
    {
        if (flag) _ps |= FC;
        else _ps &= unchecked((byte)~FC);
    }

    private void SetFlagZ(int v, bool isbyte)
    {
        if (isbyte)
        {
            if ((v & 0xff) == 0) _ps |= FZ;
            else _ps &= unchecked((byte)~FZ);
        }
        else
        {
            if ((v & 0xffff) == 0) _ps |= FZ;
            else _ps &= unchecked((byte)~FZ);
        }
    }

    private void SetFlagZN(int v, bool isbyte)
    {
        if (isbyte)
        {
            if ((v & 0xff) == 0) _ps |= FZ;
            else _ps &= unchecked((byte)~FZ);
            if ((v & FN) != 0) _ps |= FN;
            else _ps &= unchecked((byte)~FN);
        }
        else
        {
            if ((v & 0xffff) == 0) _ps |= FZ;
            else _ps &= unchecked((byte)~FZ);
            if ((v & FN << 8) != 0) _ps |= FN;
            else _ps &= unchecked((byte)~FN);
        }
    }

    private void SetFlagV(bool flag)
    {
        if (flag) _ps |= FV;
        else _ps &= unchecked((byte)~FV);
    }

    void GetTestAddr()
    {
        if (_pc == 0x8000 || _pc == 0x8266)
        {
            var a = (Read(_sp + 1) | Read(_sp + 2) << 8) - 2;
            if (a > 0)
                TestAddr = _pbr << 16 | a;
        }
    }

    public List<RegisterInfo> GetFlags()
    {
        return
        [
            new("","C",$"{(_ps & FC) != 0}"),
            new("","Z",$"{(_ps & FZ) != 0}"),
            new("","I",$"{(_ps & FI) != 0}"),
            new("-","D",$"{(_ps & FD) != 0}"),
            new("","X",$"{(_ps & FX) != 0}"),
            new("","M",$"{(_ps & FM) != 0}"),
            new("","V",$"{(_ps & FV) != 0}"),
            new("","N",$"{(_ps & FN) != 0}"),
            new("","E",$"{_emulationMode}"),
        ];
    }

    public List<RegisterInfo> GetRegisters() =>
    [
        new("","A",$"{_ra:X4}"),
        new("","X",$"{_rx:X4}"),
        new("","Y",$"{_ry:X4}"),
        new("","S",$"{_sp:X4}"),
        new("-","D",$"{_dpr:X4}"),
        new("","DB",$"{_dbr:X2}"),
        new("","PB",$"{_pbr:X2}"),
        new("","P",$"{_ps:X2}"),
    ];

    public int GetReg(string reg) => reg.ToLowerInvariant() switch
    {
        "a" => _ra,
        "x" => _rx,
        "y" => _ry,
        "p" => _ps,
        "pc" => PBPC,
        _ => 0,
    };

    public void SetReg(string reg, int v)
    {
        switch (reg.ToLowerInvariant())
        {
            case "a":
                if (v < 256)
                    _ra = (ushort)(_ra & 0xff00 | v);
                else
                    _ra = (ushort)v;
                break;
            case "x":
                if (v < 256)
                    _rx = (ushort)(_rx & 0xff00 | v);
                else
                    _rx = (ushort)v;
                break;
            case "y":
                if (v < 256)
                    _ry = (ushort)(_ry & 0xff00 | v);
                else
                    _ry = (ushort)v;
                break;
            case "p":
                _ps = (byte)v;
                break;
            case "pc":
                _pc = (ushort)v;
                if (v > 0xffff)
                    _pbr = (byte)(v >> 16);
                break;
        }
    }

    public void Save(BinaryWriter bw)
    {
        bw.Write(_pc); bw.Write(_sp);
        bw.Write(_ra); bw.Write(_rx);
        bw.Write(_ry); bw.Write(_dpr);
        bw.Write(_ps); bw.Write(_dbr);
        bw.Write(_pbr); bw.Write(_emulationMode);
        bw.Write(FastMem); bw.Write(NmiEnabled);
        bw.Write(IrqEnabled); bw.Write(IrqActive);
        bw.Write(cycles);
    }

    public void Load(BinaryReader br)
    {
        _pc = br.ReadUInt16(); _sp = br.ReadUInt16();
        _ra = br.ReadUInt16(); _rx = br.ReadUInt16();
        _ry = br.ReadUInt16(); _dpr = br.ReadUInt16();
        _ps = br.ReadByte(); _dbr = br.ReadByte();
        _pbr = br.ReadByte(); _emulationMode = br.ReadBoolean();
        FastMem = br.ReadBoolean(); NmiEnabled = br.ReadBoolean();
        IrqEnabled = br.ReadBoolean(); IrqActive = br.ReadBoolean();
        cycles = br.ReadUInt64();
    }

    public const int FC = 1 << 0;
    public const int FZ = 1 << 1;
    public const int FI = 1 << 2;
    public const int FD = 1 << 3;
    public const int FX = 1 << 4;
    public const int FM = 1 << 5;
    public const int FV = 1 << 6;
    private const int FN = 1 << 7;
    public const int COPn = 0xFFE4;
    public const int BRKn = 0xFFE6;
    public const int IRQn = 0xFFEE;
    public const int NMIn = 0xFFEA;
    public const int COPe = 0xFFF4;
    public const int RESETe = 0xFFFC;
    public const int BRKe = 0xFFFE;
}

