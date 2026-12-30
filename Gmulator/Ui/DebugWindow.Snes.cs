using Gmulator.Core.Snes;
using Gmulator.Core.Snes.Gsu;
using Gmulator.Core.Snes.Sa1;
using Gmulator.Core.Snes.Spc;
using Gmulator.Interfaces;
using ImGuiNET;

namespace Gmulator.Ui;

internal class SnesDebugWindow : DebugWindow<Snes>
{
    private readonly string[] testcpu = ["Cpu", "Spc", "Gsu"];
    private const int CpuNumbers = 4;
    private new SnesCpu Cpu => Console.Cpu;
    private new SnesPpu Ppu => Console.Ppu;
    private SnesSpc Spc => Console.Spc;
    private SnesDsp Dsp => Console.Dsp;
    private SnesSa1 Sa1 => Console.Sa1;
    private SnesGsu Gsu => Console.Gsu;
    private SnesLogger Logger => Console.Logger;
    private SnesSpcLogger SpcLogger => Console.SpcLogger;
    private SnesGsuLogger GsuLogger => Console.GsuLogger;
    private readonly Func<int, int> ReadOp;

    private readonly int CoProcessor;
    private SnesMapper Mapper => Console.Mapper;
    private SnesDma Dma => Console.Dma;


    public SnesDebugWindow(Snes snes) : base(snes)
    {
        Breakpoints = snes.Breakpoints;
        ReadOp = snes.ReadOp;
        SaveBreakpoints = snes.SaveBreakpoints;
        CoProcessor = Mapper.Coprocessor;

        GameName = Mapper.Name ?? "";

        Disassemble =
        [
           new(Logger.Disassemble,CpuType.Snes),
           new(SpcLogger.Disassemble,CpuType.Spc),
           new(Logger.Disassemble,CpuType.Sa1),
           new(GsuLogger.Disassemble, CpuType.Gsu),
        ];

        ScrollY = new int[Disassemble.Length];
        JumpAddr = new int[Disassemble.Length];

        GetCpuState = Cpu.GetRegisters;
        GetCpuFlags = Cpu.GetFlags;
        GetSpcPC = () => Spc.PC;

        SetMemoryDomains();
    }

    public void SetMemoryDomains()
    {
        var mmu = Console.Mmu;

        MemRegions =
        [
            new("Work", mmu.ReadWram, mmu.WriteWram, 0x7e0000, 0x20000, 6, BpType.WramRead | BpType.WramWrite, RamType.Wram),
            new("Save", Mapper.ReadSram, mmu.WriteByte, 0x0000, 0, 0,  BpType.SramWrite | BpType.SramRead, RamType.Sram),
            new("Video", Ppu.ReadByte, Ppu.WriteByte, 0x0000, 0x10000, 4, BpType.VramWrite | BpType.VramRead, RamType.Vram),
            new("Oam", Ppu.ReadOram,Ppu.WriteOram, 0x0000, 0x220, 3, BpType.OramWrite | BpType.OramRead, RamType.Oram),
            new("Color", Ppu.ReadCram ,Ppu.WriteCram, 0x0000, 0x200, 3, BpType.CramWrite | BpType.CramRead, RamType.Cram),
            new("Spc",Spc.ReadDebug, Spc.Write,0x0000, 0x10000, 4, BpType.SpcWrite | BpType.SpcRead, RamType.SpcRam),
        ];

        if (Mapper.Coprocessor == SnesMapper.Sa1)
            MemRegions.Add(new("Sa1", Sa1.Mmu.ReadIram, Sa1.WriteIram, 0x0000, 0x800, 3, BpType.Sa1Write | BpType.Sa1Read, RamType.Iram));
        if (Mapper.Coprocessor == SnesMapper.Gsu)
        {
            MemRegions[1] = new("Gsu", Gsu.Mmu.ReadByte, Gsu.Mmu.WriteByte, 0x0000, Mapper.RamSize, 4, BpType.GsuWrite | BpType.GsuRead, RamType.GsuRam);
            MemRegions.Add(new("Prg", Gsu.ReadPrg2, Gsu.WritePrg2, 0x0000, Mapper.Rom.Length, 6, BpType.CodeExec, RamType.Rom));
        }
        else
        {
            MemRegions[1] = new("Save", mmu.ReadSram, mmu.WriteByte, 0x0000, Mapper.Sram.Length, $"{Mapper.Sram.Length}".Length, BpType.SramWrite | BpType.SramRead, RamType.Sram);
            MemRegions.Add(new("Prg", mmu.ReadPrg, (_, _) => { }, 0x0000, Mapper.Rom.Length, 6, BpType.CodeExec, RamType.Rom));
        }

        MemRegions.Add(new("Register", null, null, -1, -1, -1, BpType.RegWrite | BpType.RegRead, RamType.Register));

    }

    public override void Draw(Texture2D texture, float menuheight)
    {
        SelectedCpu = CpuType.None;
        base.Draw(texture, menuheight);
        DrawDebugger(Cpu.PBPC, Logger.LogMain, CpuType.Snes);
        DrawCoProcessors();
        //DrawGsuInfo();
        //DrawStackInfo(Snes.Ram.AsSpan(0, 0x2000), Snes.Cpu.SP, 0x1fff, "cpu");
        DrawCartInfo(Mapper.GetCartInfo());
        DrawRegisters();
        DrawMemory();

#if DEBUG || DECKDEBUG
        DrawTestAddr([Cpu.TestAddr, Spc.TestAddr], testcpu);
#endif
    }

    public override void DrawButtons(bool logging, CpuType processor) => base.DrawButtons(logging, processor);

    public override void DrawCpuInfo(ICpu cpu) =>
        base.DrawCpuInfo(cpu);

    public override void DrawCartInfo(Dictionary<string, string> info) => base.DrawCartInfo(info);

    public override void DrawMemory() => base.DrawMemory();

    private void DrawCoProcessors()
    {
        //ImGui.SetNextWindowSize(new(393, 374));
        ImGui.Begin("Co Processors");
        {
            int index;
            const int MaxColumns = 2;
            //DrawButtons(SpcLogger.Logging, SelectedCpu);

            if (ImGui.BeginTabBar("##cocputabs"))
            {
                var snes = Console;
                if (ImGui.BeginTabItem("Spc"))
                {
                    bool isFocused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
                    DrawButtons(SpcLogger.Logging, CpuType.Spc);
                    if (ImGui.BeginTable("##spctable", MaxColumns, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.RowBg))
                    {

                        ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthFixed, 210);
                        ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthStretch);

                        if (isFocused)
                            SelectedCpu = CpuType.Spc;
                        index = GetCpuIndex(CpuType.Spc);

                        SnesSpc spc = Console.Spc;
                        ImGui.TableNextColumn();

                        DrawDisassembly(spc.PC, index);

                        ImGui.TableNextColumn();

                        DrawCpuInfo(spc);
                        DrawBreakpoints((int)CpuType.Spc);

                        ImGui.EndTable();
                    }
                    ImGui.EndTabItem();
                }

                if (Console.Sa1 != null && ImGui.BeginTabItem("Sa1"))
                {
                    DrawButtons(snes.Logger.LogSa1, CpuType.Sa1);
                    if (ImGui.BeginTable("##sa1table", MaxColumns, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.RowBg))
                    {
                        ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthFixed, 210);
                        ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthStretch);

                        if (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
                            SelectedCpu = CpuType.Sa1;
                        index = GetCpuIndex(CpuType.Sa1);

                        SnesSa1 sa1 = snes.Sa1;
                        ImGui.TableNextColumn();

                        snes.Logger.IsSa1 = true;
                        DrawDisassembly(snes.Sa1.PBPC, index);
                        snes.Logger.IsSa1 = false;

                        ImGui.TableNextColumn();

                        DrawCpuInfo(sa1);
                        DrawBreakpoints((int)CpuType.Sa1);

                        ImGui.EndTable();
                    }
                    ImGui.EndTabItem();
                }

                if (Console.Gsu != null && ImGui.BeginTabItem("Gsu"))
                {
                    DrawButtons(GsuLogger.Logging, CpuType.Gsu);
                    if (ImGui.BeginTable("##gsutable", MaxColumns, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.RowBg))
                    {
                        ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthFixed, 210);
                        ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthStretch);

                        if (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
                            SelectedCpu = CpuType.Gsu;

                        ImGui.TableNextColumn();
                        SnesGsu gsu = snes.Gsu;

                        index = GetCpuIndex(CpuType.Gsu);
                        DrawDisassembly(snes.Gsu.PC, index);
                        ImGui.TableNextColumn();
                        DrawCpuInfo(gsu);
                        DrawBreakpoints((int)CpuType.Gsu);
                        ImGui.EndTable();
                    }
                    ImGui.EndTabItem();
                }
                ImGui.EndTabBar();
            }
        }
        ImGui.End();
    }

    public override void DrawRegisters()
    {
        ImGui.Begin("IO Registers", NoScrollFlags);
        {
            ImGui.BeginTabBar("##ioregtab");

            if (ImGui.BeginTabItem("Ppu"))
            {
                DrawIORegisters(Console.Ppu.GetState());
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Apu"))
            {
                DrawIORegisters(Console.Apu.GetState());
                ImGui.EndTabItem();
            }

            if (Console.Apu.GetState != null && ImGui.BeginTabItem("Ports"))
            {
                DrawIORegisters(Console.Apu.GetState());
                ImGui.EndTabItem();
            }

            if (Console.Dma != null && ImGui.BeginTabItem("Dma"))
            {
                DrawDmaInfo();
                ImGui.EndTabItem();
            }

            if (Console.Sa1 != null && ImGui.BeginTabItem("Sa1"))
            {
                DrawIORegisters(Console.Sa1.GetRegisters());
                ImGui.EndTabItem();
            }

            if (Console.Gsu != null && ImGui.BeginTabItem("Gsu"))
            {
                DrawIORegisters(Console.Gsu.GetIORegisters());
                ImGui.EndTabItem();
            }

            ImGui.EndTabBar();
            ImGui.End();
        }
    }

    private void DrawDmaInfo()
    {
        ImGui.BeginChild("Dma");
        if (ImGui.BeginTabBar("##dmatab"))
        {
            for (int c = 0; c < 8; c++)
            {
                var regs = Console.Dma.GetState(c);
                if (ImGui.BeginTabItem($"{c:X2}"))
                {
                    if (ImGui.BeginTable("##dmainfo", 3, ImGuiTableFlags.RowBg))
                    {
                        ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthFixed, 60);
                        ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthFixed, 140);
                        var v = regs;
                        for (int i = 0; i < v.Count; i++)
                        {
                            TableRowCol3(v[i].Address, v[i].Name, v[i].Value);
                        }
                        ImGui.EndTable();
                    }
                    ImGui.EndTabItem();
                }
            }
            ImGui.EndTabBar();
        }
        ImGui.EndChild();
    }

    private void DrawGsuInfo()
    {
        if (CoProcessor != SnesMapper.Gsu) return;
        ImGui.BeginChild("##cpuflags", new(0, 140));
        {

            ImGui.EndChild();
        }
    }

    public override void DrawStackInfo(Span<byte> data, int addr, int start, string name) => base.DrawStackInfo(data, addr, !Cpu.EmulationMode ? start : 0x1ff, name);

    public override void AddBreakpoint(int addr, BpType type, RamType ramType, CpuType cpuType, int index, string access, int condition, bool write) =>
        base.AddBreakpoint(addr, type, ramType, cpuType, index, access, condition, write);

    public override void Reset() => base.Reset();

    public override void Continue()
    {
        if (SelectedCpu == CpuType.Spc)
        {
            SpcLogger.Log();
            Spc.Step();
        }
        else if (SelectedCpu == CpuType.Gsu)
        {
            //Snes.SpcLogger.Log(Snes.Spc.PC);
            //SetState(DebugState.StepGsu);
            //Snes.Gsu.Exec(Snes.State,Snes.Debug);
        }

        //Snes?.Sa1?.DbgState = DebugState.Running;

        Console.Run = true;
        Console.Sa1?.Run = true;

        base.Continue();

        Console.DbgState = DebugState.Running;
        Console.Sa1?.DbgState = DebugState.Running;
        Console.Gsu?.DbgState = DebugState.Running;
    }

    public override void StepInto()
    {
        Console.Run = true;
        switch (SelectedCpu)
        {
            case CpuType.Sa1:
                SpcLogger.Log();
                Console.DbgState = DebugState.Running;
                Console.Sa1.DbgState = DebugState.Running;
                Console.Sa1.Step(Console.Ppu.Cycles);

                Console.DbgState = DebugState.StepSa1;
                Console.Sa1.DbgState = DebugState.StepSa1;
                Console.Sa1.StepSingle();

                ulong targetSa1 = Console.Sa1.Cycles << 1;
                while (Console.Ppu.Cycles < targetSa1 && !Console.Ppu.FrameReady)
                {
                    Console.Cpu.Step();
                    Console.Run = false;
                }
                Console.DbgState = DebugState.Break;
                Console.Sa1.DbgState = DebugState.Break;
                break;
            case CpuType.Spc:
                SpcLogger.Log();
                Console.Spc.StepSingle();

                ulong target = Console.Apu.GetMasterCycles();
                while (Console.Ppu.Cycles < target && !Console.Ppu.FrameReady)
                {
                    Console.Cpu.Step();
                    Console.Run = false;
                }
                Console.DbgState = DebugState.Break;
                break;
            case CpuType.Gsu:
                Console.DbgState = DebugState.StepGsu;
                Console.Gsu.Step(Gsu.Cycles + 1, true);
                Console.DbgState = DebugState.Break;
                return;
        }
        base.StepInto();
    }

    public override void StepOver()
    {
        switch (SelectedCpu)
        {
            case CpuType.Snes:
            {
                var pc = Cpu.PBPC;
                var inst = Cpu.Disasm[ReadOp(pc)];
                if (inst.Name == "jsr" || inst.Name == "jsl")
                {
                    Cpu.StepOverAddr = pc + inst.Size;
                    Cpu.Step();
                    base.StepOver();
                }
                else
                    StepInto();
                Logger.Log();
                break;
            }
            case CpuType.Sa1:
            {
                var pc = Sa1.PBPC;
                var inst = Sa1.Disasm[ReadOp(pc)];
                if (inst.Name == "jsr" || inst.Name == "jsl")
                {
                    Sa1.StepOverAddr = pc + inst.Size;
                    Sa1.Step();
                    base.StepOver();
                }
                else
                    StepInto();
                Logger.Log();
                break;
            }
            case CpuType.Spc:
                StepInto();
                SpcLogger.Log();
                break;
        }
    }

    public override void StepScanline()
    {
        var oldline = Ppu.VPos;
        while (oldline == Ppu.VPos)
        {
            Cpu.Step();
        }
        Console.DbgState = DebugState.Break;
    }

    public override void ToggleTrace()
    {
        switch (SelectedCpu)
        {
            case CpuType.Snes: Logger.Toggle(false); break;
            case CpuType.Spc: SpcLogger.Toggle(); break;
            case CpuType.Sa1: Logger.Toggle(true); break;
            case CpuType.Gsu: GsuLogger.Toggle(); break;
        }
    }

    public override void JumpTo(int i) => base.JumpTo(i);
}
