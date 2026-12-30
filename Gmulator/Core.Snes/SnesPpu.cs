using Gmulator.Core.Snes.Sa1;
using Gmulator.Interfaces;
using Gmulator.Shared.LuaScript;
using ImGuiNET;
using Microsoft.VisualBasic;
using System.Collections.Frozen;
using System.Diagnostics;
using System.Drawing;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Gmulator.Core.Snes;

public sealed partial class SnesPpu : ISaveState, IPpu
{
    public int VPos { get => _vPos; private set => _vPos = value; }
    public int HPos => _hPos;
    public ulong Cycles { get => _cycles; private set => _cycles = value; }
    public uint FrameCounter { get => (uint)_frameCounter; private set => _frameCounter = value; }
    public bool FrameReady { get => _frameReady; set => _frameReady = value; }

    #region State
    private int _vPos;
    private int _hPos;
    private ulong _cycles;
    private ulong _frameCounter;
    private bool _frameReady;
    private bool _cgRamToggle;
    private int _prevScrollX;
    private int _currScrollX;
    private bool _vblank;
    private bool _hblank;
    private int _autoJoyCounter;
    private int _mosaicSize;
    private int _scrollXMode7;
    private int _scrollYMode7;
    private bool _flipXMode7;
    private bool _flipYMode7;
    private bool _fill0Mode7;
    private bool _largeMapMode7;
    private int _w1Left;
    private int _w1Right;
    private int _w2Left;
    private int _w2Right;
    private bool _addSub;
    private bool _dirColor;
    private int _prevent;
    private int _clip;
    private int _objTable1;
    private int _objTable2;
    private int _objSize;
    private bool _objPrioRotation;
    private int _objPrioIndex;
    private int _oamAddr;
    private int _interOamAddr;
    private int _brightness;
    private bool _forcedBlank;
    private int _bgMode;
    private bool _mode1Bg3Priority;
    private int _ramAddrLow;
    private int _ramAddrMedium;
    private int _ramAddrHigh;
    private int _multiplyA;
    private int _multiplyB;
    private int _dividend;
    private int _divisor;
    private int _vramAddrIncrease;
    private int _vramAddrRemap;
    private bool _vramAddrMode;
    private int _vramAddr;
    private int _vramLatch;
    private bool _overscanMode;
    private bool _hiResMode;
    private bool _extBgMode;
    private int _m7A; //211B
    private int _m7B; //211C
    private int _m7C; //211D
    private int _m7D; //211E
    private int _m7X; //211F
    private int _m7Y; //2120
    private int _cgAdd; //2121
    private int _cgData; //2122
    private int _colData; //2132
    private int _mpyL; //2134
    private int _mpyM; //2135
    private int _mpyH; //2136
    private int _slhv; //2137
    private int _oamDataRead; //2138
    private int _vmDataLowRead; //2139
    private int _vmDataHighRead; //213A
    private int _cgDataRead; //213B
    private int _ophct; //213C
    private int _opvct; //213D
    private int _stat77; //213E
    private int _stat78; //213F
    private int _nmiTimEn; ///4200
    private int _wrIo; //4201
    private int _hTimeLow; //4207
    private int _hTimeHigh; //4208
    private int _vTimeLow; //4209
    private int _vTimeHigh; //420A
    private int _mdmaEn; //420B
    private int _hdmaEn; //420C
    private int _rdNmi; //4210
    private int _timeUp; //4211
    private int _hvbJoy; //4212
    private int _rdIo; //4213
    private int _joy1L; //4218
    private int _joy1H; //4219
    private int _joy2L; //421A
    private int _joy2H; //421B
    private int _joy3L; //421C
    private int _joy3H; //421D
    private int _joy4L; //421E
    private int _joy4H; //421F
    private bool _counterLatch;
    private bool _ophctLatch;
    private bool _opvctLatch;
    private int _multiplyRes;
    private int[] _bgMapbase = [0, 0, 0, 0];
    private int[] _bgTilebase = [0, 0, 0, 0];
    private int[] _bgScrollX = [0, 0, 0, 0];
    private int[] _bgScrollY = [0, 0, 0, 0];
    private int[] _bgSizeX = [255, 255, 255, 255];
    private int[] _bgSizeY = [255, 255, 255, 255];
    private bool[] _colorMath = new bool[8];
    private bool[] _win1Enabled = new bool[6];
    private bool[] _win1Inverted = new bool[6];
    private bool[] _win2Enabled = new bool[6];
    private bool[] _win2Inverted = new bool[6];
    private int[] _winLogic = [0, 0, 0, 0, 0, 0];
    private bool[] _mainBgs = new bool[5];
    private bool[] _subBgs = new bool[5];
    private bool[] _winMainBgs = new bool[5];
    private bool[] _winSubBgs = new bool[5];
    private bool[] _mosaicEnabled = new bool[4];
    private bool[] _bgCharSize = new bool[4];
    private ushort[] _vram;
    private ushort[] _cram;
    private byte[] _oam;
    private uint[] _screenBuffer;
    #endregion
    public ReadOnlySpan<uint> ScreenBuffer => _screenBuffer;

    private int _cgBuffer;
    private readonly int[] _mainColors = new int[5];
    private readonly int[] _mainPriorities = new int[5];
    private readonly int[] _mainPalette = new int[6];
    private int _mainLayer;
    private readonly int[] _subColors = new int[5];
    private readonly int[] _subPriorities = new int[5];
    private readonly int[] _subPalette = new int[5];
    private int _subLayer;
    private readonly int[] _objSizeWidth = [8, 8, 8, 16, 16, 32, 16, 16, 16, 32, 64, 32, 64, 64, 32, 32];
    private readonly int[] _objSizeHeight = [8, 8, 8, 16, 16, 32, 32, 32, 16, 32, 64, 32, 64, 64, 64, 32];

    private int _spritesPerScanline;

    public int MulDivResult { get => field & 0xffff; private set => field = value & 0xffff; }
    public int MulDivRemainder { get => field & 0xffff; private set => field = value & 0xffff; }
    private int Overscan { get => _overscanMode ? 239 : 224; }
    private bool GetHIrq { get => (_nmiTimEn & 0x10) != 0; }
    private bool GetVIrq { get => (_nmiTimEn & 0x20) != 0; }
    private int GetHTime { get => ((_hTimeLow | _hTimeHigh << 8) & 0x1ff) << 2; }
    private int GetVTime { get => (_vTimeLow | _vTimeHigh << 8) & 0xffff; }
    public bool SkipRender { get; internal set; }

    private SnesSa1 Sa1;
    private SnesGsu Gsu;
    private bool _isSa1Enabled;
    private bool _isGsuEnabled;
    public bool IsSa1Enabled => _isSa1Enabled;

    private Snes Snes;

    public int GetScanline() => VPos;
    public void ProcessHdma() => Dma.HandleHdma();
    private void InitHdma() => Dma.InitHdma();

    public void Division(int value)
    {
        if (value != 0)
        {
            MulDivResult = (ushort)(_dividend / value);
            MulDivRemainder = (ushort)(_dividend % value);
        }
        else
        {
            MulDivResult = 0xffff;
            MulDivRemainder = (ushort)_dividend;
        }
    }
    private readonly int[] _xCoordsMode7;
    private readonly int[] _yCoordsMode7;
    private readonly uint[] _bgPixels;
    private byte _oamLatch;
    private byte _mode7Latch;

    private readonly SpriteData[] _spriteScan;
    private GfxColor Fixed;

    public Action SetNmi;
    public Action SetIRQ;
    public Action AutoJoyRead;
    public Action<int, byte> SetDma;
    private SnesCpu Cpu;
    private SnesApu Apu;
    private SnesDma Dma;
    private readonly uint[] _rgbaLut;
    private readonly uint[] _objColor;
    private readonly uint[] _objPalette;
    private readonly uint[] _objPriority;

    private int _pendindCycles;
    private int _nextEventPos;

    public SnesPpu()
    {
        _screenBuffer = new uint[SnesWidth * SnesHeight];
        _objColor = new uint[256];
        _objPalette = new uint[256];
        _objPriority = new uint[256];
        _spriteScan = new SpriteData[32];

        for (int i = 0; i < _spriteScan.Length; i++)
            _spriteScan[i] = new();

        _vram = new ushort[0x8000];
        _cram = new ushort[0x100];
        _oam = new byte[0x220];
        _bgPixels = new uint[256];
        _xCoordsMode7 = new int[256];
        _yCoordsMode7 = new int[256];

        byte[] _brightnessLut = new byte[512];
        for (int i = 0; i < 512; i++)
        {
            int b = i >> 5;
            int x = i % 32;
            byte v = (byte)(b * x / 15);
            _brightnessLut[i] = (byte)((v << 3) | (v >> 2));
        }

        _rgbaLut = new uint[0x10 * 0x8000];
        for (int i = 0; i < 16; i++)
        {
            int bright = i << 5;
            int table = i << 15;
            for (int c = 0; c < 0x8000; c++)
            {
                int red = _brightnessLut[bright + (c & 0x1f)];
                int green = _brightnessLut[bright + ((c >> 5) & 0x1f)];
                int blue = _brightnessLut[bright + ((c >> 10) & 0x1f)];
                _rgbaLut[table + c] = (uint)red | (uint)(green << 8) | (uint)(blue << 16) | 0xff000000;
            }
        }
    }

    public void SetSnes(Snes snes)
    {
        Snes = snes;
        Cpu = snes.Cpu;
        Apu = snes.Apu;
        Dma = snes.Dma;
        Sa1 = snes.Sa1;
        Gsu = snes.Gsu;
        _isSa1Enabled = Sa1 != null;
        _isGsuEnabled = Gsu != null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AddCycles(int cycles)
    {
        Step(cycles);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void FlushCycles()
    {
        int pending = _pendindCycles & ~1;
        if (pending > 0)
        {
            _pendindCycles &= 1;
            Step(pending);
            if (_isSa1Enabled)
                Sa1.Step(Cycles);
            UpdateNextEventDistance();
        }
    }

    private void UpdateNextEventDistance()
    {
        if (_isGsuEnabled || _autoJoyCounter == 0)
        {
            _nextEventPos = 0;
            return;
        }

        int next = VPos == 240 && (FrameCounter & 1) == 1 ? 1360 : 1364;
        if (HPos == 0)
            next = 0;
        else if (_hPos < 4)
            next = 4;
        else if (_hPos == 4 && !_vblank)
            next = 5;
        else if (_hPos < 536)
            next = 536;
        else if (_hPos < 576)
            next = 576;
        else if (_hPos < 1096)
            next = 1096;
        else if (_hPos < 1136)
            next = 1136;

        _nextEventPos = next;

        if (GetHIrq)
        {
            int target = GetHTime;
            bool isDramRefresh = target >= 536 && target < 576;
            if (!isDramRefresh && (!GetVIrq || VPos == GetVTime) && target > _hPos && target < next)
                next = target;
        }

        _nextEventPos = next;
    }

    public void SetJoy1Low(int v) => _joy1L = v & 0xff;
    public void SetJoy1High(int v) => _joy1H = v & 0xff;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Step(int cycles)
    {
        if (!_isGsuEnabled && !GetHIrq && _autoJoyCounter < 0)
        {
            int h = _hPos;
            int next = h + cycles;
            if ((h > 4 && next < 536) || (h > 576 && next < 1096))
            {
                _hPos = next;
                Cycles += (ulong)cycles;
                return;
            }
        }
        StepSlow(cycles);
    }

    public void StepSlow(int cycles)
    {
        int remaining = cycles;
        ulong totalCycles = Cycles;
        bool hIrq = GetHIrq;
        bool vIrq = GetVIrq;
        int hTarget = GetHTime;
        int vTarget = GetVTime;
        int irqState = (hIrq ? 1 : 0) | (vIrq ? 2 : 0);
        int overscan = Overscan;
        bool isDramRefresh = hTarget >= 536 && hTarget < 576;
        int length = VPos == 240 && (FrameCounter & 1) == 1 ? 1360 : 1364;

        while (remaining > 0)
        {
            if (_hPos < 4 || _hPos >= 1096)
            {
                _hblank = true;
                _hvbJoy |= 0x40;
            }
            else if (_hPos == 4 && !_vblank)
            {
                _hblank = false;
                _hvbJoy &= ~0x40;
            }

            switch (irqState)
            {
                case 1:
                    if (!isDramRefresh && _hPos == hTarget)
                    {
                        SetIRQ();
                        _timeUp = 0x80;
                    }
                    break;
                case 2:
                    if (VPos == vTarget && _hPos == 0)
                    {
                        SetIRQ();
                        _timeUp = 0x80;
                    }
                    break;
                case 3:
                    if (!isDramRefresh && _hPos == hTarget && VPos == vTarget)
                    {
                        SetIRQ();
                        _timeUp = 0x80;
                    }
                    break;
            }

            if (_hPos == 0)
            {
                if (VPos == 0)
                    InitHdma();

                if (VPos < overscan)
                {
                    _hvbJoy &= 0x3f;
                    _hblank = false;
                    _oamAddr = _interOamAddr;
                }
                else if (VPos == overscan)
                {
                    if (_isSa1Enabled)
                        Sa1.Step(totalCycles);
                    if (_isGsuEnabled && Snes.DbgState != DebugState.StepGsu)
                        Gsu.Step(totalCycles);

                    Apu.Step(totalCycles);

                    _hblank = true;
                    _vblank = true;
                    _hvbJoy |= 0xc0;
                    _rdNmi |= 0x80;

                    if ((_nmiTimEn & 0x80) != 0)
                        SetNmi();

                    if ((_nmiTimEn & 0x01) != 0)
                    {
                        AutoJoyRead();
                        _hvbJoy |= 0x41;
                        _autoJoyCounter = 1056;
                    }
                }
            }
            else if (_hPos == 1096)
            {
                if (VPos < overscan && VPos != 0 && !SkipRender)
                {
                    Render(VPos);
                }
            }
            else if (_hPos == 1136)
            {
                if (!_vblank)
                {
                    ProcessHdma();
                }
            }

            int nextHPos = length;
            if (_hPos < 4)
                nextHPos = 4;
            else if (_hPos < 536)
                nextHPos = 536;
            else if (_hPos < 576)
                nextHPos = 576;
            else if (_hPos < 1096)
                nextHPos = 1096;
            else if (_hPos < 1136)
                nextHPos = 1136;

            if (!isDramRefresh && (irqState == 1 || (irqState == 3 && VPos == vTarget)) && hTarget > _hPos && hTarget < nextHPos)
                nextHPos = hTarget;

            int step = nextHPos - _hPos;
            if (step > remaining)
                step = remaining;

            totalCycles += (ulong)step;
            remaining -= step;

            if (_autoJoyCounter >= 0)
            {
                _autoJoyCounter -= step >> 1;
                if (_autoJoyCounter < 0)
                    _hvbJoy &= 0xfe;
            }

            _hPos += step;

            if (_hPos == 536)
            {
                if (isDramRefresh && (irqState == 1 || (irqState == 3 && VPos == vTarget)))
                {
                    SetIRQ();
                    _timeUp = 0x80;
                }
            }

            if (_hPos >= length)
            {
                if ((VPos & 3) == 0)
                {
                    if (_isSa1Enabled)
                        Sa1.Step(totalCycles);

                    if (_isGsuEnabled && Snes.DbgState != DebugState.StepGsu)
                        Gsu.Step(totalCycles);
                }

                _hblank = false;
                _hvbJoy &= ~0x40;
                _hPos -= length;

                if (++VPos >= 262)
                {
                    VPos = 0;
                    _vblank = false;
                    _rdNmi &= 0x7f;
                    FrameReady = true;
                    FrameCounter++;

                    if (!_forcedBlank && !SkipRender)
                        EvaluateSprites(0);
                }
                length = VPos == 240 && (FrameCounter & 1) == 1 ? 1360 : 1364;
            }
        }

        Cycles = totalCycles;
    }

    public void Render(int y)
    {
        if (_forcedBlank)
        {
            _screenBuffer.AsSpan(y * 256, 256).Fill(0xff000000u);
            return;
        }

        int bright = _brightness << 15;
        bool isMode7 = _bgMode == 7;

        EvaluateSprites(y);

        Span<bool> bgWindow = stackalloc bool[256];
        if (_win1Enabled[5] || _win2Enabled[5])
        {
            for (int x = 0; x < 256; x++)
                bgWindow[x] = GetWindow(5, x);
        }

        Span<bool> objWindow = stackalloc bool[256];
        if ((_winMainBgs[4] || _winSubBgs[4]) && (_win1Enabled[4] || _win2Enabled[4]))
        {
            for (int x = 0; x < 256; x++)
                objWindow[x] = GetWindow(4, x);
        }

        Span<uint> _lineColors = _screenBuffer.AsSpan(y * 256, 256);

        Span<int> bpp = Bpp[_bgMode];
        int mainColor, subColor;

        if (isMode7)
            InitCoordsMode7(y);

        int[][] layerArr = _layersPriority[_bgMode];

        bool isExt = (_bgMode == 1 && _mode1Bg3Priority) || (_bgMode == 7 && _extBgMode);
        int offset = isExt ? 1 : 0;
        int stride = (_bgMode == 1 || _bgMode == 7) ? 2 : 1;

        int[] layer0 = layerArr[offset];
        int[] layer1 = layerArr[offset + stride];
        int prioLength = layerArr[offset].Length;
        ushort cram = MemoryMarshal.GetArrayDataReference(_cram);
        ref int loRef = ref MemoryMarshal.GetArrayDataReference(layer0);
        ref int l1Ref = ref MemoryMarshal.GetArrayDataReference(layer1);
        ref int colorsRef = ref MemoryMarshal.GetArrayDataReference(_mainColors);
        ref int prioritiesRef = ref MemoryMarshal.GetArrayDataReference(_mainPriorities);
        ref int subColorsRef = ref MemoryMarshal.GetArrayDataReference(_subColors);
        ref int subPrioritiesRef = ref MemoryMarshal.GetArrayDataReference(_subPriorities);
        ref uint line = ref MemoryMarshal.GetReference(_lineColors);
        ref uint rgba = ref MemoryMarshal.GetArrayDataReference(_rgbaLut);

        int baseHalf = _colorMath[6] ? 1 : 0;

        for (int x = 0; x < 256; x++)
        {
            if (_bgMode < 7)
                RenderMode(x, y, bpp);
            else
                RenderMode7(x);

            RenderSprites(x, objWindow[x]);

            bool clip = _clip switch
            {
                1 => !bgWindow[x],
                2 => bgWindow[x],
                3 => true,
                _ => false
            };

            mainColor = GetPriority(ref loRef, ref l1Ref, ref colorsRef, ref prioritiesRef, prioLength, cram, out int mainLayer);

            int half = baseHalf;
            if (clip)
            {
                mainColor = 0;
                half = 0;
            }

            bool mathEnabled = GetMathEnabled(mainLayer, _mainPalette[mainLayer], bgWindow[x]);
            if (mathEnabled)
            {
                if (_addSub)
                {
                    subColor = GetPriority(ref loRef, ref l1Ref, ref subColorsRef, ref subPrioritiesRef, prioLength, cram, out int subLayer);
                    if (subLayer == 5)
                    {
                        subColor = Fixed.Color;
                        half = 0;
                    }
                }
                else
                    subColor = Fixed.Color;

                int mainRed = mainColor & 0x1f;
                int mainGreen = (mainColor >> 5) & 0x1f;
                int mainBlue = (mainColor >> 10) & 0x1f;

                int subRed = subColor & 0x1f;
                int subGreen = (subColor >> 5) & 0x1f;
                int subBlue = (subColor >> 10) & 0x1f;

                if (!_colorMath[7])
                {
                    mainRed = Math.Min(0x1f, mainRed + subRed) >> half;
                    mainGreen = Math.Min(0x1f, mainGreen + subGreen) >> half;
                    mainBlue = Math.Min(0x1f, mainBlue + subBlue) >> half;
                }
                else
                {
                    mainRed = Math.Max(0, mainRed - subRed) >> half;
                    mainGreen = Math.Max(0, mainGreen - subGreen) >> half;
                    mainBlue = Math.Max(0, mainBlue - subBlue) >> half;
                }

                mainColor = mainRed | mainGreen << 5 | mainBlue << 10;
            }

            Unsafe.Add(ref line, x) = Unsafe.Add(ref rgba, bright + (mainColor & 0x7fff));
        }
    }

    private void RenderMode(int x, int y, Span<int> bpp)
    {
        ref ushort vram = ref MemoryMarshal.GetArrayDataReference(_vram);
        ref ushort cram = ref MemoryMarshal.GetArrayDataReference(_cram);

        for (int i = 0; i < bpp.Length; i++)
        {
            int paletteOffset = _bgMode == 0 ? i * 32 : 0;

            _mainColors[i] = 0;
            _subColors[i] = 0;
            _mainPriorities[i] = 0;
            _subPriorities[i] = 0;

            bool mainEnabled = _mainBgs[i] && !(_winMainBgs[i] && GetWindow(i, x));
            bool subEnabled = _subBgs[i] && !(_winSubBgs[i] && GetWindow(i, x));

            if (!mainEnabled && !subEnabled)
                continue;

            int sx = x + _bgScrollX[i];
            int sy = y + _bgScrollY[i];

            if (_mosaicEnabled[i] && _mosaicSize != 0)
            {
                sx -= x % _mosaicSize;
                sy -= y % _mosaicSize;
            }

            sx &= 0xffff;
            sy &= 0xffff;

            if (_bgMode == 2 && i < 2 && x >= 8)
            {
                int xOff = x + (_bgScrollX[i] & 7);
                int hOff = GetMode2Tile(xOff - 8 + (_bgScrollX[2] & ~7), _bgScrollY[2], _bgMapbase[2]);
                int vOff = GetMode2Tile(xOff - 8 + (_bgScrollX[2] & ~7), _bgScrollY[2] + 8, _bgMapbase[2]);
                var bit = i == 0 ? 0x2000 : 0x4000;
                if ((hOff & bit) != 0)
                    sx = xOff + (hOff & ~7) & 0x3ff;
                if ((vOff & bit) != 0)
                    sy = (y + vOff) & 0x3ff;
            }

            int shift = _bgCharSize[i] ? 4 : 3;
            int col = sx >> 3;
            int row = sy >> shift;

            if (_bgCharSize[i])
                col >>= 1;

            int mapaddr = _bgMapbase[i] + ((row & 0x1f) << 5) + (col & 0x1f);
            mapaddr += _bgSizeX[i] == 0x1ff ? ((col & 0x20) << 5) : 0;
            mapaddr += _bgSizeY[i] == 0x1ff ? ((row & 0x20) << (_bgSizeX[i] == 0x1ff ? 6 : 5)) : 0;
            mapaddr &= 0x7fff;
            var color = GetColor(sx, sy, mapaddr, _bgTilebase[i], _bgCharSize[i], bpp[i], paletteOffset, ref vram, ref cram, out int pixel);

            if (pixel != 0)
            {
                if (mainEnabled)
                {
                    _mainColors[i] = color | 0x8000;
                    _mainPalette[i] = pixel;
                    _mainPriorities[i] = (_vram[mapaddr] >> 13) & 1;
                    _mainLayer = i;
                }

                if (subEnabled)
                {
                    _subColors[i] = color | 0x8000;
                    _subPalette[i] = pixel;
                    _subPriorities[i] = (_vram[mapaddr] >> 13) & 1;
                    _subLayer = i;
                }
            }
        }
    }

    private void RenderMode7(int x)
    {
        int fx = _flipXMode7 ? 255 - x : x;
        var ox = _xCoordsMode7[fx] >> 8;
        var oy = _yCoordsMode7[fx] >> 8;

        ref ushort vram = ref MemoryMarshal.GetArrayDataReference(_vram);
        ref ushort cram = ref MemoryMarshal.GetArrayDataReference(_cram);

        bool transparent = false;
        bool tile0 = false;
        if (_largeMapMode7 && (ox < 0 || oy < 0 || ox >= 1024 || oy >= 1024))
        {
            if (_fill0Mode7)
                tile0 = true;
            else
                transparent = true;
        }

        int mapaddr = (((oy & 0x3ff) >> 3) * 128 + ((ox & 0x3ff) >> 3)) & 0x7fff;

        for (int i = 0; i < 2; i++)
        {
            _mainColors[i] = 0;
            _mainPalette[i] = 0;
            _mainPriorities[i] = 0;
            _subColors[i] = 0;
            _subPriorities[i] = 0;

            if (transparent)
                continue;

            bool mainEnabled = _mainBgs[i] && !(_winMainBgs[i] && GetWindow(i, x));
            bool subEnabled = _subBgs[i] && !(_winSubBgs[i] && GetWindow(i, x));

            if (!mainEnabled && !subEnabled)
                continue;

            int pixel;
            if (tile0)
                pixel = Unsafe.Add(ref vram, ((oy & 7) << 3) + (ox & 7)) >> 8;
            else
                GetColor(ox, oy, mapaddr, _bgTilebase[i], true, 8, 0, ref vram, ref cram, out pixel);

            int priority = 0;
            if (i == 1)
            {
                priority = (pixel >> 7) & 1;
                pixel &= 0x7f;
            }

            if (pixel != 0)
            {
                ushort color = _cram[pixel];

                if (mainEnabled)
                {
                    _mainColors[i] = color | 0x8000;
                    _mainPriorities[i] = priority;
                    _mainLayer = i;
                }

                if (subEnabled)
                {
                    _subColors[i] = color | 0x8000;
                    _subPriorities[i] = priority;
                    _subLayer = i;
                }
            }
        }
    }

    private void InitCoordsMode7(int y)
    {
        int ry = _flipYMode7 ? 255 - y : y;
        var hx = (short)(_scrollXMode7 << 3) >> 3;
        var hy = (short)(_scrollYMode7 << 3) >> 3;
        int cx = (short)(_m7X << 3) >> 3;
        int cy = (short)(_m7Y << 3) >> 3;
        int dx = hx - cx;
        int dy = hy - cy;
        int ch = (dx & 0x2000) != 0 ? dx | ~0x3ff : dx & 0x3ff;
        int cv = (dy & 0x2000) != 0 ? dy | ~0x3ff : dy & 0x3ff;
        int sx = ((short)_m7A * ch & ~63) + (((short)_m7B * cv) & ~63) + ((short)_m7B * ry & ~63) + (cx << 8);
        int sy = (((short)_m7C * ch) & ~63) + (((short)_m7D * cv) & ~63) + ((short)_m7D * ry & ~63) + (cy << 8);
        for (int x = 0; x < 256; x++)
        {
            _xCoordsMode7[x] = sx + (short)_m7A * x;
            _yCoordsMode7[x] = sy + (short)_m7C * x;
        }
    }

    private void RenderSprites(int x, bool window)
    {
        _mainColors[4] = 0;
        _subColors[4] = 0;
        _mainPriorities[4] = 0;
        _subPriorities[4] = 0;

        int objColor = (int)Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_objColor), x);
        if (objColor != 0)
        {
            bool main = _mainBgs[4] && !(_winMainBgs[4] && window);
            bool sub = _subBgs[4] && !(_winSubBgs[4] && window);

            if (main)
            {
                Unsafe.Add(ref _mainColors[4], 0) = (int)Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_objColor), x);
                Unsafe.Add(ref _mainPalette[4], 0) = (int)Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_objPalette), x);
                Unsafe.Add(ref _mainPriorities[4], 0) = (int)Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_objPriority), x);
            }

            if (sub)
            {
                Unsafe.Add(ref _subColors[4], 0) = (int)Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_objColor), x);
                Unsafe.Add(ref _subPalette[4], 0) = (int)Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_objPalette), x);
                Unsafe.Add(ref _subPriorities[4], 0) = (int)Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_objPriority), x);
            }
        }
    }

    private void EvaluateSprites(int y)
    {
        Array.Clear(_objColor);

        if (!_mainBgs[4] && !_subBgs[4])
        {
            _spritesPerScanline = 0;
            return;
        }

        ref byte oam = ref MemoryMarshal.GetArrayDataReference(_oam);
        ref ushort vram = ref MemoryMarshal.GetArrayDataReference(_vram);
        ref ushort cram = ref MemoryMarshal.GetArrayDataReference(_cram);
        ref uint objColor = ref MemoryMarshal.GetArrayDataReference(_objColor);
        ref uint objPalette = ref MemoryMarshal.GetArrayDataReference(_objPalette);
        ref uint objPriority = ref MemoryMarshal.GetArrayDataReference(_objPriority);

        int count = _spritesPerScanline = 0;
        int number = _objPrioRotation ? (_interOamAddr & 0x1fc) / 4 : 0;
        int objSize = _objSize;

        for (int i = 0; i < 128; i++)
        {
            int idx = number << 2;
            var v = Unsafe.Add(ref oam, 0x200 + (number >> 2));
            var t = v >> ((number << 1) & 6);
            int sy = Unsafe.Add(ref oam, idx + 1);
            int yp = y - sy - 1;
            int size = (objSize | ((t & 2) << 2)) & 0xf;

            int height = _objSizeHeight[size];

            if (yp >= 0 && yp < height || sy + height > 255 && y < (sy + height & 0xff))
            {
                int width = _objSizeWidth[size];
                byte attrib = Unsafe.Add(ref oam, idx + 3);
                ref var sprite = ref _spriteScan[count];
                sprite.X = (t & 1) * -256 + Unsafe.Add(ref oam, number * 4);
                sprite.Y = sy + 1;
                sprite.Tile = Unsafe.Add(ref oam, number * 4 + 2);
                sprite.Attrib = attrib;
                sprite.Priority = (attrib >> 4) & 3;
                sprite.Width = width;
                sprite.Height = height;
                sprite.Id = number;

                if (++count > 31)
                    break;
            }
            number = (number + 1) & 0x7f;
        }
        _spritesPerScanline = count;

        for (int i = count - 1; i >= 0; i--)
        {
            ref var s = ref _spriteScan[i];
            if (s.Y == 224 || s.X <= -s.Width | s.X >= 256)
                continue;

            int attrib = s.Attrib;
            int baseaddr = _objTable1 + ((s.Attrib & 1) != 0 ? _objTable2 : 0);
            int tile = s.Tile;
            int sprWidth = s.Width;
            int sprX = s.X;
            int palbase = 0x80 + ((attrib & 0x0e) << 3);
            bool flipX = (s.Attrib & 0x40) != 0;

            byte fy = (byte)(y - s.Y);
            if ((s.Attrib & 0x80) != 0)
                fy = (byte)(s.Height - fy - 1);

            int rowaddr = baseaddr + (fy & 7) + ((fy >> 3) << 8);

            int start = Math.Max(sprX, 0);
            int end = Math.Min(sprX + sprWidth, 256);

            int lastSubTile = -1;
            ushort b0 = 0, b1 = 0;

            for (int x = start; x < end; x++)
            {
                int fx = x - sprX;
                if (flipX)
                    fx = sprWidth - fx - 1;

                int subTile = fx >> 3;
                if (subTile != lastSubTile)
                {
                    lastSubTile = subTile;
                    int spraddr = rowaddr + ((tile + (fx >> 3)) << 4);
                    b0 = Unsafe.Add(ref vram, spraddr & 0x7fff);
                    b1 = Unsafe.Add(ref vram, (spraddr + 8) & 0x7fff);
                }

                int bit = 7 - (fx & 7);
                int s0 = b0 >> bit;
                int s1 = b1 >> bit;

                int colorid = (s0 & 1) | ((s0 >> 7) & 2) | ((s1 & 1) << 2) | ((s1 >> 5) & 8);

                if (colorid != 0)
                {
                    int palette = (palbase + colorid) & 0xff;
                    Unsafe.Add(ref objColor, x) = (uint)(Unsafe.Add(ref cram, palette) | 0x8000);
                    Unsafe.Add(ref objPalette, x) = (uint)palette;
                    Unsafe.Add(ref objPriority, x) = (uint)s.Priority;
                }
            }
        }
    }

    private bool GetWindow(int i, int x)
    {
        bool win1 = _win1Enabled[i];
        bool win2 = _win2Enabled[i];
        if (!win1 && !win2)
            return false;

        bool w1 = (x >= _w1Left && x <= _w1Right) ^ _win1Inverted[i];
        bool w2 = (x >= _w2Left && x <= _w2Right) ^ _win2Inverted[i];

        if (win1 && !win2)
            return w1;
        if (!win1 && win2)
            return w2;

        return _winLogic[i] switch
        {
            0 => w1 || w2,
            1 => w1 && w2,
            2 => w1 != w2,
            3 => w1 == w2,
            _ => false
        };
    }

    private bool GetMathEnabled(int layer, int palette, bool window)
    {
        if (_prevent == 3)
            return false;
        if (_prevent == 1 && !window)
            return false;
        else if (_prevent == 2 && window)
            return false;

        return _colorMath[layer] && (layer != 4 || palette >= 0xc0);
    }

    private static int GetPriority(ref int l0Ref, ref int l1Ref, ref int colorsRef, ref int prioritiesRef, int length, ushort backdrop, out int layer)
    {
        for (int i = 0; i < length; i++)
        {
            int currLayer = Unsafe.Add(ref l0Ref, i);
            int color = Unsafe.Add(ref colorsRef, currLayer);
            if ((color & 0x8000) != 0 && Unsafe.Add(ref prioritiesRef, currLayer) == Unsafe.Add(ref l1Ref, i))
            {
                layer = currLayer;
                return color & 0x7fff;
            }
        }

        layer = 5;
        return backdrop;
    }

    private int GetColor(int sx, int sy, int mapaddr, int tilebase, bool bigchar,
        int bpp, int paloff, ref ushort vram, ref ushort cram, out int pixel)
    {
        ushort value = Unsafe.Add(ref vram, mapaddr & 0x7fff);

        if (_bgMode < 7)
        {
            int flipx = (value >> 14) & 1;
            int flipy = (value >> 15) & 1;
            int fineX = (sx & 7) ^ ((flipx ^ 1) * 7);
            int fineY = (sy & 7) ^ (flipy * 7);
            int tileid = value & 0x3ff;

            if (bigchar)
            {
                tileid += ((sx >> 3) & 1) ^ flipx;
                tileid += (((sy >> 3) & 1) ^ flipy) << 4;
            }

            int tileAddress = tilebase + (tileid * bpp << 2) + fineY;
            pixel = GetPixel(tileAddress, fineX, bpp, ref vram);
            if (pixel == 0)
                return 0;

            if (bpp < 8)
            {
                int palid = (value >> 10) & 7;
                pixel = paloff + (palid << bpp) + pixel;
            }
            ushort color = Unsafe.Add(ref cram, pixel & 0xff);
            return color;
        }
        else
        {
            int tileid = value & 0xff;
            int tileAddr = ((tileid << 6) + ((sy & 7) << 3) + (sx & 7)) & 0x7fff;
            pixel = Unsafe.Add(ref vram, tileAddr) >> 8;
            if (pixel == 0)
                return 0;

            return Unsafe.Add(ref cram, pixel & 0xff);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetMode2Tile(int x, int y, int mapaddr)
    {
        int shift = _bgCharSize[2] ? 4 : 3;
        int col = x >> shift;
        int row = y >> shift;
        int offset = (row & 0x1f) << 5 | (col & 0x1f) |
            ((row & 0x20) << 5) |
            ((col & 0x20) << 6);
        ref ushort vram = ref MemoryMarshal.GetArrayDataReference(_vram);
        return Unsafe.Add(ref vram, (mapaddr + offset) & 0x7fff);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int GetPixel(int tileAddr, int fx, int bpp, ref ushort vram)
    {
        ushort b0 = Unsafe.Add(ref vram, tileAddr & 0x7fff);
        int s0 = b0 >> fx;
        int color = (s0 & 1) | ((s0 >> 7) & 2);
        if (bpp == 2)
            return color;

        ushort b1 = Unsafe.Add(ref vram, (tileAddr + 8) & 0x7fff);
        int s1 = b1 >> fx;
        color |= ((s1 & 1) << 2) | ((s1 >> 5) & 8);
        if (bpp == 4)
            return color;

        ushort b2 = Unsafe.Add(ref vram, (tileAddr + 16) & 0x7fff);
        ushort b3 = Unsafe.Add(ref vram, (tileAddr + 24) & 0x7fff);
        int s2 = b2 >> fx;
        int s3 = b3 >> fx;
        color |= ((s2 & 1) << 4) | ((s2 >> 3) & 0x20);
        color |= ((s3 & 1) << 6) | ((s3 >> 1) & 0x80);

        return color;
    }

    public int ReadByte(int addr)
    {
        int a = addr >> 1;
        if ((addr & 1) == 0)
            return (byte)_vram[a & 0x7fff];
        else
            return (byte)(_vram[a & 0x7fff] >> 8);
    }

    public void WriteByte(int addr, int value)
    {
        int off = addr >> 1;
        if ((addr & 1) == 0)
            _vram[off] = (ushort)((_vram[off] & 0xff00) | value);
        else
            _vram[off] = (ushort)((_vram[off] & 0x00ff) | value << 8);
    }

    private int GetVramRemap()
    {
        var a = _vramAddr & 0x7fff;
        return _vramAddrRemap switch
        {
            1 => (a & 0xff00) | (a & 0xe0) >> 5 | (a & 0x1f) << 3,
            2 => (a & 0xfe00) | (a & 0x1c0) >> 6 | (a & 0x3f) << 3,
            3 => (a & 0xfc00) | (a & 0x380) >> 7 | (a & 0x7f) << 3,
            _ => a,
        };
    }

    public byte ReadVram(int a)
    {
        if ((a & 1) == 0)
            return (byte)_vram[a >> 1];
        else
            return (byte)(_vram[a >> 1] >> 8);
    }

    public void WriteVram(int a, int v)
    {
        if ((a & 1) == 0)
        {
            var s = _vram[a >> 1];
            _vram[a >> 1] = (ushort)(s & 0xff00 | v);
        }
        else
        {
            var s = _vram[a >> 1];
            _vram[a >> 1] = (ushort)(s & 0x00ff | v << 8);
        }
    }

    public int ReadOram(int addr) => _oam[addr];
    public void WriteOram(int addr, int value) => _oam[addr] = (byte)value;

    public int ReadCram(int addr)
    {
        if ((addr & 1) == 0)
            return (byte)_cram[addr >> 1];
        else
            return (byte)(_cram[addr >> 1] >> 8);
    }

    public void WriteCram(int addr, int value)
    {
        if ((addr & 1) == 0)
            _cram[addr & 0xff] = (ushort)value;
        else
        {
            var s = _cram[addr >> 1];
            _cram[addr >> 1] = (ushort)(s & 0x00ff | value << 8);
        }
    }

    public void Reset()
    {
        VPos = 0;
        _hPos = 0;
        Cycles = 0;
        _vram = new ushort[0x8000];
        _cram = new ushort[0x100];
        _oam = new byte[0x220];
        _vramAddr = 0;
        _vramLatch = 0;
        _cgData = 0;
        _hTimeHigh = 0x01; _hTimeLow = 0xff;
        _vTimeHigh = 0x01; _vTimeLow = 0xff;
        _dividend = 0xffff;
        _multiplyA = 0xff; _multiplyB = 0xff;
        _wrIo = 0xff;
        _hvbJoy = 0x02;
        Array.Fill(_screenBuffer, 0xff000000);
        UpdateNextEventDistance();
    }

    private readonly int[][][] _layersPriority =
    [
       [ [4, 0, 1, 4, 0, 1, 4, 2, 3, 4, 2, 3],
         [3, 1, 1, 2, 0, 0, 1, 1, 1, 0, 0, 0] ],

       [ [4, 0, 1, 4, 0, 1, 4, 2, 4, 2], [2, 4, 0, 1, 4, 0, 1, 4, 4, 2],
         [3, 1, 1, 2, 0, 0, 1, 1, 0, 0], [1, 3, 1, 1, 2, 0, 0, 1, 0, 0] ],

       [ [4, 0, 4, 1, 4, 0, 4, 1],
         [3, 1, 2, 1, 1, 0, 0, 0] ],

       [ [4, 0, 4, 1, 4, 0, 4, 1],
         [3, 1, 2, 1, 1, 0, 0, 0] ],

       [ [4, 0, 4, 1, 4, 0, 4, 1],
         [3, 1, 2, 1, 1, 0, 0, 0] ],

       [ [4, 0, 4, 1, 4, 0, 4, 1],
         [3, 1, 2, 1, 1, 0, 0, 0] ],

       [ [4, 0, 4, 4, 0, 4],
         [3, 1, 2, 1, 0, 0] ],

       [ [4, 4, 1, 4, 0, 4, 1], [4, 4, 1, 4, 0, 4, 1],
         [3, 2, 1, 1, 0, 0, 0], [3, 2, 1, 1, 0, 0, 0] ],
    ];

    private readonly int[][] Bpp =
    [
       [2, 2, 2, 2],
       [4, 4, 2],
       [4, 4],
       [8, 4],
       [8, 2],
       [4, 2],
       [4],
       [8],
    ];

    public struct SpriteData
    {
        public int X;
        public int Y;
        public int Tile;
        public int Attrib;
        public int Priority;
        public int Width;
        public int Height;
        public int Id;

        public SpriteData() { }
    }

    private struct GfxColor(int color, int priority, int layer)
    {
        public int Color = color;
        public int Palette = 0;
        public int Priority = priority;
        public int Layer = layer;
    }

    public void Save(BinaryWriter bw)
    {
        bw.Write(_vPos); bw.Write(_hPos);
        bw.Write(_cycles); bw.Write(_frameCounter);
        bw.Write(_frameReady); bw.Write(_cgRamToggle);
        bw.Write(_prevScrollX); bw.Write(_currScrollX);
        bw.Write(_vblank); bw.Write(_hblank);
        bw.Write(_autoJoyCounter); bw.Write(_mosaicSize);
        bw.Write(_scrollXMode7); bw.Write(_scrollYMode7);
        bw.Write(_flipXMode7); bw.Write(_flipYMode7);
        bw.Write(_fill0Mode7); bw.Write(_largeMapMode7);
        bw.Write(_w1Left); bw.Write(_w1Right);
        bw.Write(_w2Left); bw.Write(_w2Right);
        bw.Write(_addSub); bw.Write(_dirColor);
        bw.Write(_prevent); bw.Write(_clip);
        bw.Write(_objTable1); bw.Write(_objTable2);
        bw.Write(_objSize); bw.Write(_objPrioRotation);
        bw.Write(_objPrioIndex); bw.Write(_oamAddr);
        bw.Write(_interOamAddr); bw.Write(_brightness);
        bw.Write(_forcedBlank); bw.Write(_bgMode);
        bw.Write(_mode1Bg3Priority); bw.Write(_ramAddrLow);
        bw.Write(_ramAddrMedium); bw.Write(_ramAddrHigh);
        bw.Write(_multiplyA); bw.Write(_multiplyB);
        bw.Write(_dividend); bw.Write(_divisor);
        bw.Write(_vramAddrIncrease); bw.Write(_vramAddrRemap);
        bw.Write(_vramAddrMode); bw.Write(_vramAddr);
        bw.Write(_vramLatch); bw.Write(_overscanMode);
        bw.Write(_hiResMode); bw.Write(_extBgMode);
        bw.Write(_m7A); bw.Write(_m7B);
        bw.Write(_m7C); bw.Write(_m7D);
        bw.Write(_m7X); bw.Write(_m7Y);
        bw.Write(_cgAdd); bw.Write(_cgData);
        bw.Write(_colData); bw.Write(_mpyL);
        bw.Write(_mpyM); bw.Write(_mpyH);
        bw.Write(_slhv); bw.Write(_oamDataRead);
        bw.Write(_vmDataLowRead); bw.Write(_vmDataHighRead);
        bw.Write(_cgDataRead); bw.Write(_ophct);
        bw.Write(_opvct); bw.Write(_stat77);
        bw.Write(_stat78); bw.Write(_nmiTimEn);
        bw.Write(_wrIo); bw.Write(_hTimeLow);
        bw.Write(_hTimeHigh); bw.Write(_vTimeLow);
        bw.Write(_vTimeHigh); bw.Write(_mdmaEn);
        bw.Write(_hdmaEn); bw.Write(_rdNmi);
        bw.Write(_timeUp); bw.Write(_hvbJoy);
        bw.Write(_rdIo); bw.Write(_joy1L);
        bw.Write(_joy1H); bw.Write(_joy2L);
        bw.Write(_joy2H); bw.Write(_joy3L);
        bw.Write(_joy3H); bw.Write(_joy4L);
        bw.Write(_joy4H); bw.Write(_counterLatch);
        bw.Write(_ophctLatch); bw.Write(_opvctLatch);
        bw.Write(_multiplyRes); WriteArray(bw, _bgMapbase);
        WriteArray(bw, _bgTilebase); WriteArray(bw, _bgScrollX);
        WriteArray(bw, _bgScrollY); WriteArray(bw, _bgSizeX);
        WriteArray(bw, _bgSizeY); WriteArray(bw, _colorMath);
        WriteArray(bw, _win1Enabled); WriteArray(bw, _win1Inverted);
        WriteArray(bw, _win2Enabled); WriteArray(bw, _win2Inverted);
        WriteArray(bw, _winLogic); WriteArray(bw, _mainBgs);
        WriteArray(bw, _subBgs); WriteArray(bw, _winMainBgs);
        WriteArray(bw, _winSubBgs); WriteArray(bw, _mosaicEnabled);
        WriteArray(bw, _bgCharSize); WriteArray(bw, _vram);
        WriteArray(bw, _cram); WriteArray(bw, _oam);
        WriteArray(bw, _screenBuffer);
    }

    public void Load(BinaryReader br)
    {
        _vPos = br.ReadInt32(); _hPos = br.ReadInt32();
        _cycles = br.ReadUInt64(); _frameCounter = br.ReadUInt64();
        _frameReady = br.ReadBoolean(); _cgRamToggle = br.ReadBoolean();
        _prevScrollX = br.ReadInt32(); _currScrollX = br.ReadInt32();
        _vblank = br.ReadBoolean(); _hblank = br.ReadBoolean();
        _autoJoyCounter = br.ReadInt32(); _mosaicSize = br.ReadInt32();
        _scrollXMode7 = br.ReadInt32(); _scrollYMode7 = br.ReadInt32();
        _flipXMode7 = br.ReadBoolean(); _flipYMode7 = br.ReadBoolean();
        _fill0Mode7 = br.ReadBoolean(); _largeMapMode7 = br.ReadBoolean();
        _w1Left = br.ReadInt32(); _w1Right = br.ReadInt32();
        _w2Left = br.ReadInt32(); _w2Right = br.ReadInt32();
        _addSub = br.ReadBoolean(); _dirColor = br.ReadBoolean();
        _prevent = br.ReadInt32(); _clip = br.ReadInt32();
        _objTable1 = br.ReadInt32(); _objTable2 = br.ReadInt32();
        _objSize = br.ReadInt32(); _objPrioRotation = br.ReadBoolean();
        _objPrioIndex = br.ReadInt32(); _oamAddr = br.ReadInt32();
        _interOamAddr = br.ReadInt32(); _brightness = br.ReadInt32();
        _forcedBlank = br.ReadBoolean(); _bgMode = br.ReadInt32();
        _mode1Bg3Priority = br.ReadBoolean(); _ramAddrLow = br.ReadInt32();
        _ramAddrMedium = br.ReadInt32(); _ramAddrHigh = br.ReadInt32();
        _multiplyA = br.ReadInt32(); _multiplyB = br.ReadInt32();
        _dividend = br.ReadInt32(); _divisor = br.ReadInt32();
        _vramAddrIncrease = br.ReadInt32(); _vramAddrRemap = br.ReadInt32();
        _vramAddrMode = br.ReadBoolean(); _vramAddr = br.ReadInt32();
        _vramLatch = br.ReadInt32(); _overscanMode = br.ReadBoolean();
        _hiResMode = br.ReadBoolean(); _extBgMode = br.ReadBoolean();
        _m7A = br.ReadInt32(); _m7B = br.ReadInt32();
        _m7C = br.ReadInt32(); _m7D = br.ReadInt32();
        _m7X = br.ReadInt32(); _m7Y = br.ReadInt32();
        _cgAdd = br.ReadInt32(); _cgData = br.ReadInt32();
        _colData = br.ReadInt32(); _mpyL = br.ReadInt32();
        _mpyM = br.ReadInt32(); _mpyH = br.ReadInt32();
        _slhv = br.ReadInt32(); _oamDataRead = br.ReadInt32();
        _vmDataLowRead = br.ReadInt32(); _vmDataHighRead = br.ReadInt32();
        _cgDataRead = br.ReadInt32(); _ophct = br.ReadInt32();
        _opvct = br.ReadInt32(); _stat77 = br.ReadInt32();
        _stat78 = br.ReadInt32(); _nmiTimEn = br.ReadInt32();
        _wrIo = br.ReadInt32(); _hTimeLow = br.ReadInt32();
        _hTimeHigh = br.ReadInt32(); _vTimeLow = br.ReadInt32();
        _vTimeHigh = br.ReadInt32(); _mdmaEn = br.ReadInt32();
        _hdmaEn = br.ReadInt32(); _rdNmi = br.ReadInt32();
        _timeUp = br.ReadInt32(); _hvbJoy = br.ReadInt32();
        _rdIo = br.ReadInt32(); _joy1L = br.ReadInt32();
        _joy1H = br.ReadInt32(); _joy2L = br.ReadInt32();
        _joy2H = br.ReadInt32(); _joy3L = br.ReadInt32();
        _joy3H = br.ReadInt32(); _joy4L = br.ReadInt32();
        _joy4H = br.ReadInt32(); _counterLatch = br.ReadBoolean();
        _ophctLatch = br.ReadBoolean(); _opvctLatch = br.ReadBoolean();
        _multiplyRes = br.ReadInt32(); _bgMapbase = ReadArray<int>(br, _bgMapbase.Length);
        _bgTilebase = ReadArray<int>(br, _bgTilebase.Length); _bgScrollX = ReadArray<int>(br, _bgScrollX.Length);
        _bgScrollY = ReadArray<int>(br, _bgScrollY.Length); _bgSizeX = ReadArray<int>(br, _bgSizeX.Length);
        _bgSizeY = ReadArray<int>(br, _bgSizeY.Length); _colorMath = ReadArray<bool>(br, _colorMath.Length);
        _win1Enabled = ReadArray<bool>(br, _win1Enabled.Length); _win1Inverted = ReadArray<bool>(br, _win1Inverted.Length);
        _win2Enabled = ReadArray<bool>(br, _win2Enabled.Length); _win2Inverted = ReadArray<bool>(br, _win2Inverted.Length);
        _winLogic = ReadArray<int>(br, _winLogic.Length); _mainBgs = ReadArray<bool>(br, _mainBgs.Length);
        _subBgs = ReadArray<bool>(br, _subBgs.Length); _winMainBgs = ReadArray<bool>(br, _winMainBgs.Length);
        _winSubBgs = ReadArray<bool>(br, _winSubBgs.Length); _mosaicEnabled = ReadArray<bool>(br, _mosaicEnabled.Length);
        _bgCharSize = ReadArray<bool>(br, _bgCharSize.Length); _vram = ReadArray<ushort>(br, _vram.Length);
        _cram = ReadArray<ushort>(br, _cram.Length); _oam = ReadArray<byte>(br, _oam.Length);
        _screenBuffer = ReadArray<uint>(br, _screenBuffer.Length);
    }
}


