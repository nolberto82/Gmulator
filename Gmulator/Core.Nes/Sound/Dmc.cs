namespace Gmulator.Core.Nes.Sound;

public class Dmc : BaseChannel
{
    public int OutputLevel { get; set; }
    public int OutputShift { get; private set; }
    public int RateIndex { get; private set; }
    public bool Irq { get; private set; }
    public bool Loop { get; private set; }
    public int SampleAddress { get; private set; }
    public int SampleLength { get; private set; }
    public int AddrValue { get; private set; }
    public int LengthValue { get; set; }
    public int SampleBuffer { get; private set; }
    private int OutputBits;
    public Func<int, int> Read;

    private readonly int[] Rate =
    [
       428, 380, 340, 320, 286, 254, 226, 214,
       190, 160, 142, 128, 106,  84,  72,  54
    ];

    public Dmc(Nes nes)
    {
        nes.CpuMap.Set(0x00, 0x00, 0x4010, 0x4013, RamType.Register, Kind.IoReg, 1);
    }

    public void Write(int addr, int value)
    {
        switch (addr)
        {
            case 0x4010:
                RateIndex = value & 0x0f;
                Irq = (value & 0x80) != 0;
                Loop = (value & 0x40) != 0;
                Frequency = (Rate[value & 0x0f] / 2) & 0xffff;
                break;
            case 0x4011:
                OutputLevel = (byte)(value & 0x7f);
                break;
            case 0x4012:
                SampleAddress = 0xc000 + (value << 6);
                break;
            case 0x4013:
                SampleLength = (value << 4) + 1;
                break;
        }
    }

    public void Write4015(int addr, int value)
    {
        if (Enabled)
        {
            if (LengthValue == 0)
                Reload();
        }
        else
            LengthValue = 0;

        Irq = false;
    }

    public override void Reset()
    {
        OutputBits = 0;
        OutputLevel = 0;
        base.Reset();
    }

    public byte GetSample() => (byte)OutputLevel;

    public void Step()
    {
        if (Enabled)
        {
            if (LengthValue > 0 && OutputBits == 0)
            {
                OutputBits = 8;
                OutputShift = Read(AddrValue);
                if (++AddrValue > 0xffff)
                    AddrValue = 0x8000;

                if (--LengthValue == 0 && Loop)
                {
                    Reload();
                }
            }

            if (Timer == 0)
            {
                Timer = Frequency;

                if (OutputBits > 0)
                {
                    if ((OutputShift & 1) == 1)
                    {
                        if (OutputLevel <= 125)
                            OutputLevel += 2;
                    }
                    else
                    {
                        if (OutputLevel > 0x01)
                            OutputLevel -= 2;
                    }
                    OutputShift >>= 1;
                    OutputBits--;
                }
            }
            else
            {
                Timer--;
            }
        }
    }

    public void Reload()
    {
        AddrValue = SampleAddress;
        LengthValue = SampleLength;
    }

    public static void Length()
    {

    }

    public static void Envelope()
    {

    }

    public void Save(BinaryWriter bw)
    {
        bw.Write(Timer); bw.Write(Frequency); bw.Write(OutputLevel); bw.Write(OutputShift);
        bw.Write(RateIndex); bw.Write(Irq); bw.Write(Loop); bw.Write(SampleAddress);
        bw.Write(SampleLength); bw.Write(AddrValue); bw.Write(LengthValue); bw.Write(SampleBuffer);
        bw.Write(OutputBits);
    }

    public void Load(BinaryReader br)
    {
        Timer = br.ReadInt32(); Frequency = br.ReadInt32(); OutputLevel = br.ReadInt32(); OutputShift = br.ReadInt32();
        RateIndex = br.ReadInt32(); Irq = br.ReadBoolean(); Loop = br.ReadBoolean(); SampleAddress = br.ReadInt32();
        SampleLength = br.ReadInt32(); AddrValue = br.ReadInt32(); LengthValue = br.ReadInt32(); SampleBuffer = br.ReadInt32();
        OutputBits = br.ReadInt32();
    }
}
