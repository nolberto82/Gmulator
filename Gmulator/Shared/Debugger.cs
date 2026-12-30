using Gmulator.Interfaces;
using System.Buffers;

namespace Gmulator.Shared;

public class Debugger(IConsole console)
{
    private readonly List<Breakpoint> _breakpoints = console.Breakpoints;

    public void Execute(int addr, CpuType cpuType)
    {
        var bp = GetBreakpoint(addr, cpuType);
        if (bp != null)
        {
            console.DbgState = DebugState.Break;
        }
    }

    public void Watchpoint(int addr, int value, CpuType cpuType, bool write)
    {
        var bp = GetBreakpoint(addr, cpuType);
        if (bp != null && bp.Enabled && bp.Type != BpType.CodeExec)
        {
            if (((bp.Type & Access.Write) != 0) && write ||
                (bp.Type & Access.Read) != 0 && !bp.Write && !write)
            {
                if ((bp.Condition == -1) || (bp.Condition == (value & 0xff)))
                    console.DbgState = DebugState.Break;
            }
        }
    }

    private Breakpoint GetBreakpoint(int addr, CpuType cpuType)
    {
        for (int i = 0; i < _breakpoints.Count; i++)
        {
            var bp = _breakpoints[i];
            if (!bp.Enabled || bp.CpuType != cpuType)
                continue;

            bool isExec = bp.Type is BpType.CodeExec or BpType.SpcExec or BpType.GsuExec;
            if (!isExec)
                continue;

            if (bp.Addr == addr || bp.Addr <= 0xffff && bp.Addr == (addr & 0xffff))
                return _breakpoints[i];

        }
        return null;
    }
}
