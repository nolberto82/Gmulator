using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Gmulator;

public partial class Program
{
    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial nint GetConsoleWindow();
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindow(nint hWnd, int nCmdShow);

    private const int SW_HIDE = 0;
    private const int SW_SHOW = 5;

    [STAThread]
    private static void Main()
    {
        if (Environment.CurrentDirectory == "C:\\WINDOWS\\system32")
            Directory.SetCurrentDirectory($"{AppContext.BaseDirectory}");



#if DECKDEBUG || DECKRELEASE || DECKRELEASEAOT
        Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.High;
        Thread.CurrentThread.Priority = ThreadPriority.Highest;

        GuiDeck Gui = new();
        Gui.Init(true);
        Console.WriteLine($"{Environment.CurrentDirectory}");
        Gui.Run();

#else
        GuiDesktop Gui = new();
        Gui.Init(false);
        Gui.Run();

#endif
    }

    private static void CheckForCmdWindow()
    {
#if DEBUG || DECKDEBUG
        ShowWindow(GetConsoleWindow(), SW_SHOW);
#else
        ShowWindow(GetConsoleWindow(), SW_HIDE);
#endif
    }
}



