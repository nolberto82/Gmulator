using Gmulator.Interfaces;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.X86;

namespace Gmulator.Core.Snes;

public sealed class SnesDma(Snes Snes) : ISaveState
{
    private const int MaxChannels = 8;
    private readonly bool[] Enabled = new bool[MaxChannels];
    private readonly bool[] HdmaEnabled = new bool[MaxChannels];
    private readonly bool[] Direction = new bool[MaxChannels];// = true;
    private readonly int[] Step = new int[MaxChannels];
    private readonly int[] Mode = new int[MaxChannels];// 7;
    private readonly int[] Port = new int[MaxChannels];
    private readonly int[] ABank = new int[MaxChannels];
    private readonly ushort[] AAddress = new ushort[MaxChannels];// = 0xffff;
    private readonly ushort[] Size = new ushort[MaxChannels];// { get => (ushort)field; set => field = (ushort)value; } = 0xffff;
    private readonly int[] BAddress = new int[MaxChannels];// { get => (byte)field; set => field = (byte)value; } = 0xff;
    private readonly int[] RamAddress = new int[MaxChannels];// { get; set; }
    private readonly int[] HBank = new int[MaxChannels];// = 0xff;
    private readonly ushort[] HAddress = new ushort[MaxChannels];// { get => (ushort)field; set => field = (ushort)value; } = 0xffff;
    private readonly int[] HCounter = new int[MaxChannels];//= 0xff;
    private readonly bool[] Completed = new bool[MaxChannels];
    private readonly bool[] Indirect = new bool[MaxChannels];
    private readonly bool[] Repeat = new bool[MaxChannels];
    private readonly bool[] TransferEnabled = new bool[MaxChannels];

    private readonly Snes Snes = Snes;

    public void Reset()
    {
        Array.Fill(Enabled, false);
        Array.Fill(HdmaEnabled, false);
        Array.Fill(Direction, true);
        Array.Fill(Step, 0);
        Array.Fill(Mode, 7);
        Array.Fill(Port, 0);
        Array.Fill(ABank, 0xff);
        Array.Fill<ushort>(AAddress, 0xffff);
        Array.Fill<ushort>(Size, 0xffff);
        Array.Fill(BAddress, 0xff);
        Array.Fill(RamAddress, 0);
        Array.Fill(HBank, 0xff);
        Array.Fill<ushort>(HAddress, 0xffff);
        Array.Fill(HCounter, 0xff);
        Array.Fill(Completed, false);
        Array.Fill(Indirect, false);
        Array.Fill(Repeat, false);
        Array.Fill(TransferEnabled, false);
    }

    private int DmaState;
    public readonly byte[] Max = [1, 2, 2, 4, 4, 4, 2, 4];
    private readonly byte[] Offsets =
    [
        0, 0, 0, 0, // mode 0
        0, 1, 0, 1, // mode 1
        0, 0, 0, 0, // mode 2
        0, 0, 1, 1, // mode 3
        0, 1, 2, 3, // mode 4
        0, 1, 0, 1, // mode 5
        0, 0, 0, 0, // mode 6
        0, 0, 1, 1  // mode 7
    ];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int ReadByte(int addr)
    {
        int value = Snes.Mmu.ReadByte(addr);
        if (Snes.Debug)
            Snes.Debugger.Watchpoint(addr, value, CpuType.Snes, false);
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void WriteByte(int addr, int value)
    {
        Snes.Mmu.WriteByte(addr, value);
        if (Snes.Debug)
            Snes.Debugger.Watchpoint(addr, value, CpuType.Snes, false);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Transfer(int src, int mode, int count, int c)
    {
        int step = Step[c];
        int offset = Offsets[mode | count];
        int bAddr = 0x2100 | ((BAddress[c] + offset) & 0xff);

        if (!Direction[c])
            WriteByte(bAddr, ReadByte(src));
        else
            WriteByte(src, ReadByte(bAddr));

        return step == 1 || step == 3;
    }

    public void HandleDma()
    {
        if (!Snes.DmaEnabled) return;
        if (DmaState == 1)
        {
            DmaState = 2;
            return;
        }

        var ppu = Snes.Ppu;

        for (int i = 0; i < MaxChannels; i++)
        {
            if (!Enabled[i])
                continue;

            ppu.FlushCycles();

            if (HdmaEnabled[i])
            {
                HandleHdma();
                break;
            }

            int bank = ABank[i];
            int bankShifted = bank << 16;
            ushort addr = AAddress[i];
            int step = Step[i];
            int modeBase = (Mode[i] & 7) << 2;
            int remaining = Size[i] == 0 ? 0x10000 : Size[i];
            int count = 0;

            do
            {
                if (!Transfer(bankShifted | addr, modeBase, count, i))
                {
                    if (step == 0)
                        addr++;
                    else if (step == 2)
                        addr--;
                }

                remaining--;
                count = (count + 1) & 3;
            } while (remaining != 0);

            Enabled[i] = false;
            AAddress[i] = addr;
            Size[i] = 0;
        }

        Snes.DmaEnabled = false;
        DmaState = 0;
    }

    public void HandleHdma()
    {
        for (int i = 0; i < MaxChannels; i++)
        {
            if (HdmaEnabled[i] && !Completed[i])
            {
                Enabled[i] = false;
                int aBank = ABank[i];
                int hBank = HBank[i];
                int aBankShifted = aBank << 16;
                int hBankShifted = hBank << 16;
                ushort size = Size[i];
                ushort hAddr = HAddress[i];
                bool indirect = Indirect[i];
                int modeBase = (Mode[i] & 7) << 2;
                int max = Max[Mode[i] & 7];

                if (TransferEnabled[i])
                {
                    if (indirect)
                    {
                        for (int count = 0; count < max; count++)
                        {
                            Transfer(hBankShifted | size++, modeBase, count, i);
                        }
                        Size[i] = size;
                    }
                    else
                    {
                        for (int count = 0; count < max; count++)
                        {
                            Transfer(aBankShifted | hAddr++, modeBase, count, i);
                        }
                    }

                }

                HCounter[i]--;
                TransferEnabled[i] = (HCounter[i] & 0x80) != 0;
                if ((HCounter[i] & 0x7f) == 0)
                {
                    int value = ReadByte(aBankShifted | hAddr++);
                    HCounter[i] = value;
                    Repeat[i] = (value & 0x80) != 0;

                    if (indirect)
                    {
                        int low = ReadByte(aBankShifted | hAddr++);
                        int high = ReadByte(aBankShifted | hAddr++);
                        Size[i] = (ushort)(low | (high << 8));
                    }

                    TransferEnabled[i] = true;
                    if (HCounter[i] == 0)
                        Completed[i] = true;
                }
                HAddress[i] = hAddr;
            }
        }
    }

    public void InitHdma()
    {
        for (int i = 0; i < MaxChannels; i++)
        {
            if (HdmaEnabled[i])
            {
                HAddress[i] = AAddress[i];
                int v = ReadByte(ABank[i] << 16 | HAddress[i]);
                HAddress[i]++;
                HCounter[i] = v;
                Repeat[i] = (v & 0x80) != 0;
                if (Indirect[i])
                {
                    int addr = ABank[i] << 16 | HAddress[i];
                    int low = ReadByte(addr);
                    int high = ReadByte(addr + 1);
                    Size[i] = (ushort)(low | (high << 8));
                    HAddress[i] += 2;
                }
                TransferEnabled[i] = true;
            }
            else
            {
                TransferEnabled[i] = false;
            }
            Completed[i] = false;
        }
    }

    public int Read(int addr)
    {
        var i = (addr & 0xf0) / 0x10;
        switch (addr & 0x0f)
        {
            case 0x00:
                return ((Direction[i] ? 0x80 : 0x00) |
                Step[i] << 3 |
                Mode[i] & 7 |
                RamAddress[i]) & 0xff;
            case 0x01: return BAddress[i] & 0xff;
            case 0x02: return AAddress[i] & 0xff;
            case 0x03: return (AAddress[i] >> 8) & 0xff;
            case 0x04: return (AAddress[i] >> 16) & 0xff;
            case 0x05: return Size[i] & 0xff;
            case 0x06: return (Size[i] >> 8) & 0xff;
            case 0x07: break;
        }
        return 0;
    }

    public void WriteDma(int addr, int value)
    {
        switch (addr & 0xffff)
        {
            case 0x420b:
                if (value != 0)
                {
                    Snes.DmaEnabled = true;
                    DmaState =1;
                    for (int i = 0; i < 8; i++)
                        Enabled[i] = ((value >> i) & 1) != 0;
                }
                return;
            case 0x420c:
                for (int i = 0; i < MaxChannels; i++)
                    HdmaEnabled[i] = ((value >> i) & 1) != 0;
                return;
        }
    }

    public void Write(int addr, int value)
    {
        var i = (addr & 0xf0) / 0x10;

        switch (addr & 0x0f)
        {
            case 0x00:
                Direction[i] = (value & 0x80) != 0;
                Indirect[i] = (value & 0x40) != 0;
                Step[i] = (value >> 3) & 3;
                Mode[i] = value & 7;
                RamAddress[i] = Snes.Mmu.RamAddr;
                break;
            case 0x01: BAddress[i] = (ushort)value; break;
            case 0x02: AAddress[i] = (ushort)((AAddress[i] & 0xff00) | value); break;
            case 0x03: AAddress[i] = (ushort)((AAddress[i] & 0x00ff) | value << 8); break;
            case 0x04: ABank[i] = (byte)value; break;
            case 0x05: Size[i] = (ushort)((Size[i] & 0xff00) | value); break;
            case 0x06: Size[i] = (ushort)((Size[i] & 0x00ff) | value << 8); break;
            case 0x07: HBank[i] = (byte)value; break;
            case 0x08: HAddress[i] = (ushort)((HAddress[i] & 0xff00) | value); break;
            case 0x09: HAddress[i] = (ushort)((HAddress[i] & 0x00ff) | value << 8); break;
            case 0x0a:
                HCounter[i] = value;
                Repeat[i] = (value & 0x80) != 0;
                break;
        }
    }

    public List<RegisterInfo> GetState(int i) =>
    [
        new($"420B.{i}","DMA Enabled",$"{Enabled[i]}"),
        new($"420C.{i}","HDMA Enabled",$"{HdmaEnabled[i]}"),
        new($"43{i * 16:X2}.0-2","Mode",$"{Mode[i]:X2}"),
        new($"43{i * 16:X2}.3","Fixed",$"{Step[i] == 1 || Step[i] == 3:X2}"),
        new($"43{i * 16:X2}.6","Indirect",$"{Indirect[i]}"),
        new($"43{i * 16:X2}.7","Direction",$"{Direction[i]}"),
        new($"43{i * 16 + 1:X2}","BAddress",$"{BAddress[i]:X2}"),
        new($"43{i * 16 + 2:X2}/3","AAddress",$"{AAddress[i]:X4}"),
        new($"43{i * 16 + 4:X2}","ABank",$"{ABank[i]:X2}"),
        new($"43{i * 16 + 5:X2}/6","Size",$"{Size[i]:X4}"),
        new($"43{i * 16 + 7:X2}","Bank",$"{HBank[i]:X2}"),
        new($"43{i * 16 + 8:X2}/9","HAddress",$"{HAddress[i]:X4}"),
        new($"43{i * 16 + 10:X2}","LineCounter",$"{HCounter[i]:X2}"),
        new($"","RamAddress",$"{RamAddress[i]:X6}"),
    ];

    public void Save(BinaryWriter bw)
    {
        for (int i = 0; i < 8; i++)
        {
            bw.Write(Enabled[i]); bw.Write(HdmaEnabled[i]);
            bw.Write(Direction[i]); bw.Write(Step[i]);
            bw.Write(Mode[i]); bw.Write(Port[i]);
            bw.Write(ABank[i]); bw.Write(AAddress[i]);
            bw.Write(Size[i]); bw.Write(BAddress[i]);
            bw.Write(RamAddress[i]); bw.Write(HBank[i]);
            bw.Write(HAddress[i]); bw.Write(HCounter[i]);
            bw.Write(Completed[i]); bw.Write(Indirect[i]);
            bw.Write(Repeat[i]); bw.Write(TransferEnabled[i]);
        }
    }

    public void Load(BinaryReader br)
    {
        for (int i = 0; i < 8; i++)
        {
            Enabled[i] = br.ReadBoolean(); HdmaEnabled[i] = br.ReadBoolean();
            Direction[i] = br.ReadBoolean(); Step[i] = br.ReadInt32();
            Mode[i] = br.ReadInt32(); Port[i] = br.ReadInt32();
            ABank[i] = br.ReadInt32(); AAddress[i] = br.ReadUInt16();
            Size[i] = br.ReadUInt16(); BAddress[i] = br.ReadInt32();
            RamAddress[i] = br.ReadInt32(); HBank[i] = br.ReadInt32();
            HAddress[i] = br.ReadUInt16(); HCounter[i] = br.ReadInt32();
            Completed[i] = br.ReadBoolean(); Indirect[i] = br.ReadBoolean();
            Repeat[i] = br.ReadBoolean(); TransferEnabled[i] = br.ReadBoolean();
        }
    }
}
