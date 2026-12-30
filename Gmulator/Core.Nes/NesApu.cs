using Gmulator.Core.Nes.Sound;
using Gmulator.Interfaces;

namespace Gmulator.Core.Nes;

public class NesApu : IApu, ISaveState
{
    public int Status { get; private set; }
    public int FrameCounter { get; private set; }
    public bool IrqEnabled { get; private set; }
    private double _cyclesPerSample;
    private double _cyclesSamples;

    private readonly float[] _outputBuffer = new float[2048 * 2];

    public List<float> AudioRecord { get; private set; } = [5000000];
    public bool Recording { get; set; }

    private int _bufferPos;

    public int Cycles { get; private set; }

    public Square1 Square1 { get; private set; }
    public Square2 Square2 { get; private set; }
    public Triangle Triangle { get; private set; }
    public Noise Noise { get; private set; }
    public Dmc Dmc { get; private set; }
    public bool SkipAudio { get; set; }
    public readonly float[] SquareTable;
    public readonly float[] TndTable;

    private int Region;

    public NesApu(Nes nes)
    {
        SquareTable = new float[31];
        for (int i = 0; i < 31; i++)
            SquareTable[i] = 95.52f / (8128f / i + 100f);

        TndTable = new float[203];
        for (int i = 0; i < TndTable.Length; i++)
            TndTable[i] = 163.67f / (24329.0f / i + 100.0f);

        Square1 = new(nes);
        Square2 = new(nes);
        Triangle = new(nes);
        Noise = new(nes);
        Dmc = new(nes);
    }

    public void Reset(int region, int cpuclock)
    {
        FrameCounter = 0;
        Square1.Reset();
        Square2.Reset();
        Triangle.Reset();
        Noise.Reset();
        Dmc.Reset();

        Region = region;
        Cycles = 0;
        _cyclesPerSample = (double)cpuclock / NesAudioFreq;
        Array.Clear(_outputBuffer);
    }

    public void Step(int cycles)
    {
        while (cycles-- > 0)
        {
            Triangle.Step();
            Cycles++;
            if ((Cycles % 2) == 0)
            {
                Square1.Step();
                Square2.Step();
                Noise.Step();
                Dmc.Step();
            }

            if (Region == 0)
            {
                switch (Cycles)
                {
                    case 7457:
                        QuarterFrame();
                        break;
                    case 14913:
                        QuarterFrame();
                        HalfFrame();
                        break;
                    case 22371:
                        QuarterFrame();
                        break;
                    case 29829:
                        QuarterFrame();
                        HalfFrame();
                        break;
                    case 29830:
                        if ((FrameCounter & 0x80) == 0)
                            Cycles = 0;
                        break;
                    case 37281:
                        QuarterFrame();
                        HalfFrame();
                        Cycles = 0;
                        break;
                }
            }
            else if (Region == 1)
            {
                switch (Cycles)
                {
                    case 8313:
                        QuarterFrame();
                        break;
                    case 16627:
                        QuarterFrame();
                        HalfFrame();
                        break;
                    case 24939:
                        QuarterFrame();
                        break;
                    case 33252:
                        if ((FrameCounter & 0x80) == 0)
                            Cycles = 0;
                        break;
                    case 41565:
                        QuarterFrame();
                        HalfFrame();
                        Cycles = 0;
                        break;
                }
            }

            _cyclesSamples += 1.0;
            if (_cyclesSamples >= _cyclesPerSample)
            {
                _cyclesSamples -= _cyclesPerSample;
                int outSquare1 = 0, outSquare2 = 0, outNoise = 0, outDmc = 0;
                float outtriangle = 0;

                if (Square1.Enabled && Square1.Play)
                    outSquare1 = Square1.GetSample();
                if (Square2.Enabled && Square2.Play)
                    outSquare2 = Square2.GetSample();
                if (Triangle.Enabled && Triangle.Play)
                    outtriangle = Triangle.GetSample();
                if (Noise.Enabled && Noise.Play)
                    outNoise = Noise.GetSample();
                if (Dmc.Enabled && Dmc.Play)
                    outDmc = Dmc.GetSample();

                if (!SkipAudio)
                {
                    var pulse = SquareTable[outSquare1 + outSquare2];
                    var tnd = TndTable[(3 * (int)outtriangle) + 2 * outNoise + outDmc];
                    var result = (float)HighPass(pulse + tnd);
                    _lowPassPrev += 0.65 * (result - _lowPassPrev);
                    var output = (float)_lowPassPrev;

                    if (_bufferPos + 1 < _outputBuffer.Length)
                    {
                        _outputBuffer[_bufferPos] = output;
                        _outputBuffer[_bufferPos + 1] = output;
                        _bufferPos += 2;
                    }
                }
            }
        }
    }

    public ReadOnlySpan<float> GetSamples()
    {
        int count = _bufferPos;
        _bufferPos = 0;
        return _outputBuffer.AsSpan(0, count);
    }

    public void ClearSamples()
    {
        _bufferPos = 0;
    }

    private readonly double adjust = 0.9975f;
    private double old = 0, res = 0;
    private double _lowPassPrev;

    private double HighPass(float input)
    {
        double delta = input - old;
        old = input;
        return res = res * adjust + delta;
    }

    private void QuarterFrame()
    {
        Square1.Envelope();
        Square2.Envelope();
        Triangle.Linear();
        Noise.Envelope();
    }

    private void HalfFrame()
    {
        Square1.Length();
        Square1.Sweep();
        Square2.Length();
        Square2.Sweep();
        Triangle.Length();
        Noise.Length();
    }

    public byte Read(int addr)
    {
        switch (addr)
        {
            case 0x4015:
            {
                byte result = 0;
                if (Square1.LengthCounter > 0)
                    result |= 0x01;
                if (Square2.LengthCounter > 0)
                    result |= 0x02;
                if (Triangle.LengthCounter > 0)
                    result |= 0x04;
                if (Noise.LengthCounter > 0)
                    result |= 0x08;
                if (Dmc.LengthValue > 0)
                    result |= 0x10;

                if (IrqEnabled)
                    result |= 0x40;
                IrqEnabled = false;
                return result;
            }
            default:
                return 0xff;
        }
    }

    public void Write(int addr, int value)
    {
        switch (addr)
        {
            case < 0x4004:
                Square1.Write(addr, value);
                break;
            case < 0x4008:
                Square2.Write(addr, value);
                break;
            case < 0x400c:
                Triangle.Write(addr, value);
                break;
            case < 0x4010:
                Noise.Write(addr, value);
                break;
            case < 0x4014:
                Dmc.Write(addr, value);
                break;
            case 0x4015:
            {
                Square1.Enabled = (value & 0x01) != 0;
                Square2.Enabled = (value & 0x02) != 0;
                Triangle.Enabled = (value & 0x04) != 0;
                Noise.Enabled = (value & 0x08) != 0;
                Dmc.Enabled = (value & 0x10) != 0;

                if (!Square1.Enabled)
                    Square1.LengthCounter = 0;
                if (!Square2.Enabled)
                    Square2.LengthCounter = 0;
                if (!Triangle.Enabled)
                    Triangle.LengthCounter = 0;
                if (!Noise.Enabled)
                    Noise.LengthCounter = 0;

                Dmc.OutputLevel = 0;

                if (Dmc.Enabled)
                    Dmc.Write4015(addr, value);
                else
                    Dmc.LengthCounter = 0;

                Status = value;
                break;
            }
            case 0x4017:
            {
                bool prevFiveStep = (FrameCounter & 0x80) != 0;
                FrameCounter = value;

                IrqEnabled = value == 0 && !((value & 0x40) == 0) && !((value & 0x80) == 0);
                
                if ((value & 0x80) != 0 &&!prevFiveStep)
                {
                    Cycles = 0;
                    QuarterFrame();
                    HalfFrame();
                }
                break;
            }
        }
    }

    public void Save(BinaryWriter bw)
    {
        bw.Write(FrameCounter);
        bw.Write(_bufferPos);
        Square1.Save(bw);
        Square2.Save(bw);
        Triangle.Save(bw);
        Noise.Save(bw);
        Dmc.Save(bw);
    }

    public void Load(BinaryReader br)
    {
        FrameCounter = br.ReadInt32();
        _bufferPos = br.ReadInt32();
        Square1.Load(br);
        Square2.Load(br);
        Triangle.Load(br);
        Noise.Load(br);
        Dmc.Load(br);
    }

    public List<RegisterInfo> GetState() =>
    [
        new("4000","Channel 1",""),
        new("0-3","Env Volume",$"{Square1.EnvVolume:X2}"),
        new("4","Env Constant",$"{Square1.ConstVolumeFlag}"),
        new("5","Length Halted",$"{!Square1.LengthEnabled}"),
        new("6-7","Duty",$"{Square1.Position:X2}"),
        new("4001","",""),
        new("0-2","Sweep Shift",$"{Square1.SweepShift:X2}"),
        new("3","Sweep Negate",$"{Square1.SweepNegate:X2}"),
        new("4-6","Sweep Period",$"{Square1.SweepPeriod:X2}"),
        new("7","Sweep Enabled",$"{Square1.SweepEnabled}"),
        new("4002/3","",""),
        new("7","Period",$"{Square1.Frequency:X4}"),
        new("4003","",""),
        new("3-7","Length Counter",$"{Square1.LengthCounter:X4}"),
        new("","Enabled",$"{Square1.Enabled}"),
        new("","Timer",$"{Square1.Timer:X4}"),
        new("","Env Divider",$"{Square1.EnvDivider:X2}"),
        new("","Volume",$"{Square1.EnvCounter:X2}"),
        new("4004","Channel 2",""),
        new("0-3","Env Volume",$"{Square2.EnvVolume:X2}"),
        new("4","Env Constant",$"{Square2.ConstVolumeFlag}"),
        new("5","Length Halted",$"{!Square2.LengthEnabled}"),
        new("6-7","Duty",$"{Square2.Position:X2}"),
        new("4005","",""),
        new("0-2","Sweep Shift",$"{Square2.SweepShift:X2}"),
        new("3","Sweep Negate",$"{Square2.SweepNegate:X2}"),
        new("4-6","Sweep Period",$"{Square2.SweepPeriod:X2}"),
        new("7","Sweep Enabled",$"{Square2.SweepEnabled}"),
        new("4006/7","",""),
        new("0-2","Period",$"{Square2.Frequency:X4}"),
        new("4007","",""),
        new("3-7","Length Counter",$"{Square2.LengthCounter:X4}"),
        new("","Enabled",$"{Square2.Enabled}"),
        new("","Timer",$"{Square2.Timer:X4}"),
        new("","Env Divider",$"{Square2.EnvDivider:X2}"),
        new("","Volume",$"{Square2.EnvCounter:X2}"),
        new("4008","Channel 3",""),
        new("0-6","Linear Counter",$"{Triangle.LinearCounter:X2}"),
        new("7","Length Halted",$"{Triangle.LengthEnabled}"),
        new("400A/B","",""),
        new("0-2","Period",$"{Triangle.Frequency:X4}"),
        new("400B","",""),
        new("3-7","Length Reload",$"{Triangle.LengthCounter:X4}"),
        new("","Frequency",$"{Triangle.Frequency:X4}"),
        new("","Enabled",$"{Triangle.Enabled}"),
        new("","Timer",$"{Triangle.Timer:X4}"),
        new("","Duty Position",$"{Triangle.Position:X2}"),
        new("","Env Divider",$"{Triangle.EnvDivider:X2}"),
        new("","Volume",$"{Triangle.EnvCounter:X2}"),
        new("400C","Noise",""),
        new("0-3","Env Volume",$"{Noise.EnvVolume:X2}"),
        new("4","Env Constant Volume",$"{Noise.ConstVolumeFlag}"),
        new("5","Length Counter",$"{Noise.LengthCounter:X2}"),
        new("400E","",""),
        new("0-3","Env Volume",$"{Noise.PeriodTimer:X4}"),
        new("7","Env Constant Volume",$"{Noise.Mode}"),
        new("400F","",""),
        new("3-7","Length Counter",$"{Noise.LengthCounter:X2}"),
        new("","LSFR",$"{$"{Noise.ShiftReg:X4}"}"),
        new("","Frequency",$"{Noise.Frequency:X4}"),
        new("","Enabled",$"{Noise.Enabled}"),
        new("","Timer",$"{Noise.Timer:X4}"),
        new("","Duty Position",$"{Noise.Position:X2}"),
        new("","Env Divider",$"{Noise.EnvDivider:X2}"),
        new("","Volume",$"{Noise.EnvCounter:X2}"),
        new("4010","Dmc",""),
        new("0-3","Period",$"{Dmc.Frequency:X4}"),
        new("6","Loop",$"{$"{Dmc.Loop}"}"),
        new("7","Irq",$"{$"{Dmc.Irq}"}"),
        new("4011","",""),
        new("","Output",$"{Dmc.OutputLevel:X2}"),
        new("4012","",""),
        new("","Sample Address",$"{$"{Dmc.SampleAddress:X4}"}"),
        new("4013","",""),
        new("","Sample Length",$"{$"{Dmc.SampleLength:X4}"}"),
        new("","Timer",$"{Dmc.Timer:X4}"),
    ];
}