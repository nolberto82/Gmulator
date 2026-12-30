using System.Runtime.CompilerServices;

namespace Gmulator.Core.Snes;

public partial class SnesCpu
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private byte ReadByte() => Read((_pbr << 16) | _pc++);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort ReadWord() => (ushort)(ReadByte() | ReadByte() << 8);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int ReadLong() => ReadByte() | ReadByte() << 8 | ReadByte() << 16;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int ReadDpWord(int addr)
    {
        if (_emulationMode && (_dpr & 0xff) == 0)
        {
            int d = _dpr & 0xff00;
            int lo = Read(d | (addr & 0xff));
            int hi = Read(d | ((addr + 1) & 0xff));
            return lo | hi << 8;
        }
        else
        {
            int d = (addr + _dpr) & 0xffff;
            int lo = Read(d);
            int hi = Read((d + 1) & 0xffff);
            return lo | hi << 8;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public int GetAddressMode(int mode)
    {
        switch (mode)
        {
            case Absolute:
                return (_dbr << 16) | ReadWord();

            case AbsoluteIndexedIndirect:
                return Pbr16 | ReadWord() + _rx & 0xffff;

            case AbsoluteIndexedX:
            {
                var a = ReadWord() & 0xffff;
                if ((a + _rx & 0xff00) != (a & 0xff00)) Idle();
                if (!XMem) Idle();
                return _dbr << 16 | a + (XMem ? (byte)_rx : _rx);
            }
            case AbsoluteIndexedY:
            {
                Idle();
                var a = ReadWord() & 0xffff;
                if ((a + _ry & 0xff00) != (a & 0xff00)) Idle();
                if (!XMem) Idle();
                return (_dbr << 16) + a + _ry;
            }
            case AbsoluteIndirect:
            case AbsoluteIndirectLong:
            case StackPCRelativeLong:
            case StackAbsolute:
                return ReadWord();

            case AbsoluteLong:
            {
                return ReadLong();
            }
            case AbsoluteLongIndexedX:
            {
                return (ReadLong() + _rx) & 0xffffff;
            }
            case Accumulator: return 0;
            case DPIndexedIndirectX:
            {
                int a = ReadByte();
                var b = (a + _rx) & 0xffff;
                if ((_dpr & 0xff) != 0) Idle();
                Idle();
                if (_emulationMode && (_dpr & 0xff) == 0)
                {
                    int d = (_dpr & 0xff00) | b & 0xff;
                    a = Read(d);
                    a |= Read((d & 0xff) == 0xff ? b + 1 : b + 1) << 8;
                }
                else
                {
                    int d = (b + _dpr) & 0xffff;
                    a = Read(d);
                    a |= Read((d & 0xff) == 0xff ? (d & 0xff00) : d + 1) << 8;
                }
                return _dbr << 16 | a;
            }
            case DPIndexedX:
            {
                if ((_dpr & 0xff) != 0) Idle();
                Idle();
                var a = (ReadByte() + _dpr + _rx) & 0xffff;

                return (_emulationMode && a > 0xff ? a & 0xff | 0x100 : a) & 0xffff;
            }
            case DPIndexedY:
            {
                int a = ReadByte();
                var b = (a + _ry) & 0xffff;
                if (_emulationMode && (_dpr & 0xff) == 0)
                    a = (_dpr & 0xff00) | b & 0xff;
                else
                    a = (b + _dpr) & 0xffff;
                return a;
            }
            case DPIndirect:
            {
                var b = ReadByte();
                if ((_dpr & 0xff) != 0) Idle();
                var a = _dbr << 16 | ReadDpWord(b);
                return a;
            }
            case DPIndirectIndexedY:
            {
                var b = ReadByte();
                if ((_dpr & 0xff) != 0)
                    Idle();
                int a = (_dbr << 16) | ReadDpWord(b);
                int c = (a + _ry) & 0xffffff;
                if (!XMem && (a & 0xff00) != (c & 0xff00))
                    Idle();
                return c;
            }
            case DPIndirectLong:
            {
                int a = ReadLong((ReadByte() + _dpr) & 0xffff);
                if ((_dpr & 0xff) != 0)
                    Idle();
                return a;
            }
            case DPIndirectLongIndexedY:
            {
                int b = ReadByte() & 0xffff;
                if ((_dpr & 0xff) != 0) Idle();
                return ReadLong((b + _dpr) & 0xffff) + _ry & 0xffffff;
            }
            case DirectPage:
            {
                int a = ReadByte();
                return _dpr == 0 ? a : (a + _dpr) & 0xffff;
            }
            case Immediate:
            {
                int a = ReadByte();
                Idle();
                return a;
            }
            case ImmediateIndex:
            {
                if (!XMem)
                    return ReadWord() & 0xffff;
                else
                    return ReadByte();
            }
            case ImmediateMemory:
            {
                if (!MMem)
                    return ReadByte() | ReadByte() << 8;
                else
                    return ReadByte();
            }
            case Implied:
                return 0;
            case ProgramCounterRelative:
                return Pbr16 | (_pc + (sbyte)Read(Pbr16 | _pc) + 1) & 0xffff;

            case ProgramCounterRelativeLong:
            {
                var a = Read(Pbr16 | _pc) | (Read(Pbr16 | _pc + 1) << 8);
                return Pbr16 | _pc + a + 2 & 0xffff;
            }
            case SRIndirectIndexedY:
                Idle(); Idle();
                return _dbr << 16 | ReadWord((ReadByte() + _sp) & 0xffff) + _ry;

            case StackDPIndirect:
            {
                var a = ReadByte();
                return (a + _dpr) & 0xffff;
            }
            case StackInterrupt: return 0;
            case StackRelative:
            {
                if ((_dpr & 0xff) != 0) Idle();
                Idle();
                return ReadByte() + _sp;
            }
        }
        return 0;
    }
}
