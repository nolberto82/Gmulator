using Gmulator.Interfaces;
using NLua;

namespace Gmulator.Shared.LuaScript;

public partial class MemLua
{
    private readonly Lua _state;
    private readonly IConsole Console;

    public MemLua(Lua state, IConsole console)
    {
        _state = state;
        Console = console;

        //if (gsu != null)
        //{
        //    ReadGsu = gsu.ReadGsu;
        //    WriteGsu = gsu.WriteGsu;
        //}

        _state.NewTable("mem");
        _state.RegisterFunction("mem.readbyte", this, typeof(MemLua).GetMethod("ReadByte"));
        //_state.RegisterFunction("mem.readbytegsu", this, typeof(MemLua).GetMethod("ReadByteGsu"));
        _state.RegisterFunction("mem.readword", this, typeof(MemLua).GetMethod("ReadWord"));
        _state.RegisterFunction("mem.writebyte", this, typeof(MemLua).GetMethod("WriteByte"));
        //_state.RegisterFunction("mem.writebytegsu", this, typeof(MemLua).GetMethod("WriteByteGsu"));
        _state.RegisterFunction("mem.writeword", this, typeof(MemLua).GetMethod("WriteWord"));
        _state.RegisterFunction("emu.getregister", this, typeof(MemLua).GetMethod("GetRegister"));
        _state.RegisterFunction("emu.setregister", this, typeof(MemLua).GetMethod("SetRegister"));
        //_state.RegisterFunction("mem.onexec", this, typeof(MemLua).GetMethod("OnExec"));
    }

    public int ReadByte(int addr) => Console.Mmu.ReadByte(addr);

    public int ReadWord(int addr) => Console.Mmu.ReadWord(addr);
    //public int ReadByteGsu(int addr) => ReadGsu(addr);

    public int ReadVramWord(int addr) => Console.Mmu.ReadVram(addr);

    public void WriteByte(int addr, byte value) => Console.Mmu.WriteByte(addr, value);

    public void WriteWord(int addr, int value) => Console.Mmu.WriteWord(addr, value);

    //public void WriteByteGsu(int addr, int value) => WriteGsu(addr, value);

    public int GetRegister(string register)
    {
        if (register == null)
            return 0;

        return Console.Cpu.GetReg(register);
    }

    public void SetRegister(string register, int value)
    {
        if (register == null)
            return;

        Console.Cpu.SetReg(register, value);
    }
}
