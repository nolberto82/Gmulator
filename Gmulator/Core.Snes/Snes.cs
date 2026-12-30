using Gmulator.Core.Snes.Gsu;
using Gmulator.Core.Snes.Sa1;
using Gmulator.Core.Snes.Spc;
using Gmulator.Interfaces;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Debugger = Gmulator.Shared.Debugger;

namespace Gmulator.Core.Snes;

public sealed class Snes : Emulator, IConsole
{
    public SnesCpu Cpu;
    public SnesPpu Ppu;
    public SnesMmu Mmu;
    public SnesSpc Spc;
    public SnesApu Apu;
    public SnesDsp Dsp;
    public SnesDma Dma;
    public SnesSa1 Sa1;
    public SnesGsu Gsu;
    public SnesMapper Mapper;
    public readonly SnesJoypad Joypad;
    public SnesLogger Logger;
    public SnesSpcLogger SpcLogger;
    public SnesGsuLogger GsuLogger;
    public MemoryMap CpuMap;
    private bool _hasRawCheats;
    private readonly List<float> AudioSamples = [];

    public bool DmaEnabled;


    public Debugger Debugger { get; set; }
    public DebugState DbgState { get; set; }

    IApu IConsole.Apu => Apu;

    ICpu IConsole.Cpu => Cpu;

    IPpu IConsole.Ppu => Ppu;

    IMmu IConsole.Mmu => Mmu;

    public Snes() : base()
    {
        CpuMap = new(0x1000);
        Console = this;
        CheatConverter = new(Cheats);
        Debugger = new(this);
        Mmu = new(this);
        Cpu = new();
        Ppu = new();
        Spc = new();
        Apu = new();
        Dsp = new();
        Dma = new(this);
        Logger = new(this);
        SpcLogger = new();
        GsuLogger = new(this);

        Buttons = new bool[16];
        Joypad = new();
    }

    public override void RunFrame(bool opened, bool render)
    {
        if (CheatsChanged)
        {
            RefreshCheatPages();
            CheatsChanged = false;
        }

        if (!opened && (DbgState == DebugState.Running || DbgState == DebugState.StepMain || DbgState == DebugState.StepSa1 || DbgState == DebugState.StepGsu || DbgState == DebugState.StepSpc))
        {
            SnesCpu cpu = Cpu;
            SnesPpu ppu = Ppu;

            ppu.SkipRender = !render;
            Dsp.SkipAudio = FastForward && !render;

            bool hasLuaExec = Lua != null && Lua.HasExecHooks;

            if (!Debug)
            {
                while (!ppu.FrameReady)
                {
                    cpu.Step();
                    if (hasLuaExec)
                        RunLua();
                }
            }
            else
            {
                while (!ppu.FrameReady)
                {
                    if (Debug)
                    {
                        int pc = Cpu.PBPC;
                        if (Cpu.StepEnd(DbgState) || Spc.StepEnd(DbgState))
                        {
                            DbgState = DebugState.Break;
                        }

                        Logger.Log();

                        if (Mapper.Coprocessor == SnesMapper.Gsu && DbgState == DebugState.StepGsu)
                        {
                            //Gsu.Step(true);
                            DbgState = DebugState.Break;
                        }

                        if (Breakpoints.Count > 0 && DbgState == DebugState.Running)
                        {
                            if (!Run)
                                Debugger.Execute(pc, CpuType.Snes);
                        }

                        if (!Run && Sa1?.DbgState == DebugState.Break)
                            DbgState = DebugState.Break;

                        if (DbgState == DebugState.Break)
                            break;
                    }

                    RunLua();
                    cpu.Step();
                    Run = false;
                }
            }

            ppu.FrameReady = false;

            if (_hasRawCheats)
                ApplyRawCheats();

            if (render)
            {
                UpdateTexture(Screen.Texture, Ppu.ScreenBuffer);

                ReadOnlySpan<float> dspSamples = Dsp.GetSamples();
                int totalSamples = AudioSamples.Count + dspSamples.Length;
                if (totalSamples >= SnesMaxSamples)
                {
                    AudioSamples.AddRange(dspSamples);
                    Audio.Update(CollectionsMarshal.AsSpan(AudioSamples));
                    AudioSamples.Clear();
                }
                else
                    AudioSamples.AddRange(dspSamples);
            }
            else
                Dsp.ClearSamples();
        }
    }

    public void RunLua()
    {
        Lua?.OnExec(Cpu.PBPC);
        if (Sa1 != null)
            Lua?.OnExec(Sa1.PBPC);
    }

    public int ReadOp(int addr)
    {
        return Mmu.ReadByte(addr);
    }

    public override void RefreshCheatPages()
    {
        SetGameGeniePatches(CpuMap.Handlers);
        if (Sa1 != null)
            SetGameGeniePatches(Sa1.Sa1Map.Handlers);
    }

    private void SetGameGeniePatches(MemoryHandler[] handlers)
    {
        for (int i = 0; i < handlers.Length; i++)
        {
            if (handlers[i].Kind == Kind.CheatRom)
                handlers[i].Kind = Kind.Rom;
        }

        foreach (var cheat in Cheats.Values)
        {
            if (!_hasRawCheats)
                _hasRawCheats = cheat.Type != GameGenie;

            if (!cheat.Enabled || cheat.Type != GameGenie)
                continue;

            int bank00 = (cheat.Address & 0xFFFFFF) >> 12;
            int bank80 = (cheat.Address80 & 0xFFFFFF) >> 12;

            if (handlers[bank00].Kind == Kind.Rom)
                handlers[bank00].Kind = Kind.CheatRom;

            if (handlers[bank80].Kind == Kind.Rom)
                handlers[bank80].Kind = Kind.CheatRom;
        }
    }

    public int ReadWord(int addr) => (ushort)(ReadOp(addr) | ReadOp(addr + 1) << 8);
    public int ReadLong(int addr) => ReadOp(addr) | ReadOp(addr + 1) << 8 | ReadOp(addr + 2) << 16;
    public int ReadVram(int addr) => Ppu.Read(addr) & 0xff;

    public override void Reset(string name, bool reset)
    {
        Mapper = new(CpuMap);
        if (!Mapper.LoadRom(name)) return;
        Mapper.GetMapper(this, Mapper.Rom);

        Cpu.SetSnes(this);

        if (Mapper != null)
        {
            Patch patch = new();
            var patched = patch.Run(Mapper.Rom, name);
            if (patched != null)
                Mapper.GetMapper(this, patched);
        }

        if (!reset)
        {
            GameName = name;
            LastName = GameName;
        }

        if (Mapper != null)
        {
            if (Mapper.Coprocessor == SnesMapper.Sa1)
                Sa1 ??= new(this);
            else if (Mapper.Coprocessor == SnesMapper.Gsu)
                Gsu ??= new(this);

            Mapper.Reset(this);
            RefreshCheatPages();

#if DEBUG || RELEASE
            DebugWindow = new SnesDebugWindow(this);
#endif
            SetActions();
            Mapper?.LoadSram();
            Mmu.Reset();
            Dsp.Reset();
            Apu.Reset();
            Sa1?.Reset();
            Gsu?.Reset(Mapper.RamSize);
            Ppu.Reset();
            Cpu.Reset(false);
            Spc.Reset();
            Dma.Reset();
            Logger.Reset();
            GsuLogger?.Reset();
            SpcLogger.Reset();
            LoadCheats(name);
            LoadBreakpoints(Mapper.Name);
            UpdateTexture(Screen.Texture, Ppu.ScreenBuffer);
            base.Reset(Mapper.Name, true);
        }
    }

    public override void SaveBreakpoints(string name) => base.SaveBreakpoints(name);

    public override void SaveState(int slot, StateResult res)
    {
        if (Mapper == null) return;

        lock (StateLock)
        {
            string name = GetSaveStateName(slot);
            if (name != "")
            {
                using BinaryWriter bw = new(new FileStream(name, FileMode.Create, FileAccess.Write));
                bw.Write(Encoding.ASCII.GetBytes(EmuState.Version));
                Cpu.Save(bw);
                Ppu.Save(bw);
                Mmu.Save(bw);
                Spc.Save(bw);
                Apu.Save(bw);
                Dsp.Save(bw);
                Dma.Save(bw);
                Sa1?.Save(bw);
                Sa1?.Mmu.Save(bw);
                Gsu?.Save(bw);
                Mapper.Save(bw);
                base.SaveState(slot, StateResult.Success);
            }
            else
                base.SaveState(slot, StateResult.Failed);
        }
    }

    public override void LoadState(int slot, StateResult res)
    {
        if (Mapper == null) return;

        lock (StateLock)
        {
            string name = GetSaveStateName(slot);
            if (File.Exists(name))
            {
                using FileStream fs = new(name, FileMode.Open, FileAccess.Read);
                using Stream stream = fs;
                using BinaryReader br = new(fs);

                if (Encoding.ASCII.GetString(br.ReadBytes(4)) == EmuState.Version)
                {
                    Cpu.Load(br);
                    Ppu.Load(br);
                    Mmu.Load(br);
                    Spc.Load(br);
                    Apu.Load(br);
                    Dsp.Load(br);
                    Dma.Load(br);
                    Sa1?.Load(br);
                    Sa1?.Mmu.Load(br);
                    Gsu?.Load(br);
                    Mapper.Load(br);
                    base.LoadState(slot, StateResult.Success);
                }
                else
                    base.LoadState(slot, StateResult.Mismatch);
            }
            else
                base.LoadState(slot, StateResult.Failed);
        }
    }

    public override void Input()
    {
        if (!Raylib.IsWindowFocused()) return;
        if (Raylib.IsGamepadAvailable(0))
            Joypad.Update(IsScreenWindow);
    }

    public override void Close()
    {
        SaveBreakpoints(Mapper?.Name);
        Cpu.Dispose();
    }

    public void SetActions()
    {
        Ppu.SetSnes(this);
        SpcLogger.SetSnes(this);
        Apu.SetSnes(this);
        Spc.SetSnes(this);
        Dsp.SetSnes(this);

        Ppu.SetNmi = Cpu.SetNmi;
        Ppu.SetIRQ = Cpu.SetIrq;
        Ppu.AutoJoyRead = Joypad.AutoRead;

        SpcLogger.GetDp = Spc.GetPage;

        Joypad.SetJoy1Low = Ppu.SetJoy1Low;
        Joypad.SetJoy1High = Ppu.SetJoy1High;
    }

    public byte ApplyGameGenieCheats(int addr, int value)
    {
        if (Cheats.Count == 0 && Mmu.RamType != RamType.Rom) return (byte)value;
        var addr00 = addr & 0xffffff;
        if (Cheats.TryGetValue(addr00, out var res) && res.Enabled && res.Type == GameGenie)
            return res.Value;
        return (byte)value;
    }

    public void ApplyRawCheats()
    {
        foreach (var c in from c in Cheats
                          where c.Value.Enabled && c.Value.Type == ProAction
                          select c)
        {
            Mmu.GetWram()[c.Value.Address & 0x1ffff] = c.Value.Value;
        }
    }
}
