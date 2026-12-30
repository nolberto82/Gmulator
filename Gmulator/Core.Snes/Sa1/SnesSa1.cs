using Gmulator.Interfaces;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using static Gmulator.Interfaces.IMmu;
using static Gmulator.Shared.MemoryMap;
using Debugger = Gmulator.Shared.Debugger;

namespace Gmulator.Core.Snes.Sa1;

public sealed partial class SnesSa1(Snes snes) : SnesCpu, ICpu
{
    public Snes Snes { get; } = snes;
    public SnesSa1Mmu Mmu = new(snes);

    #region State
    private int _resetVector;
    private int _nmiVector;
    private int _irqVector;
    private int _snesMessage;
    private int _sa1Message;
    private bool _snesCharConvIrqEnabled;
    private bool _snesCharConvIrqFlag;
    public int[] _mmcBanks = new int[4];
    private bool _sa1IrqEnabled;
    private bool _sa1NmiEnabled;
    private bool _nmiVectorSelect;
    private bool _irqVectorSelect;

    private bool _irqEnabled;
    private bool _irqRequest;
    public bool _sa1IrqRequest;
    public bool _sa1Reset;
    public bool _sa1NmiRequest;
    private bool _charDmaActive;

    private int _bwCpuBank;
    private int _bwSa1Bank;
    private int _bwRamRegionProtect;
    private int _cpuIramProtect;
    private int _mathControl;
    private int _multiplicand;
    private int _multiplier;
    private int _mathResult;

    private bool _dmaControl;
    private int _dmaPriority;
    private bool _dmaMode;
    private int _dmaConvType;
    private int _dmaDstDevice;
    private int _dmaSrcDevice;
    private bool _dmaCharConv;

    private int _dmaSrcStartAddr;
    private int _dmaDstStartAddr;
    private int _dmaTerminalCounter;
    #endregion

    public int GetResetVector() => _resetVector;
    public int GetSnesIrqVector() => !_irqVectorSelect ? ReadWord(IRQn) : _irqVector;
    public int GetSnesNmiVector() => !_nmiVectorSelect ? ReadWord(NMIn) : _nmiVector;
    public int GetSa1IrqVector() => _irqVector;
    public int GetSa1NmiVector() => _nmiVector;

    ICpu Cpu => this;
    public IPpu Ppu => Snes.Ppu;
    public DebugState DbgState { get; set; }
    public bool Run { get; set; }
    public Debugger Debugger { get; set; }

    public int BwCpuBank => _bwCpuBank;
    public int BwSa1Bank => _bwSa1Bank;

    public MemoryMap Sa1Map = new(0x1000);
    public List<Breakpoint> Breakpoints { get; set; }
    public string GameName => Snes.GameName;

    private int _lastLoopPc = -1;
    private bool _wroteSinceBranch;

    private byte[] _rom;

    private void SetMemoryMap()
    {
        var Mapper = Snes.Mapper;
        var CpuMap = Snes.CpuMap;

        Sa1Map.Iram(0x00, 0x3f, 0x0000, 0x07ff);
        Sa1Map.Iram(0x80, 0xbf, 0x0000, 0x07ff);
        Sa1Map.Iram(0x00, 0x3f, 0x3000, 0x37ff);
        Sa1Map.Iram(0x80, 0xbf, 0x3000, 0x37ff);

        Sa1Map.Register(0x00, 0x3f, 0x2000, 0x2fff, Kind.Sa1Reg);
        Sa1Map.Register(0x80, 0xbf, 0x2000, 0x2fff, Kind.Sa1Reg);
        CpuMap.Register(0x00, 0x3f, 0x2000, 0x2fff, Kind.Sa1Reg);
        CpuMap.Register(0x80, 0xbf, 0x2000, 0x2fff, Kind.Sa1Reg);

        Sa1Map.Sram(0x40, 0x4f, 0x0000, 0xffff);
        CpuMap.Sram(0x40, 0x4f, 0x0000, 0xffff);

        CpuMap.Iram(0x00, 0x3f, 0x3000, 0x37ff);
        CpuMap.Iram(0x80, 0xbf, 0x3000, 0x37ff);

        UpdateMmcBanks();
        UpdateRamBanks();

        _rom = Mapper.Rom;
        Mmu.SetMemoryMap(Sa1Map, _mmcBanks);
    }

    internal void StepSingle()
    {
        if (_sa1Wait || _sa1Reset)
        {
            Cycles++;
            return;
        }

        if (_sa1NmiRequest && _sa1NmiEnabled)
        {
            _sa1NmiRequest = false;
            Nmi();
            return;
        }

        if (!I & _sa1IrqRequest && _sa1IrqEnabled)
        {
            Irq();
            return;
        }

        ExecuteOpcode();
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public void Step(ulong mastercycles)
    {
        ulong syncto = mastercycles >> 1;

        if (_sa1Wait || _sa1Reset)
        {
            Cycles = syncto;
            return;
        }

#if !DECKRELEASE && !DECKRELEASEAOT
        if (Snes.Debug && Snes.Breakpoints.Count > 0 || Snes.Logger.LogSa1)
        {
            StepDebug(syncto);
            return;
        }
#endif

        _lastLoopPc = -1;
        while (Cycles < syncto)
        {
                int prevPC = PBPC;
                ExecuteOpcode();
                int curPC = PBPC;

                if (curPC == _lastLoopPc && !_wroteSinceBranch)
                {
                    Cycles = syncto;
                    return;
                }

                if (curPC < prevPC)
                {
                    _lastLoopPc = curPC;
                    _wroteSinceBranch = false;
                }
            }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ExecuteOpcode()
    {
        byte op = ReadOpcode();
        ref readonly OpcodeEntry entry = ref ExecLut[op];
        int addr = entry.HasMemAddr ? GetAddressMode(entry.Mode) : 0;
        _opcodeTable[op](this, addr, op);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new byte ReadOpcode()
    {
        Cycles++;
        byte value = Mmu.ReadByte(PBPC);
        _pc++;
        return value;
    }

    public void StepDebug(ulong syncto)
    {
        bool isDebug = Snes.Debug && Snes.Breakpoints.Count > 0;
        bool isLogging = Snes.Logger.LogSa1;
        if (isDebug || isLogging)
        {
            while (Cycles < syncto)
            {
                if (!Run)
                {
                    Snes.Debugger.Execute(PBPC, CpuType.Sa1);

                    if (Snes.DbgState == DebugState.Break)
                    {
                        DbgState = DebugState.Break;
                        Run = false;
                        return;
                    }
                }

                if (isLogging)
                    Snes.Logger.LogSaOne();

                ExecuteOpcode();
            }
            return;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override byte Read(int addr)
    {
        Cycles++;
        return Mmu.ReadByte(addr);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override void Write(int addr, byte v)
    {
        _wroteSinceBranch = true;
        Cycles++;
        Mmu.WriteByte(addr, v);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override void Idle()
    {
        Cycles++;
    }

    public int ReadIram(int addr) => Mmu.ReadIram(addr);

    public void WriteIram(int addr, int value) => Mmu.WriteIram(addr, value);

    private void CheckInterrupts()
    {
        if (_sa1NmiRequest && _sa1NmiEnabled)
        {
            _sa1NmiRequest = false;
            Nmi();
            return;
        }

        if (!I & _sa1IrqRequest && _sa1IrqEnabled)
        {
            Irq();
            return;
        }

        if (_irqEnabled && _irqRequest || _snesCharConvIrqFlag && _snesCharConvIrqEnabled)
            Snes.Cpu.SetIrq();
    }

    public byte ReadByteDebug(int addr)
    {
        return Mmu.ReadByte(addr);
    }

    public int ReadWordDebug(int a) => (ushort)(ReadByteDebug(a) | ReadByteDebug(a + 1) << 8);
    public int ReadLongDebug(int a) => ReadByteDebug(a) | ReadByteDebug(a + 1) << 8 | ReadByteDebug(a + 2) << 16;

    public int ReadCpuBwRam(int addr)
    {
        int a = (BwCpuBank * 0x2000) | (addr & 0x1fff);
        return Snes.Mapper.ReadBwRam(a);
    }

    public void WriteCpuBwRam(int addr, int value)
    {
        int a = (BwCpuBank * 0x2000) | (addr & 0x1fff);
        Snes.Mapper.WriteBwRam(a, value);
    }

    public int ReadSa1BwRam(int addr)
    {
        Cycles++;
        int a = (BwSa1Bank * 0x2000) | (addr & 0x1fff);
        return Snes.Mapper.ReadBwRam(a);
    }

    public void WriteSa1BwRam(int addr, int value)
    {
        Cycles++;
        int a = (BwSa1Bank * 0x2000) | (addr & 0x1fff);
        Snes.Mapper.WriteBwRam(a, value);
    }

    private void ResetVector()
    {
        _pc = (ushort)_resetVector;
    }

    public override void Irq()
    {
        if (!_emulationMode)
        {
            Push(_pbr);
            Push((byte)(_pc >> 8));
            Push((byte)(_pc & 0xff));
            Push(_ps);
            _ps |= FI;
            Idle();
        }
        else
        {
            Push((byte)(_pc >> 8));
            Push((byte)(_pc & 0xff));
            Push(_ps);
        }
        _pc = (ushort)GetSa1IrqVector();
        _pbr = 0;
    }

    public override void Nmi()
    {
        if (!_emulationMode)
        {
            Push(_pbr);
            Push((byte)(_pc >> 8));
            Push((byte)(_pc & 0xff));
            Push(_ps);
            _ps |= FI;
            Idle();
        }
        else
        {
            Push((byte)(_pc >> 8));
            Push((byte)(_pc & 0xff));
            Push(_ps);
        }
        _pc = (ushort)GetSa1NmiVector();
        _pbr = 0;
    }

    public void Reset()
    {
        WriteSnesRegister(0x2200, 0x20);
        WriteSnesRegister(0x2209, 0x00);
        WriteSnesRegister(0x220a, 0x00);
        Reset(true);
        Mmu.Reset();
        SetMemoryMap();

        _irqVectorSelect = false;
        _nmiVectorSelect = false;
        _multiplicand = 0;
        _multiplier = 0;
        _mathResult = 0;
        _snesCharConvIrqEnabled = false;
        _dmaControl = _dmaMode = _dmaCharConv = false;

        for (int i = 0; i < _mmcBanks.Length; i++)
            _mmcBanks[i] = i;
        SetSa1(Snes);
        Snes.RefreshCheatPages();
    }

    private readonly bool _sa1Wait;

    public void UpdateMmcBanks()
    {
        var cpuMap = Snes.CpuMap;

        for (int i = 0; i < 2; i++)
        {
            var map = i == 0 ? cpuMap : Sa1Map;
            map.Set(0x00, 0x1f, 0x8000, 0xffff, RamType.Rom, Kind.Rom, 0x1000, (_mmcBanks[0] & 0x80) != 0 ? (_mmcBanks[0] & 7) << 20 : 0x000000);
            map.Set(0x20, 0x3f, 0x8000, 0xffff, RamType.Rom, Kind.Rom, 0x1000, (_mmcBanks[1] & 0x80) != 0 ? (_mmcBanks[1] & 7) << 20 : 0x100000);
            map.Set(0x80, 0x9f, 0x8000, 0xffff, RamType.Rom, Kind.Rom, 0x1000, (_mmcBanks[2] & 0x80) != 0 ? (_mmcBanks[2] & 7) << 20 : 0x200000);
            map.Set(0xa0, 0xbf, 0x8000, 0xffff, RamType.Rom, Kind.Rom, 0x1000, (_mmcBanks[3] & 0x80) != 0 ? (_mmcBanks[3] & 7) << 20 : 0x300000);
            map.Set(0xc0, 0xcf, 0x0000, 0xffff, RamType.Rom, Kind.Rom, 0x1000, (_mmcBanks[0] & 7) << 20);
            map.Set(0xd0, 0xdf, 0x0000, 0xffff, RamType.Rom, Kind.Rom, 0x1000, (_mmcBanks[1] & 7) << 20);
            map.Set(0xe0, 0xef, 0x0000, 0xffff, RamType.Rom, Kind.Rom, 0x1000, (_mmcBanks[2] & 7) << 20);
            map.Set(0xf0, 0xff, 0x0000, 0xffff, RamType.Rom, Kind.Rom, 0x1000, (_mmcBanks[3] & 7) << 20);
        }
    }

    public void UpdateRamBanks()
    {
        var cpuMap = Snes.CpuMap;
        cpuMap.Sram(0x00, 0x3f, 0x6000, 0x7fff, _bwCpuBank);
        cpuMap.Sram(0x80, 0xbf, 0x6000, 0x7fff, _bwCpuBank);
        Sa1Map.Sram(0x00, 0x3f, 0x6000, 0x7fff, _bwSa1Bank);
        Sa1Map.Sram(0x80, 0xbf, 0x6000, 0x7fff, _bwSa1Bank);
    }

    public new void Save(BinaryWriter bw)
    {
        bw.Write(_resetVector); bw.Write(_nmiVector); bw.Write(_irqVector); bw.Write(_snesMessage);
        bw.Write(_sa1Message); bw.Write(_snesCharConvIrqEnabled); bw.Write(_snesCharConvIrqFlag); WriteArray(bw, _mmcBanks);
        bw.Write(_sa1IrqEnabled); bw.Write(_sa1NmiEnabled); bw.Write(_nmiVectorSelect); bw.Write(_irqVectorSelect);
        bw.Write(_irqEnabled); bw.Write(_irqRequest); bw.Write(_sa1IrqRequest); bw.Write(Sa1Wait);
        bw.Write(_sa1Reset); bw.Write(_sa1NmiRequest); bw.Write(_charDmaActive); bw.Write(_bwCpuBank);
        bw.Write(_bwSa1Bank); bw.Write(_bwRamRegionProtect); bw.Write(_cpuIramProtect); bw.Write(_mathControl);
        bw.Write(_mathResult); bw.Write(_dmaControl); bw.Write(_dmaPriority); bw.Write(_dmaMode);
        bw.Write(_dmaConvType); bw.Write(_dmaDstDevice); bw.Write(_dmaSrcDevice); bw.Write(_dmaCharConv);
        bw.Write(_dmaSrcStartAddr); bw.Write(_dmaDstStartAddr); bw.Write(_dmaTerminalCounter);
        bw.Write(_pc); bw.Write(_sp); bw.Write(_ra); bw.Write(_rx);
        bw.Write(_ry); bw.Write(_ps); bw.Write(_pbr); bw.Write(_dbr);
        bw.Write(_emulationMode); bw.Write(_dpr); bw.Write(FastMem); bw.Write(NmiEnabled);
        bw.Write(IrqEnabled); bw.Write(Cycles);

    }

    public new void Load(BinaryReader br)
    {
        _resetVector = br.ReadInt32(); _nmiVector = br.ReadInt32(); _irqVector = br.ReadInt32(); _snesMessage = br.ReadInt32();
        _sa1Message = br.ReadInt32(); _snesCharConvIrqEnabled = br.ReadBoolean(); _snesCharConvIrqFlag = br.ReadBoolean(); _mmcBanks = ReadArray<int>(br, _mmcBanks.Length);
        _sa1IrqEnabled = br.ReadBoolean(); _sa1NmiEnabled = br.ReadBoolean(); _nmiVectorSelect = br.ReadBoolean(); _irqVectorSelect = br.ReadBoolean();
        _irqEnabled = br.ReadBoolean(); _irqRequest = br.ReadBoolean(); _sa1IrqRequest = br.ReadBoolean(); Sa1Wait = br.ReadBoolean();
        _sa1Reset = br.ReadBoolean(); _sa1NmiRequest = br.ReadBoolean(); _charDmaActive = br.ReadBoolean(); _bwCpuBank = br.ReadInt32();
        _bwSa1Bank = br.ReadInt32(); _bwRamRegionProtect = br.ReadInt32(); _cpuIramProtect = br.ReadInt32(); _mathControl = br.ReadInt32();
        _mathResult = br.ReadInt32(); _dmaControl = br.ReadBoolean(); _dmaPriority = br.ReadInt32(); _dmaMode = br.ReadBoolean();
        _dmaConvType = br.ReadInt32(); _dmaDstDevice = br.ReadInt32(); _dmaSrcDevice = br.ReadInt32(); _dmaCharConv = br.ReadBoolean();
        _dmaSrcStartAddr = br.ReadInt32(); _dmaDstStartAddr = br.ReadInt32(); _dmaTerminalCounter = br.ReadInt32();
        _pc = br.ReadUInt16(); _sp = br.ReadUInt16(); _ra = br.ReadUInt16(); _rx = br.ReadUInt16();
        _ry = br.ReadUInt16(); _ps = br.ReadByte(); _pbr = br.ReadByte(); _dbr = br.ReadByte();
        _emulationMode = br.ReadBoolean(); _dpr = br.ReadUInt16(); FastMem = br.ReadBoolean(); NmiEnabled = br.ReadBoolean();
        IrqEnabled = br.ReadBoolean(); Cycles = br.ReadUInt64();

        UpdateMmcBanks();
        UpdateRamBanks();

    }

    public List<RegisterInfo> GetIORegisters() =>
    [
        new("2200","",""),
        new("2200|0-3","Message",$"{_snesMessage:X2}"),
        new("2200|4","Nmi Request",$"{_sa1NmiRequest}"),
        new("2200|5","Reset",$"{_sa1Reset}"),
        new("2200|6","Wait",$"{Sa1Wait}"),
        new("2200|7","Sa1 Irq Request",$"{_sa1IrqRequest}"),
        new("2201","",$""),
        new("2201|5","Char Conv Irq Enabled",$"{_snesCharConvIrqEnabled}"),
        new("2201|7","Irq Enabled",$"{_irqEnabled}"),
        new("2202","",$""),
        new("2202|5","Char Irq Flag",$"{_snesCharConvIrqFlag}"),
        new("2203/4","Reset Vector",$"{_resetVector:X4}"),
        new("2205/6","Nmi Vector",$"{_nmiVector:X4}"),
        new("2207/8","Irq Vector",$"{_irqVector:X4}"),
        new("2209|4","Nmi Vector Select",$"{_nmiVectorSelect}"),
        new("2209|5","Irq Vector Select",$"{_irqVectorSelect}"),
        new("2209|7","Irq Request",$"{_irqRequest}"),
        new("220A|4","Sa1 Nmi Enabled",$"{_sa1NmiEnabled}"),
        new("220A|7","Sa1 Irq Enabled",$"{_sa1IrqEnabled}"),
        new("","Mmc Banks",$""),
        new("2220","Mmc Bank C",$"{_mmcBanks[0]:X2}"),
        new("2221","Mmc Bank D",$"{_mmcBanks[1]:X2}"),
        new("2222","Mmc Bank E",$"{_mmcBanks[2]:X2}"),
        new("2223","Mmc Bank F",$"{_mmcBanks[3]:X2}"),
        new("","Ram Banks",$""),
        new("2224|0-4","Cpu Bw Ram Bank",$"{_bwCpuBank:X2}"),
        new("2225|0-6","Sa1 Bw Ram Bank",$"{_bwSa1Bank:X2}"),
        new("","Dma",$""),
        new("2230|0-1","Dma Src Device",$"{_dmaSrcDevice}"),
        new("2230|2-3","Dma Src Dst",$"{_dmaDstDevice}"),
        new("2230|4","Dma Mode",$"{_dmaMode}"),
        new("2230|5","Dma Conv Type",$"{_dmaConvType}"),
        new("2230|6","Dma Priority",$"{_dmaPriority}"),
        new("2230|7","Dma Enabled",$"{_dmaControl}"),
        new("2232","Dma Src Addr",$"{_dmaSrcStartAddr:X6}"),
        new("2235","Dma Dst Addr",$"{_dmaDstStartAddr:X6}"),
        new("","Math",$""),
        new("2250|0-1","Math Control",$"{_mathControl}"),
        new("2251/2","Multiplicand",$"{_multiplicand:X2}"),
        new("2253/4","Multiplier",$"{_multiplier:X4}"),
        new("","Cpu Status",$""),
        new("2300|5","Char Conv Flag",$"{_snesCharConvIrqFlag}"),
        new("","",$""),
        new("2306-A","Math Result",$"{_mathResult:X4}"),
    ];
}
