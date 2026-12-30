using ImGuiNET;
using rlImGui_cs;
using System.Diagnostics;

namespace Gmulator.Ui;

public class GuiDesktop : Gui
{
    private bool ShowPpuDebug;

    private string _cheatName;
    private string _cheatOut;
    private string _cheatInput;
    private bool _cheatDialogOpened;

    public override void Run()
    {
        while (!Raylib.WindowShouldClose())
        {
            if (Emulator is { FastForward: true } && (Stopwatch.GetTimestamp() - lastPresentTicks) < presentInterval)
            {
                Raylib.PollInputEvents();
                RunFrame(present: false);
                continue;
            }

            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.DarkGray);

            rlImGui.Begin();

            RunFrame(present: true);

            Emulator?.Render(MenuHeight);
            Emulator?.Input();

            Input.UpdateGuiInput(Emulator, this);

            ImGui.PushFont(DebugFont[0]);

            Update(false);
            Draw();
            RenderMenuBar();
            ImGui.PopFont();

            rlImGui.End();
            Raylib.EndDrawing();
        }

        rlImGui.Shutdown();
        base.Unload();
    }

    private void RenderMenuBar()
    {
        if (ImGui.BeginMainMenuBar())
        {
            MenuHeight = ImGui.GetWindowHeight();
            if (ImGui.BeginMenu("Browser"))
            {
                if (ImGui.MenuItem("Open Menu"))
                {
                    if (!Opened)
                    {
                        Open(Emulator.Config);
                        if (Emulator.Console?.DbgState != DebugState.Break)
                            Emulator.Console?.DbgState = DebugState.Paused;
                        ImGui.OpenPopup("Menu");
                    }
                }
                if (ImGui.MenuItem("Reset"))
                    Emulator.Reset(Emulator.GameName, true);

                ImGui.EndMenu();
            }

            ImGui.BeginDisabled(Emulator == null);
            if (ImGui.BeginMenu("Debug"))
            {
                if (ImGui.MenuItem("Show Debugger", "", Emulator.Debug))
                {
                    Emulator.Debug = !Emulator.Debug;
                    LuaApi?.SetDebug(Emulator.Debug);
                }

                if (ImGui.MenuItem("Show Ppu Debug", "", ShowPpuDebug))
                    ShowPpuDebug = !ShowPpuDebug;

                ImGui.EndMenu();
            }
            ImGui.EndDisabled();

            ImGui.EndMainMenuBar();
        }
    }

    public override void Draw()
    {
        if (!Opened) return;

        ImGuiViewportPtr vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowSize(new(vp.Size.X, vp.Size.Y));
        ImGui.SetNextWindowPos(new(0, 0));

        if (OpenDialog)
        {
            ImGui.OpenPopup("Menu");
            OpenDialog = false;
        }

        ImGui.PushStyleColor(ImGuiCol.Header, 0xff008000);
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, 0xff008000);
        ImGui.PushStyleColor(ImGuiCol.NavCursor, 0x00000000);
        if (ImGui.BeginPopupModal("Menu", ref Opened, NoScrollFlags))
        {
            ImGui.Columns(MainEntries.Length, "", false);
            for (int i = 0; i < MainEntries.Length; i++)
            {
                ImGui.SetColumnWidth(i, 120);

                ImGui.PushStyleColor(ImGuiCol.WindowBg, i == (int)TabIndex ? RED : WHITE);
                ImGui.PushStyleColor(ImGuiCol.Text, i == (int)TabIndex ? GREEN : WHITE);

                if (ImGui.Selectable(MainEntries[i], false, ImGuiSelectableFlags.NoAutoClosePopups, new(110, 0)))
                    TabIndex = (Tab)i;

                ImGui.PopStyleColor(2);
                ImGui.NextColumn();
            }
            ImGui.Columns(1);

            switch (TabIndex)
            {
                case Tab.Games:
                    Enumerate("");

                    ImGui.BeginChild("##drives", new(0, 30));
                    {
                        for (int i = 0; i < GameFiles.Count; i++)
                        {
                            var file = GameFiles[i];
                            if (!file.IsDrive && file.Name != "..")
                                break;
                            if (ImGui.Button(file.Name))
                            {
                                GameFiles.Clear();
                                if (file.Name == "..")
                                {
                                    Emulator.Config.WorkingDir = WorkingDirectory = Path.GetFullPath(@$"{WorkingDirectory}/..");
                                    Emulator.Config.Save(Emulator.GameName);
                                    Enumerate("");
                                }
                                else
                                    Enumerate(WorkingDirectory = file.Name);
                                break;
                            }
                            if (i < GameFiles.Count(d => d.IsDrive))
                                ImGui.SameLine();
                        }
                        ImGui.EndChild();
                    }

                    if (ImGui.BeginChild("##gamefiles", new(0, 0), ImGuiChildFlags.FrameStyle))
                    {
                        var start = GameFiles.Count(d => d.IsDrive) + 1;
                        for (int i = start; i < GameFiles.Count; i++)
                        {
                            ImGui.PushID(i);
                            var file = GameFiles[i];
                            var name = Path.GetFileName(file.Name);
                            if (name == "")
                                name = file.Name;

                            ImGui.PushStyleColor(ImGuiCol.Text, !file.IsFile ? YELLOW : DeleteFileMode ? RED : WHITE);
                            if (ImGui.Selectable($"{name}", i == SelectedItem[(int)Tab.Games], ImGuiSelectableFlags.AllowDoubleClick | ImGuiSelectableFlags.NoAutoClosePopups))
                            {
                                if (DeleteFileMode && ImGui.IsKeyPressed(ImGuiKey.GamepadFaceDown))
                                    DeleteFile(file);
                                else
                                {
                                    if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left) || ImGui.IsKeyPressed(ImGuiKey.GamepadFaceDown))
                                    {
                                        if (File.Exists(file.Name))
                                        {
                                            ImGui.CloseCurrentPopup();
                                            LoadGame(file.Name);
                                        }
                                        else
                                        {
                                            Emulator.Config.WorkingDir = WorkingDirectory = file.Name;
                                            Emulator.Config.Save(Emulator.GameName);
                                            GameFiles.Clear();
                                            Enumerate("");
                                            ImGui.PopStyleColor();
                                            ImGui.PopID();
                                            break;
                                        }
                                    }
                                }
                            }
                            ImGui.PopStyleColor();
                            ImGui.PopID();

                        }
                        ImGui.EndChild();
                    }
                    break;
                case Tab.Cheats:

                    if (ImGui.IsMouseClicked(ImGuiMouseButton.Right) && !_cheatDialogOpened)
                    {
                        _cheatDialogOpened = true;
                        ImGui.OpenPopup("Add/Edit Cheat");
                    }

                    CheatWindow(null);

                    if (ImGui.BeginChild("##cheats", new(0, 0), ImGuiChildFlags.FrameStyle))
                    {
                        ImGui.BeginTable("##cheattable", 3);
                        ImGui.TableSetupColumn("Description", ImGuiTableColumnFlags.WidthFixed, vp.Size.X - Raylib.MeasureText("OFF ", (int)ImGui.GetFontSize() * 2));
                        ImGui.TableSetupColumn("Enabled");
                        ImGui.TableSetupColumn("");
                        ImGui.TableNextColumn();

                        for (int i = 0; i < Cheats?.Count;)
                        {
                            var res = Cheats.Values.ToList();
                            var cht = res.Where(c => c.Description == res[i].Description).ToList();
                            if (cht.Count > 0)
                            {
                                ImGui.PushID(i);
                                if (ImGui.Selectable($"{cht[0].Description.Replace(@"""", "")}", i == SelectedItem[(int)Tab.Cheats], ImGuiSelectableFlags.AllowDoubleClick))
                                {
                                    if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                                    {
                                        _cheatDialogOpened = true;
                                        ImGui.OpenPopup("Add/Edit Cheat");
                                    }
                                }

                                CheatWindow(cht[0]);

                                SetActive((int)Tab.Cheats, i);

                                ImGui.TableNextColumn();
                                var enabled = cht[0].Enabled;
                                if (ImGui.Checkbox("", ref enabled))
                                    ToggleCheat(cht);

                                ImGui.TableNextColumn();

                                ImGui.SameLine();
                                if (ImGui.Button("x"))
                                {
                                    foreach (var c in cht)
                                        Cheats.Remove(c.Address);
                                    Emulator.SaveCheats(CurrentName);
                                }

                                if (!cht[0].Enabled)
                                    res.ForEach(x => { if (x.Description == cht[0].Description) x.Enabled = false; });
                                else
                                    res.ForEach(x => { if (x.Description == cht[0].Description) x.Enabled = true; });
                                ImGui.PopID();
                                i += cht.Count;
                                ImGui.TableNextColumn();
                            }
                        }
                        ImGui.EndTable();
                    }
                    ImGui.EndChild();
                    break;
                case Tab.ChtBrowser:
                    if (ImGui.BeginChild("CheatDialog", new(0, 0), ImGuiChildFlags.FrameStyle))
                    {
                        ImGui.BeginTable("##cheattable", 2);
                        ImGui.TableSetupColumn("Description", ImGuiTableColumnFlags.WidthFixed, vp.Size.X - Raylib.MeasureText("OFF ", (int)ImGui.GetFontSize() * 2));
                        ImGui.TableSetupColumn("Enabled");
                        ImGui.TableNextColumn();

                        CheatFiles.Clear();
                        Enumerate(CheatDirectory);
                        for (int i = 0; i < CheatFiles.Count; i++)
                        {
                            var c = CheatFiles[i];
                            ImGui.PushID(i);
                            if (ImGui.Selectable($"{Path.GetFileName(c.Name)}", i == SelectedItem[(int)Tab.ChtBrowser], ImGuiSelectableFlags.AllowDoubleClick))
                            {
                                if (ImGui.IsKeyPressed(ImGuiKey.GamepadFaceDown) || ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                                    LoadCheats(c.Name);
                            }

                            ImGui.TableNextColumn();
                            if (ImGui.Button("x"))
                            {
                                File.Delete(c.Name);
                            }
                            ImGui.TableNextColumn();
                            ImGui.PopID();
                        }
                        ImGui.EndTable();
                        ImGui.EndChild();
                    }
                    break;
                case Tab.Lua:
                    Enumerate(CheatDirectory);
                    if (ImGui.BeginChild("##luafiles", new(0, 0), ImGuiChildFlags.FrameStyle))
                    {
                        for (int i = 0; i < LuaFiles.Count; i++)
                        {
                            var file = LuaFiles[i];
                            if (ImGui.Selectable(Path.GetFileName($"{file.Name}"), i == SelectedItem[(int)Tab.Lua], ImGuiSelectableFlags.AllowDoubleClick | ImGuiSelectableFlags.NoAutoClosePopups))
                            {
                                if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left) || ImGui.IsKeyPressed(ImGuiKey.GamepadFaceDown))
                                {
                                    if (File.Exists(file.Name))
                                    {
                                        Opened = false;
                                        LuaApi?.Load(file.Name, Emulator.Console);
                                    }
                                }
                            }
                        }
                        ImGui.EndChild();
                    }
                    break;

                case Tab.Options:
                    if (ImGui.BeginChild("##emulatoroptions", new(0, 0), ImGuiChildFlags.FrameStyle))
                    {
                        ImGui.BeginTable("##options", 2);
                        {
                            ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthFixed, vp.Size.X - Raylib.MeasureText("OFF", (int)ImGui.GetFontSize() * 2));
                            ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthFixed);

                            for (int i = 0; i < Options.Count; i++)
                            {
                                Option o = Options[i];
                                var v = o.Status == null ? $"{o.Value}" : o.Status[o.Value];
                                if (TableRowSelect(o.Name, v, i == SelectedItem[(int)Tab.Options]))
                                {
                                    SelectedItem[(int)Tab.Options] = i;
                                }
                            }
                            ImGui.EndTable();
                        }
                        ImGui.EndChild();
                    }
                    break;
            }
            ImGui.EndPopup();
        }
        ImGui.PopStyleColor(3);

        base.Draw();
    }

    //public override void Update(bool isdeck) => base.Update(isdeck);

    public override void Init(bool isdeck)
    {
        base.Init(isdeck);
        _cheatOut = string.Empty;
        _cheatInput = string.Empty;
        _cheatName = string.Empty;
        Open(Emulator.Config);
        TabIndex = Tab.Games;

        if (!File.Exists($"{Environment.CurrentDirectory}/imgui.ini"))
            ImGui.LoadIniSettingsFromMemory(UiLayout.UiString);
    }

    private void SetActive(int t, int i)
    {
        if (ImGui.IsItemHovered())
            SelectedItem[t] = i;
    }

    private void CheatWindow(Cheat cht)
    {
        ImGui.SetNextWindowSize(new(0, 0));
        if (ImGui.BeginPopupModal("Add/Edit Cheat"))
        {
            string cheatstr = cht == null ? "" : string.Join("\n", cht.Codes.Split("+"));
            ImGui.PushItemWidth(308);
            ImGui.InputText($"##cheatname", ref _cheatName, 256);
            ImGui.PopItemWidth();
            ImGui.Separator();
            if (ImGui.InputTextMultiline($"##cheatinput2", ref _cheatInput, 32768, new(150, 0)))
            {
                _cheatOut = cheatstr;
                cht?.Codes = cheatstr.Replace("\r\n", "+");
            }
            OpenCopyContext("Address", ref _cheatInput);
            if (_cheatInput != "")
                _cheatOut = Emulator.ConvertCodes(_cheatName, _cheatInput, false);
            ImGui.SameLine();
            ImGui.InputTextMultiline("##cheatoutput", ref _cheatOut, 32768, new(150, 0));
            ImGui.Separator();
            ImGui.SetCursorPosX(150);
            if (ImGui.Button("OK", new(80, 0)))
            {
                _cheatDialogOpened = false;
                if (_cheatInput != "")
                    Emulator.ConvertCodes(_cheatName, _cheatInput, true);
                ImGui.CloseCurrentPopup();

            }
            ImGui.SameLine(235);
            if (ImGui.Button("Cancel", new(80, 0)))
            {
                _cheatDialogOpened = false;
                ImGui.CloseCurrentPopup();
            }
            ImGui.EndPopup();
        }
    }

    public override void ResetGame(string name) => base.ResetGame(name);
}
