using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Hashing;
using System.Security.Cryptography;
using System.Text;

namespace Gmulator.Randomizers.LADXR;

internal class Main
{
    private readonly string PythonPath = @$"{Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}\Microsoft\WindowsApps\python3.exe";
    private readonly string PythonPath2 = @"C:\msys64\mingw64\bin\python3.exe";
    private readonly string LADXRPath = @"Rando\LADXR";

    private readonly uint CRC = 0x97822948;

    public void Start(string filename)
    {
        string pythonexe = string.Empty;
        if (File.Exists(PythonPath2))
        {
            pythonexe = PythonPath2;
        }
        else if (File.Exists(PythonPath))
        {
            pythonexe = PythonPath;
        }
        else
            return;

        if (!Directory.Exists(LADXRPath))
            return;

        if (!File.Exists(filename))
            return;

        uint result = Crc32.HashToUInt32(File.ReadAllBytes(filename));

        if (result != CRC)
            return;

        var psi = new ProcessStartInfo("cmd.exe")
        {
            FileName = pythonexe,
            Arguments = @$"main.py ""{filename}"" --short #hsHTWRkknkYrDrl",
            WorkingDirectory = LADXRPath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };

        using var process = Process.Start(psi);
        string errors = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (errors == string.Empty)
        {
            string[] files = Directory.GetFiles(LADXRPath, "*.gbc");
            foreach (var file in files)
            {
                File.Move(file, $"{RomDirectory}/{Path.GetFileName(file)}", true);
            }
        }
    }
}
