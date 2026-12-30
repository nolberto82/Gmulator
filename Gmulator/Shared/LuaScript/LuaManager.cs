using Gmulator.Interfaces;
using ImGuiNET;
using NLua.Exceptions;
using System.Data;
using Color = Raylib_cs.Color;
using NLua;

namespace Gmulator.Shared.LuaScript;

public class LuaManager(RenderTexture2D screen, ImFontPtr[] consolas, Font font, float menuheight, bool debug)
{
    private Lua _state;
    public RenderTexture2D Screen => screen;
    private readonly List<Texture2D> Textures = [];
    public ImFontPtr[] Consolas => consolas;
    public Font GuiFont => font;
    public float MenuHeight { get; } = menuheight;
    public bool Debug { get; private set; } = debug;
    private readonly FileSystemWatcher Watcher = new(CheatDirectory, "*.lua");

    private string LuaCwd;
    private string Error = "";
    private string LuaFile = "";

    private readonly byte[] _execMap = new byte[0x200000];
    public bool HasExecHooks { get; private set; }

    public void Load(string filename, IConsole console)
    {
        filename = $"{Environment.CurrentDirectory}\\{CheatDirectory}\\{Path.GetFileNameWithoutExtension(filename)}.lua";
        if (!File.Exists(filename))
            return;

        LuaFile = filename;

        _state = new();
        _ = new EmuLua(_state);
        _ = new MemLua(_state, console);
        _ = new GuiLua(_state, this);

        //Lua.Globals["mem.onexec"] = () => OnExec;

        _state.RegisterFunction("print", this, typeof(LuaManager).GetMethod("LuaPrint"));

        if (string.IsNullOrEmpty(LuaCwd))
        {
            Directory.SetCurrentDirectory(@$"{Environment.CurrentDirectory}");
            LuaCwd = Environment.CurrentDirectory;
            LuaCwd = LuaCwd.Replace("\\", "/");
            LuaCwd = $"{LuaCwd}/Cheats";
        }

        try
        {
            _state.DoString(@"package.path = package.path ..';" + LuaCwd + "/?.lua'");
            _state.DoFile(@$"{filename}");
            RebuildExecMap();
            Notifications.Init("Lua File Loaded Successfully");
        }
        catch (LuaScriptException e)
        {
            Error = $"{e.Message}\n{e.Source}";
            _state.Close();
            return;
        }
        catch (SyntaxErrorException e)
        {
            Error = $"{e.Message}\n{e.Source}";
            _state.Close();
            return;
        }

        Error = "";
        Save(console?.GameName);
    }

    public void RebuildExecMap()
    {
        Array.Clear(_execMap);
        HasExecHooks = false;

        var callbacks = EmuLua.MemCallbacks;
        for (int i = 0; i < callbacks.Count; i++)
        {
            var call = callbacks[i];
            if (call == null)
                return;

            int start = call.StartAddr & 0xffffff;
            int end = call.EndAddr > -1 ? (call.EndAddr & 0xffffff) : start;
            if (end < start)
                (start, end) = (end, start);

            for (int addr = start; addr <= end; addr++)
                _execMap[addr >> 3] |= (byte)(1 << (addr & 7));

            HasExecHooks = true;
        }
    }

    public void SetDebug(bool value) => Debug = value;

    public static string GetVersion() => EmulatorName;

    public void OnExec(int addr)
    {
        addr &= 0xffffff;
        if ((_execMap[addr >> 3] & (1 << (addr & 7))) != 0)
            InvokeExecCallbacks(addr);
    }

    private void InvokeExecCallbacks(int addr)
    {
        if (_state == null)
            return;

        try
        {
            var callbacks = EmuLua.MemCallbacks;
            for (int i = 0; i < callbacks.Count; i++)
            {
                var call = EmuLua.MemCallbacks[i];
                if (call.Action != null)
                {
                    if (call.EndAddr > -1 && call.StartAddr <= addr && addr <= call.EndAddr || call.StartAddr == addr)
                        call?.Action(addr);
                }
            }
        }
        catch (LuaScriptException e)
        {
            Error += $"{e.Message}\n{e.Source}";
            CloseState();
        }
        catch (SyntaxErrorException e)
        {
            Error += $"{e.Message}\n{e.Source}";
            CloseState();
        }
    }

    public void Update(bool opened)
    {
        if (_state == null) return;
        if (LuaFile == "" || opened) return;
        {
            try
            {
                var callbacks = EmuLua.EventCallbacks;
                for (int i = 0; i < callbacks.Count; i++)
                {
                    callbacks[i].Action?.Invoke();
                }
            }
            catch (LuaScriptException e)
            {
                Error += $"{e.Message}\n";
                Error += $"{e.Source}\n";
                _state?.Close();
            }
            catch (SyntaxErrorException e)
            {
                Error += $"{e.Message}\n";
                Error += $"{e.Source}\n";
                _state?.Close();
            }
        }

        if (Error != "")
        {
            ImGui.SetNextWindowSize(new(500, 0));
            ImGui.Begin("LuaError");
            ImGui.TextWrapped($"{Error}");
            ImGui.End();
        }
    }

    public void Save(string filename)
    {
        if (File.Exists(LuaFile))
        {
            filename = $"{Environment.CurrentDirectory}\\{CheatDirectory}\\{Path.GetFileNameWithoutExtension(filename)}.lua";
            var text = File.ReadAllText(LuaFile);
            File.WriteAllText(filename, text);
        }
    }

    public void LuaPrint(object text) => Raylib.DrawTextEx(GuiFont, $"{text}", new(0, 0), 18, 1, Color.Red);

    private void CloseState()
    {
        HasExecHooks = false;
        Array.Clear(_execMap);
        _state?.Close();
        _state = null;
    }

    public void Reset()
    {
        LuaFile = "";
        CloseState();
    }
    public void Unload()
    {
        CloseState();
        Raylib.UnloadRenderTexture(Screen);
        foreach (var t in Textures)
            Raylib.UnloadTexture(t);
    }

    public static class Type
    {
        public const int Read = 0;
        public const int Write = 1;
        public const int Exec = 2;
        public const int Frame = 3;
    }
}