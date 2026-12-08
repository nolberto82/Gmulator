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
        Size=1180,980
        Collapsed=0

        [Window][GDockSpace]
        Pos=0,29
        Size=1180,951
        Collapsed=0

        [Window][Screen]
        Pos=8,195
        Size=386,486
        Collapsed=0
        DockId=0x0000000A,0

        [Window][Processors]
        Pos=396,37
        Size=483,371
        Collapsed=0
        DockId=0x0000000B,0

        [Window][Cartridge]
        Pos=8,37
        Size=386,156
        Collapsed=0
        DockId=0x00000003,0

        [Window][IO Registers]
        Pos=881,37
        Size=291,935
        Collapsed=0
        DockId=0x00000008,0

        [Window][Memory]
        Pos=8,683
        Size=871,289
        Collapsed=0
        DockId=0x00000007,0

        [Window][Co Processors]
        Pos=396,348
        Size=483,333
        Collapsed=0
        DockId=0x0000000C,0

        [Window][Test Error]
        Pos=619,683
        Size=260,289
        Collapsed=0
        DockId=0x0000000F,0

        [Window][Audio]
        Pos=712,776
        Size=167,196
        Collapsed=0
        DockId=0x0000000E,0

        [Window][Add Breakpoint]
        Pos=479,415
        Size=222,150
        Collapsed=0

        [Window][Edit Breakpoint]
        Pos=479,415
        Size=222,150
        Collapsed=0

        [Window][Banks]
        Pos=396,410
        Size=483,271
        Collapsed=0
        DockId=0x00000011,0

        [Docking][Data]
        DockSpace           ID=0xEADD7485 Window=0x23EE531D Pos=8,37 Size=1164,935 Split=X
          DockNode          ID=0x00000001 Parent=0xEADD7485 SizeRef=871,935 Split=Y
            DockNode        ID=0x00000004 Parent=0x00000001 SizeRef=1164,644 Split=X
              DockNode      ID=0x00000002 Parent=0x00000004 SizeRef=386,737 Split=Y Selected=0xDD2D1825
                DockNode    ID=0x00000003 Parent=0x00000002 SizeRef=387,156 HiddenTabBar=1 Selected=0xC10F0460
                DockNode    ID=0x0000000A Parent=0x00000002 SizeRef=387,486 HiddenTabBar=1 Selected=0xDD2D1825
              DockNode      ID=0x00000009 Parent=0x00000004 SizeRef=483,737 Split=Y
                DockNode    ID=0x00000006 Parent=0x00000009 SizeRef=392,309 Split=Y Selected=0x5058EEED
                  DockNode  ID=0x0000000B Parent=0x00000006 SizeRef=483,371 CentralNode=1 HiddenTabBar=1 Selected=0x5058EEED
                  DockNode  ID=0x00000011 Parent=0x00000006 SizeRef=483,271 HiddenTabBar=1 Selected=0x41E4DAA8
                DockNode    ID=0x0000000C Parent=0x00000009 SizeRef=392,333 HiddenTabBar=1 Selected=0x4346FAC2
            DockNode        ID=0x00000005 Parent=0x00000001 SizeRef=1164,289 Split=X Selected=0x561FC6F4
              DockNode      ID=0x0000000D Parent=0x00000005 SizeRef=702,196 Split=X Selected=0x561FC6F4
                DockNode    ID=0x00000007 Parent=0x0000000D SizeRef=609,196 HiddenTabBar=1 Selected=0x561FC6F4
                DockNode    ID=0x0000000F Parent=0x0000000D SizeRef=260,196 HiddenTabBar=1 Selected=0x9BFC5848
              DockNode      ID=0x0000000E Parent=0x00000005 SizeRef=167,196 HiddenTabBar=1 Selected=0x12878DAA
          DockNode          ID=0x00000008 Parent=0xEADD7485 SizeRef=291,935 HiddenTabBar=1 Selected=0xD7810B72

        
        """;
}
