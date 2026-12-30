using System;
using System.Collections.Generic;
using System.Text;

namespace Gmulator.Ui;

internal static class UiLayout
{
    public static readonly string UiString = """
        [Window][Debug##Default]
        Pos=60,60
        Size=400,400
        Collapsed=0

        [Window][Menu]
        Pos=0,0
        Size=1280,980
        Collapsed=0

        [Window][GDockSpace]
        Pos=0,29
        Size=1280,951
        Collapsed=0

        [Window][Screen]
        Pos=8,194
        Size=441,501
        Collapsed=0
        DockId=0x00000007,0

        [Window][Processors]
        Pos=451,37
        Size=529,659
        Collapsed=0
        DockId=0x00000002,0

        [Window][Cartridge]
        Pos=8,37
        Size=441,155
        Collapsed=0
        DockId=0x00000008,0

        [Window][IO Registers]
        Pos=982,37
        Size=290,935
        Collapsed=0
        DockId=0x00000011,0

        [Window][Memory]
        Pos=8,697
        Size=441,275
        Collapsed=0
        DockId=0x0000000A,0

        [Window][Co Processors]
        Pos=451,472
        Size=529,500
        Collapsed=0
        DockId=0x00000006,0

        [Window][Test Error]
        Pos=8,606
        Size=441,89
        Collapsed=0
        DockId=0x0000000E,0

        [Window][Audio]
        Pos=451,699
        Size=529,273
        Collapsed=0
        DockId=0x0000000C,0

        [Window][Add Breakpoint]
        Pos=479,415
        Size=222,150
        Collapsed=0

        [Window][Edit Breakpoint]
        Pos=479,415
        Size=222,150
        Collapsed=0

        [Window][Banks]
        Pos=451,698
        Size=529,274
        Collapsed=0
        DockId=0x0000000F,0

        [Window][LuaError]
        Pos=60,60
        Size=500,74
        Collapsed=0

        [Docking][Data]
        DockSpace           ID=0xEADD7485 Pos=8,37 Size=1264,935 Split=X
          DockNode          ID=0x00000001 Parent=0xEADD7485 SizeRef=972,935 Split=X
            DockNode        ID=0x0000000D Parent=0x00000001 SizeRef=441,935 Split=Y
              DockNode      ID=0x00000009 Parent=0x0000000D SizeRef=487,658 Split=Y Selected=0xC10F0460
                DockNode    ID=0x00000008 Parent=0x00000009 SizeRef=487,155 CentralNode=1 HiddenTabBar=1 Selected=0xC10F0460
                DockNode    ID=0x0000000B Parent=0x00000009 SizeRef=487,501 Split=Y Selected=0xDD2D1825
                  DockNode  ID=0x00000007 Parent=0x0000000B SizeRef=487,453 HiddenTabBar=1 Selected=0xDD2D1825
                  DockNode  ID=0x0000000E Parent=0x0000000B SizeRef=487,98 HiddenTabBar=1 Selected=0x9BFC5848
              DockNode      ID=0x0000000A Parent=0x0000000D SizeRef=487,275 HiddenTabBar=1 Selected=0x561FC6F4
            DockNode        ID=0x00000010 Parent=0x00000001 SizeRef=529,935 Split=Y
              DockNode      ID=0x00000003 Parent=0x00000010 SizeRef=483,433 Split=Y Selected=0x5058EEED
                DockNode    ID=0x00000005 Parent=0x00000003 SizeRef=483,659 Split=Y Selected=0x5058EEED
                  DockNode  ID=0x00000002 Parent=0x00000005 SizeRef=483,660 HiddenTabBar=1 Selected=0x5058EEED
                  DockNode  ID=0x0000000C Parent=0x00000005 SizeRef=483,273 HiddenTabBar=1 Selected=0x12878DAA
                DockNode    ID=0x0000000F Parent=0x00000003 SizeRef=483,274 HiddenTabBar=1 Selected=0x41E4DAA8
              DockNode      ID=0x00000006 Parent=0x00000010 SizeRef=483,500 HiddenTabBar=1 Selected=0x4346FAC2
          DockNode          ID=0x00000011 Parent=0xEADD7485 SizeRef=290,935 HiddenTabBar=1 Selected=0xD7810B72

        
        """;
}
