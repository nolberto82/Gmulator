namespace Gmulator.Core.Snes;

public partial class SnesCpu
{
    private static ushort SetValue(ushort register, int addr, bool memoryMode)
    {
        if (memoryMode)
            return (ushort)((register & 0xff00) | addr & 0xff);
        else
            return (ushort)addr;
    }

    private static void Adc(SnesCpu cpu, int addr, byte op)
    {
        int b;
        bool decimalMode = (cpu._ps & FD) != 0;
        bool mmem = cpu.MMem;
        if (mmem)
        {
            int value = cpu.GetGet8bitImm(addr, op);

            if (decimalMode)
            {
                b = (cpu._ra & 0xf) + (value & 0xf) + (cpu._ps & FC);
                if (b > 0x09) b += 0x06;
                cpu.SetFlagC(b >= 0x10);
                b = (cpu._ra & 0xf0) + (value & 0xf0) + (b & 0x10) + (b & 0xf);
            }
            else
                b = (byte)cpu._ra + value + (cpu._ps & FC);

            cpu.SetFlagV((~(cpu._ra & 0xff ^ value) & (cpu._ra & 0xff ^ b) & 0x80) == 0x80);

            if (decimalMode && (byte)b > 0x9f) b += 0x60;

            cpu.SetFlagC(b >= 0x100);
            cpu._ra = (ushort)((cpu._ra & 0xff00) | (b & 0xff));
        }
        else
        {
            int value = cpu.GetGet16bitImm(addr, op);
            if (decimalMode)
            {
                b = (cpu._ra & 0xf) + (value & 0xf) + (cpu._ps & FC);
                if (b > 0x09) b += 0x06;
                cpu.SetFlagC(b >= 0x10);
                b = (cpu._ra & 0xf0) + (value & 0xf0) + (b & 0x10) + (b & 0xf);
                if (b > 0x9f) b += 0x60;
                b = (cpu._ra & 0xf00) + (value & 0xf00) + (b & 0x100) + (b & 0xff);
                if (b > 0x9ff) b += 0x600;
                b = (cpu._ra & 0xf000) + (value & 0xf000) + (b & 0x1000) + (b & 0xfff);
            }
            else
            {
                b = cpu._ra + value + (cpu._ps & FC);
            }

            cpu.SetFlagV((~(cpu._ra ^ value) & (cpu._ra ^ b) & 0x8000) == 0x8000);

            if (decimalMode && b > 0x9fff) b += 0x6000;

            cpu.SetFlagC(b >= 0x10000);
            cpu._ra = (ushort)(b & 0xffff);
        }
        cpu.SetFlagZN(b, mmem);
    }

    private static void Nop(SnesCpu cpu, int addr, byte op)
    {
    }

    private static void And(SnesCpu cpu, int addr, byte op)
    {
        bool mmem = cpu.MMem;
        if (cpu.Disasm[op].Immediate)
        {
            if (mmem)
                cpu._ra = (ushort)((cpu._ra & 0xff00) | cpu._ra & addr);
            else
                cpu._ra &= (ushort)addr;
        }
        else
        {
            if (mmem)
                cpu._ra = (ushort)(cpu._ra & 0xff00 | cpu.Read(addr) & cpu._ra);
            else
                cpu._ra &= cpu.ReadWord(addr);
        }
        cpu.SetFlagZN(cpu._ra, mmem);
    }

    private static void Asl(SnesCpu cpu, int addr, byte op)
    {
        int result;
        bool mmem = cpu.MMem;
        if (op == 0x0a)
        {
            if (mmem)
            {
                cpu.SetFlagC((cpu._ra & 0x80) != 0);
                result = cpu._ra & 0xff00 | ((cpu._ra & 0xff) << 1) & 0xfe;
            }
            else
            {
                cpu.SetFlagC((cpu._ra & 0x8000) != 0);
                result = (cpu._ra << 1) & 0xfffe;
            }
            cpu._ra = (ushort)result;
        }
        else
        {
            if (mmem)
            {
                result = cpu.Read(addr);
                cpu.SetFlagC((result & 0x80) != 0);
                result = (result << 1) & 0xfe;
                cpu.Write(addr, (byte)result);
            }
            else
            {
                result = cpu.ReadWord(addr);
                cpu.SetFlagC((result & 0x8000) == 0x8000);
                result = (result << 1) & 0xfffe;
                cpu.WriteWord(addr, result);
                cpu.Idle(); cpu.Idle();
            }
        }
        cpu.SetFlagZN(result, mmem);
    }

    private static void Bcc(SnesCpu cpu, int addr, byte op)
    {
        if ((cpu._ps & FC) == 0)
        {
            Bra(cpu, addr, op);
            cpu.Idle();
        }
        else
            cpu._pc++;
    }

    private static void Bcs(SnesCpu cpu, int addr, byte op)
    {
        if ((cpu._ps & FC) != 0)
        {
            Bra(cpu, addr, op);
            cpu.Idle();
        }
        else
            cpu._pc++;
    }

    private static void Bne(SnesCpu cpu, int addr, byte op)
    {
        if ((cpu._ps & FZ) == 0)
        {
            Bra(cpu, addr, op);
            cpu.Idle();
        }
        else
            cpu._pc++;
    }

    private static void Beq(SnesCpu cpu, int addr, byte op)
    {
        if ((cpu._ps & FZ) != 0)
        {
            Bra(cpu, addr, op);
            cpu.Idle();
        }
        else
            cpu._pc++;
    }

    private static void Bpl(SnesCpu cpu, int addr, byte op)
    {
        if ((cpu._ps & FN) == 0)
        {
            Bra(cpu, addr, op);
            cpu.Idle();
        }
        else
            cpu._pc++;
    }

    private static void Bmi(SnesCpu cpu, int addr, byte op)
    {
        if ((cpu._ps & FN) != 0)
        {
            Bra(cpu, addr, op);
            cpu.Idle();
        }
        else
            cpu._pc++;
    }

    private static void Bvc(SnesCpu cpu, int addr, byte op)
    {
        if ((cpu._ps & FV) == 0)
        {
            Bra(cpu, addr, op);
            cpu.Idle();
        }
        else
            cpu._pc++;
    }

    private static void Bvs(SnesCpu cpu, int addr, byte op)
    {
        if ((cpu._ps & FV) != 0)
        {
            Bra(cpu, addr, op);
            cpu.Idle();
        }
        else
            cpu._pc++;
    }


    private static void Bra(SnesCpu cpu, int addr, byte op)
    {
        cpu._pc = (ushort)cpu.GetAddressMode(ExecLut[op].Mode);
        if (cpu._emulationMode)
            cpu.Idle();
    }

    private static void Brl(SnesCpu cpu, int addr, byte op)
    {
        Bra(cpu, addr, op);
    }

    private static void Bit(SnesCpu cpu, int addr, byte op)
    {
        int v, b;
        bool mmem = cpu.MMem;
        if (cpu.Disasm[op].Immediate)
        {
            if (mmem)
            {
                b = cpu.GetGet8bitImm(addr, op);
                v = (byte)cpu._ra & b;
                cpu._ps = (byte)(((v & 0xFF) == 0) ? (cpu._ps | FZ) : (cpu._ps & ~FZ));
            }
            else
            {
                b = cpu.GetGet16bitImm(addr, op);
                v = cpu._ra & b;
                cpu._ps = (byte)(((v & 0xFFFF) == 0) ? (cpu._ps | FZ) : (cpu._ps & ~FZ));
            }
        }
        else
        {
            if (mmem)
            {
                b = cpu.Read(addr);
                v = (byte)cpu._ra & b;
                cpu._ps = (byte)(((v & 0xFF) == 0) ? (cpu._ps | FZ) : (cpu._ps & ~FZ));
                cpu._ps = (byte)(((b & FN) != 0) ? (cpu._ps | FN) : (cpu._ps & ~FN));
                cpu.SetFlagV((b & FV) != 0);
            }
            else
            {
                b = cpu.ReadWord(addr);
                v = cpu._ra & b;
                cpu._ps = (byte)(((v & 0xFFFF) == 0) ? (cpu._ps | FZ) : (cpu._ps & ~FZ));
                cpu._ps = (byte)(((b & 0x8000) != 0) ? (cpu._ps | FN) : (cpu._ps & ~FN));
                cpu.SetFlagV((b & 0x4000) != 0);
                cpu.Idle();
            }
        }
    }

    private static void Clc(SnesCpu cpu, int addr, byte op)
    {
        cpu._ps = (byte)(cpu._ps & ~FC); 
        cpu.Idle();
    }

    private static void Cld(SnesCpu cpu, int addr, byte op)
    {
        cpu._ps = (byte)(cpu._ps & ~FD); 
        cpu.Idle();
    }

    private static void Cli(SnesCpu cpu, int addr, byte op)
    {
        cpu._ps = (byte)(cpu._ps & ~FI); 
        cpu.Idle();
    }

    private static void Clv(SnesCpu cpu, int addr, byte op)
    {
        cpu._ps = (byte)(cpu._ps & ~FV); 
        cpu.Idle();
    }

    private static void Stp(SnesCpu cpu, int addr, byte op)
    {
        cpu.Idle();
        cpu.Idle();
    }

    private static void Sed(SnesCpu cpu, int addr, byte op)
    {
        cpu._ps |= FD; 
        cpu.Idle();
    }

    private static void Phx(SnesCpu cpu, int addr, byte op)
    {
        cpu.PushX(cpu._rx);
    }

    private static void Phb(SnesCpu cpu, int addr, byte op)
    {
        cpu.Push(cpu._dbr);
    }

    private static void Wai(SnesCpu cpu, int addr, byte op)
    {
        cpu.Idle();
        cpu.Idle();
    }

    private static void Sei(SnesCpu cpu, int addr, byte op)
    {
        cpu._ps |= FI;
    }

    private static void Phy(SnesCpu cpu, int addr, byte op)
    {
        cpu.PushX(cpu._ry);
    }

    private static void Wdm(SnesCpu cpu, int addr, byte op)
    {
        cpu._pc++;
    }

    private static void Sec(SnesCpu cpu, int addr, byte op)
    {
        cpu._ps |= FC; 
        cpu.Idle();
    }

    private static void Cmp(SnesCpu cpu, int addr, byte op)
    {
        int v, r;
        bool mmem = cpu.MMem;
        if (mmem)
            v = cpu.GetGet8bitImm(addr, op);
        else
            v = cpu.GetGet16bitImm(addr, op);

        r = cpu._ra - v;
        cpu.SetFlagC(mmem ? (cpu._ra & 0xff) >= v : (cpu._ra & 0xffff) >= v);
        cpu.SetFlagZN(r, mmem);
    }

    private static void Cpx(SnesCpu cpu, int addr, byte op)
    {
        int v, r;
        bool xmem = cpu.XMem;
        if (xmem)
            v = cpu.GetGet8bitImm(addr, op);
        else
            v = cpu.GetGet16bitImm(addr, op);

        r = cpu._rx - v;
        cpu.SetFlagC(cpu._rx >= v);
        cpu.SetFlagZN(r, xmem);
    }

    private static void Cpy(SnesCpu cpu, int addr, byte op)
    {
        int v, r;
        bool xmem = cpu.XMem;
        if (xmem)
            v = cpu.GetGet8bitImm(addr, op);
        else
            v = cpu.GetGet16bitImm(addr, op);

        r = cpu._ry - v;
        cpu.SetFlagC(cpu._ry >= v);
        cpu.SetFlagZN(r, xmem);
    }

    private static void Dec(SnesCpu cpu, int addr, byte op)
    {
        int b;
        var mmem = cpu.MMem;
        if (op == 0x3a)
        {
            if (mmem)
                cpu._ra = (ushort)(cpu._ra & 0xff00 | (cpu._ra - 1) & 0xff);
            else
                cpu._ra--;
            cpu.SetFlagZN(cpu._ra, mmem);
        }
        else
        {
            if (mmem)
            {
                b = (byte)(cpu.Read(addr) - 1);
                cpu.Write(addr, (byte)b);
            }
            else
            {
                b = (ushort)(cpu.ReadWord(addr) - 1);
                cpu.WriteWord(addr, b);
            }
            cpu.SetFlagZN(b, mmem);
        }
    }

    private static void Dex(SnesCpu cpu, int addr, byte op)
    {
        cpu._rx = SetValue(cpu._rx, cpu._rx - 1, cpu.XMem);
        cpu.SetFlagZN(cpu._rx, cpu.XMem);
    }

    private static void Dey(SnesCpu cpu, int addr, byte op)
    {
        cpu._ry = SetValue(cpu._ry, cpu._ry - 1, cpu.XMem);
        cpu.SetFlagZN(cpu._ry, cpu.XMem);
    }

    private static void Eor(SnesCpu cpu, int addr, byte op)
    {
        var mmem = cpu.MMem;
        if (cpu.Disasm[op].Immediate)
        {
            addr = cpu._ra ^ addr;
            cpu._ra = (ushort)addr;
        }
        else
        {
            if (mmem)
                cpu._ra ^= cpu.GetGet8bitImm(addr, op);
            else
                cpu._ra ^= cpu.GetGet16bitImm(addr, op);
        }
        cpu.SetFlagZN(cpu._ra, mmem);
    }

    private static void Inc(SnesCpu cpu, int addr, byte op)
    {
        var mmem = cpu.MMem;
        if (op == 0x1a)
        {
            if (mmem)
            {
                int v = cpu._ra + 1;
                cpu._ra = (ushort)((cpu._ra & 0xff00) | (byte)v);
            }
            else
                cpu._ra++;
            cpu.SetFlagZN(cpu._ra, mmem);
        }
        else
        {
            int b;
            if (mmem)
            {
                b = (byte)(cpu.Read(addr) + 1);
                cpu.Write(addr, (byte)b);
            }
            else
            {
                b = (ushort)(cpu.ReadWord(addr) + 1);
                cpu.WriteWord(addr, b);
            }
            cpu.SetFlagZN(b, mmem);
        }
    }

    private static void Inx(SnesCpu cpu, int addr, byte op)
    {
        cpu._rx = SetValue(cpu._rx, cpu._rx + 1, cpu.XMem);
        cpu.SetFlagZN(cpu._rx, cpu.XMem);
    }

    private static void Iny(SnesCpu cpu, int addr, byte op)
    {
        cpu._ry = SetValue(cpu._ry, cpu._ry + 1, cpu.XMem);
        cpu.SetFlagZN(cpu._ry, cpu.XMem);
    }

    private static void Jml(SnesCpu cpu, int addr, byte op)
    {
        if (op == 0x5c)
        {
            cpu._pbr = (byte)(addr >> 16);
            cpu._pc = (ushort)addr;
        }
        else if (op == 0x6c)
        {
            addr = cpu.ReadLong(addr);
            cpu._pc = (ushort)addr;
            cpu._pbr = (byte)(addr >> 16);
        }

    }

    private static void Jmp(SnesCpu cpu, int addr, byte op)
    {
        if (op == 0x4c)
            cpu._pc = (ushort)addr;
        else if (op == 0xdc)
        {
            addr = cpu.ReadLong(addr);
            cpu._pc = (ushort)addr;
            cpu._pbr = (byte)(addr >> 16);
        }
        else
            cpu._pc = cpu.ReadWord(addr);
    }

    private static void Jsr(SnesCpu cpu, int addr, byte op)
    {
        cpu._pc--;
        if (op == 0x20 || op == 0x22)
        {
            cpu.PushWord(cpu._pc, true);
            cpu._pc = (ushort)(cpu._pbr << 16 | (ushort)addr);
        }
        else
        {
            cpu.PushWord(cpu._pc);
            cpu._pc = cpu.ReadWord(addr);
            cpu.WrapStackPointer();
        }
    }

    private static void Jsl(SnesCpu cpu, int addr, byte op)
    {
        var pc = cpu._pc - 1;
        cpu.Push(cpu._pbr);
        cpu.Push((byte)(pc >> 8));
        cpu.Push((byte)pc);
        cpu._pc = (ushort)addr;
        cpu._pbr = (byte)(addr >> 16);
        cpu.WrapStackPointer();
    }

    private static void Lda(SnesCpu cpu, int addr, byte op)
    {
        var mmem = cpu.MMem;
        if (cpu.Disasm[op].Immediate)
            cpu._ra = SetValue(cpu._ra, addr, mmem);
        else
        {
            if (mmem)
                cpu._ra = (ushort)((cpu._ra & 0xff00) | cpu.GetGet8bitImm(addr, op));
            else
                cpu._ra = cpu.GetGet16bitImm(addr, op);
        }
        cpu.SetFlagZN(cpu._ra, mmem);
    }

    private static void Ldx(SnesCpu cpu, int addr, byte op)
    {
        var xmem = cpu.XMem;
        if (cpu.Disasm[op].Immediate)
            cpu._rx = SetValue(cpu._rx, addr, xmem);
        else
            cpu._rx = xmem ? SetValue(cpu._rx, cpu.Read(addr), xmem) : cpu.ReadWord(addr);
        cpu.SetFlagZN(cpu._rx, xmem);
    }

    private static void Ldy(SnesCpu cpu, int addr, byte op)
    {
        var xmem = cpu.XMem;
        if (cpu.Disasm[op].Immediate)
            cpu._ry = SetValue(cpu._ry, addr, xmem);
        else
            cpu._ry = xmem ? SetValue(cpu._ry, cpu.Read(addr), xmem) : cpu.ReadWord(addr);

        cpu.SetFlagZN(cpu._ry, xmem);
    }

    private static void Lsr(SnesCpu cpu, int addr, byte op)
    {
        int result;
        bool mmem = cpu.MMem;
        if (op == 0x4a)
        {
            cpu.SetFlagC(((byte)cpu._ra & 0x01) != 0);
            if (mmem)
            {
                result = cpu._ra & 0xff;
                result = (result >> 1) & 0x7f;
            }
            else
                result = (cpu._ra >> 1) & 0x7fff;
            cpu._ra = SetValue(cpu._ra, result, mmem);
        }
        else
        {
            if (mmem)
            {
                result = cpu.Read(addr);
                cpu.SetFlagC((result & 0x01) != 0);
                result = (byte)((result >> 1) & 0x7f);
                cpu.Write(addr, (byte)result);
            }
            else
            {
                result = cpu.ReadWord(addr);
                cpu.SetFlagC((result & 0x01) != 0);
                result = (ushort)((result >> 1) & 0x7fff);
                cpu.WriteWord(addr, result);
            }
        }
        cpu.SetFlagZN(result, mmem);
    }

    private static void Mvn(SnesCpu cpu, int addr, byte op)
    {
        bool xmem = cpu.XMem;
        int src = cpu.Read(cpu.PBPC + 1);
        int dst = cpu.Read(cpu.PBPC);
        cpu._dbr = (byte)dst;
        int v = cpu.Read((src << 16) | (xmem ? (byte)cpu._rx : cpu._rx));
        cpu.Write((dst << 16) | (xmem ? (byte)cpu._ry : cpu._ry), (byte)v);
        cpu._rx++;
        cpu._ry++;
        cpu._ra = (ushort)(cpu._ra - 1);
        cpu._pc = (ushort)((cpu._ra != 0xffff) ? (cpu._pc - 1) : (cpu._pc + 2));
        cpu.Idle();
    }

    private static void Mvp(SnesCpu cpu, int addr, byte op)
    {
        bool xmem = cpu.XMem;
        int src = cpu.Read(cpu._pbr << 16 | (cpu._pc + 1));
        int dst = cpu.Read(cpu._pbr << 16 | cpu._pc);
        cpu._dbr = (byte)dst;
        byte value = cpu.Read((src << 16) | (xmem ? (byte)cpu._rx : cpu._rx));
        cpu.Write((dst << 16) | (xmem ? (byte)cpu._ry : cpu._ry), value);
        cpu._rx--;
        cpu._ry--;
        cpu._ra = (ushort)(cpu._ra - 1);
        cpu._pc = (ushort)((cpu._ra != 0xffff) ? (cpu._pc - 1) : (cpu._pc + 2));
        cpu.Idle();
    }

    public virtual void Irq()
    {
        if (!_emulationMode)
        {
            Push(_pbr);
            Push((byte)(_pc >> 8));
            Push((byte)(_pc & 0xff));
            Push(_ps);
            _ps |= FI;
            Idle();
        }
        else
        {
            Push((byte)(_pc >> 8));
            Push((byte)(_pc & 0xff));
            Push(_ps);
        }
        _pc = ReadWord(IRQn);
        _pbr = 0;
    }

    public virtual void Nmi()
    {
        if (!_emulationMode)
        {
            Push(_pbr);
            Push((byte)(_pc >> 8));
            Push((byte)(_pc & 0xff));
            Push(_ps);
            _ps |= FI;
            Idle();
        }
        else
        {
            Push((byte)(_pc >> 8));
            Push((byte)(_pc & 0xff));
            Push(_ps);
        }
        _pc = ReadWord(NMIn);
        _pbr = 0;
    }

    private static void Ora(SnesCpu cpu, int addr, byte op)
    {
        bool mmem = cpu.MMem;
        if (cpu.Disasm[op].Immediate)
        {
            addr = cpu._ra | addr;
            cpu._ra = (ushort)addr;
        }
        else
        {
            if (mmem)
                cpu._ra |= cpu.GetGet8bitImm(addr, op);
            else
                cpu._ra |= cpu.GetGet16bitImm(addr, op);
        }
        cpu.SetFlagZN(cpu._ra, mmem);
    }

    private static void Pea(SnesCpu cpu, int addr, byte op)
    {
        cpu.PushWord(addr);
        cpu.WrapStackPointer();
    }

    private static void Pei(SnesCpu cpu, int addr, byte op)
    {
        cpu.PushWord(cpu.ReadWord(addr));
        cpu.WrapStackPointer();
    }

    private static void Per(SnesCpu cpu, int addr, byte op)
    {
        cpu.PushWord(cpu._pc + addr);
        cpu.WrapStackPointer();
    }

    private static void Pha(SnesCpu cpu, int addr, byte op)
    {
        cpu.PushM(cpu._ra);
        cpu.WrapStackPointer();
    }

    private static void Phd(SnesCpu cpu, int addr, byte op)
    {
        cpu.PushWord(cpu._dpr);
        cpu.WrapStackPointer();
    }

    private static void Phk(SnesCpu cpu, int addr, byte op)
    {
        cpu.Push(cpu._pbr);
        cpu.WrapStackPointer();
    }

    private static void Php(SnesCpu cpu, int addr, byte op)
    {
        cpu.Push(cpu._ps);
        cpu.WrapStackPointer();
    }

    private static void Pla(SnesCpu cpu, int addr, byte op)
    {
        bool mmem = cpu.MMem;
        if (mmem)
            cpu._ra = (ushort)(cpu._ra & 0xff00 | cpu.Pop(true));
        else
            cpu._ra = cpu.PopWord();
        cpu.SetFlagZN(cpu._ra, mmem);
    }

    private static void Pld(SnesCpu cpu, int addr, byte op)
    {
        cpu._dpr = cpu.PopWord();
        cpu.SetFlagZN(cpu._dpr, false);
        cpu.WrapStackPointer();
    }

    private static void Plx(SnesCpu cpu, int addr, byte op)
    {
        bool xmem = cpu.XMem;
        if (xmem)
            cpu._rx = SetValue(cpu._rx, cpu.Pop(true), xmem);
        else
            cpu._rx = cpu.PopWord();
        cpu.SetFlagZN(cpu._rx, xmem);
    }

    private static void Ply(SnesCpu cpu, int addr, byte op)
    {
        bool xmem = cpu.XMem;
        if (xmem)
            cpu._ry = SetValue(cpu._ry, cpu.Pop(true), xmem);
        else
            cpu._ry = cpu.PopWord();
        cpu.SetFlagZN(cpu._ry, xmem);
    }

    private static void Plb(SnesCpu cpu, int addr, byte op)
    {
        cpu._dbr = cpu.Pop();
        cpu.SetFlagZN(cpu._dbr, true);
        cpu.WrapStackPointer();
        cpu.Idle(); cpu.Idle();
    }

    private static void Plp(SnesCpu cpu, int addr, byte op)
    {
        if (cpu._emulationMode)
            cpu._ps = (byte)(cpu.Pop(true) | 0x30);
        else
            cpu._ps = cpu.Pop();

        if (cpu.XMem)
        {
            cpu._rx &= 0xff;
            cpu._ry &= 0xff;
        }
        cpu.WrapStackPointer();
    }

    private static void Rep(SnesCpu cpu, int addr, byte op)
    {
        cpu._ps &= (byte)~addr;
        if (cpu._emulationMode)
            cpu._ps |= FX | FM;
    }

    private static void Rol(SnesCpu cpu, int addr, byte op)
    {
        int msb;
        int result;
        bool mmem = cpu.MMem;
        if (op == 0x2a)
        {
            if (mmem)
            {
                msb = cpu._ra & 0x80;
                result = cpu._ra & 0xff;
                result <<= 1;
                if ((cpu._ps & FC) != 0)
                    result |= 0x01;
                cpu._ra = SetValue(cpu._ra, result, mmem);
            }
            else
            {
                msb = cpu._ra & 0x8000;
                cpu._ra <<= 1;
                if ((cpu._ps & FC) == FC)
                    cpu._ra |= 0x01;
                result = cpu._ra & 0xffff;
            }
        }
        else
        {
            if (mmem)
            {
                result = cpu.Read(addr);
                msb = result & 0x80;
                result = (byte)(result << 1);
                if ((cpu._ps & FC) != 0)
                    result |= 0x01;
                cpu.Write(addr, (byte)result);
            }
            else
            {
                result = cpu.ReadWord(addr);
                msb = result & 0x8000;
                result = (ushort)(result << 1);
                if ((cpu._ps & FC) == FC)
                    result |= 0x01;
                cpu.WriteWord(addr, result);
            }
        }
        cpu.SetFlagC(msb != 0);
        cpu.SetFlagZN(result, mmem);
    }

    private static void Ror(SnesCpu cpu, int addr, byte op)
    {
        int bit0, result;
        bool mmem = cpu.MMem;
        if (op == 0x6a)
        {
            if (mmem)
            {
                result = cpu._ra & 0xff;
                bit0 = result & 0x01;
                result >>= 1;
                if ((cpu._ps & FC) != 0)
                    result |= 0x80;
                cpu._ra = SetValue(cpu._ra, result, mmem);
            }
            else
            {
                bit0 = cpu._ra & 0x01;
                cpu._ra >>= 1;
                if ((cpu._ps & FC) == FC)
                    cpu._ra |= 0x8000;
                result = cpu._ra & 0xffff;
            }
        }
        else
        {
            if (mmem)
            {
                result = cpu.Read(addr);
                bit0 = result & 0x01;
                result = (byte)(result >> 1);
                if ((cpu._ps & FC) != 0)
                    result |= 0x80;
                cpu.Write(addr, (byte)result);
            }
            else
            {
                result = cpu.ReadWord(addr);
                bit0 = result & 0x01;
                result = (ushort)(result >> 1);
                if ((cpu._ps & FC) != 0)
                    result |= 0x8000;
                cpu.WriteWord(addr, result);
            }

        }
        cpu.SetFlagC(bit0 != 0);
        cpu.SetFlagZN(result, mmem);
    }

    private static void Rti(SnesCpu cpu, int addr, byte op)
    {
        if (cpu._emulationMode)
        {
            cpu._ps = (byte)(cpu.Pop(true) | 0x30);
            cpu._pc = cpu.PopWord();
        }
        else
        {
            cpu._ps = cpu.Pop();
            cpu._pc = cpu.PopWord();
            cpu._pbr = cpu.Pop();
        }
    }

    private static void Rtl(SnesCpu cpu, int addr, byte op)
    {
        var v = cpu._pbr << 16 | cpu.PopWord();
        cpu._pbr = cpu.Pop();
        cpu._pc = (ushort)(v | cpu._pbr << 16);
        cpu._pc++;
        cpu.WrapStackPointer();
    }

    private static void Rts(SnesCpu cpu, int addr, byte op)
    {
        cpu._pc = cpu.Pop(true);
        cpu._pc |= (ushort)(cpu.Pop(true) << 8);
        cpu._pc |= (ushort)(cpu._pbr << 16);
        cpu._pc++;
    }

    private static void Sep(SnesCpu cpu, int addr, byte op)
    {
        cpu._ps |= (byte)addr;
        if (cpu._emulationMode)
            cpu._ps |= FX | FM;

        if (cpu.XMem)
        {
            cpu._rx &= 0xFF;
            cpu._ry &= 0xFF;
        }
    }

    private static void Sbc(SnesCpu cpu, int addr, byte op)
    {
        int v, b;
        bool decimalMode = (cpu._ps & FD) != 0;
        bool mmem = cpu.MMem;
        if (mmem)
        {
            v = ~cpu.GetGet8bitImm(addr, op) & 0xff;
            if (decimalMode)
            {
                b = (ushort)((cpu._ra & 0xf) + (v & 0xf) + cpu.FlagC);
                if (b < 0x10) b -= 0x06;
                cpu.SetFlagC(b >= 0x10);
                b = (ushort)((cpu._ra & 0xf0) + (v & 0xf0) + (b & 0x10) + (b & 0xf));
            }
            else
                b = (cpu._ra & 0xff) + v + cpu.FlagC;

            cpu.SetFlagV((~(cpu._ra & 0xff ^ v) & (cpu._ra & 0xff ^ b) & 0x80) == 0x80);
            if (decimalMode && b < 0x100) b -= 0x60;

            cpu.SetFlagC(b > 0xff);
            cpu._ra = (ushort)(cpu._ra & 0xff00 | b & 0xff);
        }
        else
        {
            v = (ushort)~cpu.GetGet16bitImm(addr, op);
            if (decimalMode)
            {
                b = (cpu._ra & 0xf) + (v & 0xf) + cpu.FlagC;
                if (b < 0x10) b -= 0x06;
                cpu.SetFlagC(b >= 0x10);
                b = (cpu._ra & 0xf0) + (v & 0xf0) + (b > 0xf ? 0x10 : 0) + (b & 0xf);
                if (b < 0x100) b -= 0x60;
                b = (cpu._ra & 0xf00) + (v & 0xf00) + (b > 0xff ? 0x100 : 0) + (b & 0xff);
                if (b < 0x1000) b -= 0x600;
                b = (cpu._ra & 0xf000) + (v & 0xf000) + (b > 0xfff ? 0x1000 : 0) + (b & 0xfff);
            }
            else
                b = cpu._ra + v + cpu.FlagC;

            cpu.SetFlagV((~(cpu._ra ^ v) & (cpu._ra ^ b) & 0x8000) == 0x8000);
            if (decimalMode && b < 0x10000) b -= 0x6000;

            cpu.SetFlagC(b > 0xffff);

            cpu._ra = (ushort)(b & 0xffff);
        }
        cpu.SetFlagZN(b, mmem);
    }

    private static void Sta(SnesCpu cpu, int addr, byte op)
    {
        if (cpu.MMem)
            cpu.Write(addr, (byte)cpu._ra);
        else
            cpu.WriteWord(addr, cpu._ra);
    }

    private static void Stx(SnesCpu cpu, int addr, byte op)
    {
        if (cpu.XMem)
            cpu.Write(addr, (byte)cpu._rx);
        else
            cpu.WriteWord(addr, cpu._rx);
    }

    private static void Sty(SnesCpu cpu, int addr, byte op)
    {
        if (cpu.XMem)
            cpu.Write(addr, (byte)cpu._ry);
        else
            cpu.WriteWord(addr, cpu._ry);
    }

    private static void Stz(SnesCpu cpu, int addr, byte op)
    {
        if (cpu.MMem)
            cpu.Write(addr, 0);
        else
            cpu.WriteWord(addr, 0);
    }

    private static void Tcd(SnesCpu cpu, int addr, byte op)
    {
        cpu._dpr = cpu._ra;
        cpu.Idle();
        cpu.SetFlagZN(cpu._dpr, false);
    }

    private static void Tdc(SnesCpu cpu, int addr, byte op)
    {
        cpu._ra = cpu._dpr;
        cpu.Idle();
        cpu.SetFlagZN(cpu._ra, false);
    }

    private static void Trb(SnesCpu cpu, int addr, byte op)
    {
        int v;
        bool mmem = cpu.MMem;
        if (mmem)
        {
            v = cpu.Read(addr);
            cpu.Write(addr, (byte)(v & 0xff & ~cpu._ra));
            v &= cpu._ra;
        }
        else
        {
            v = cpu.ReadWord(addr);
            cpu.WriteWord(addr, v & ~cpu._ra);
            v &= cpu._ra;
        }
        cpu.SetFlagZ(v, mmem);
    }

    private static void Tsb(SnesCpu cpu, int addr, byte op)
    {
        bool mmem = cpu.MMem;
        if (mmem)
        {
            int v = cpu.Read(addr);
            cpu.Write(addr, (byte)(v | cpu._ra));
            v &= cpu._ra;
            cpu.SetFlagZ(v, mmem);
        }
        else
        {
            int v = cpu.ReadWord(addr);
            cpu.WriteWord(addr, v | cpu._ra);
            v &= cpu._ra;
            cpu.SetFlagZ(v, mmem);
        }
    }

    private static void Tcs(SnesCpu cpu, int addr, byte op)
    {
        if (cpu._emulationMode)
            cpu.SetSp(cpu._ra, true);
        else
            cpu._sp = cpu._ra;
        cpu.Idle();
    }

    private static void Tsc(SnesCpu cpu, int addr, byte op)
    {
        cpu._ra = cpu._sp;
        cpu.Idle();
        cpu.SetFlagZN(cpu._ra, false);
    }

    private static void Tax(SnesCpu cpu, int addr, byte op)
    {
        cpu._rx = SetValue(cpu._rx, cpu._ra, cpu.XMem);
        cpu.SetFlagZN(cpu._rx, cpu.XMem);
        cpu.Idle();
    }

    private static void Tay(SnesCpu cpu, int addr, byte op)
    {
        cpu._ry = SetValue(cpu._ry, cpu._ra, cpu.XMem);
        cpu.SetFlagZN(cpu._ry, cpu.XMem);
        cpu.Idle();
    }

    private static void Tsx(SnesCpu cpu, int addr, byte op)
    {
        cpu._rx = cpu._sp;
        cpu.SetFlagZN(cpu._rx, cpu.XMem);
        cpu.Idle();
    }

    private static void Txa(SnesCpu cpu, int addr, byte op)
    {
        cpu._ra = cpu.MMem ? SetValue(cpu._ra, cpu._rx, cpu.MMem) : cpu._rx;
        cpu.SetFlagZN(cpu._ra, cpu.MMem);
        cpu.Idle();
    }

    private static void Txs(SnesCpu cpu, int addr, byte op)
    {
        cpu._sp = (ushort)(cpu._emulationMode ? cpu._rx | 0x100 : cpu._rx);
        cpu.Idle();
    }

    private static void Txy(SnesCpu cpu, int addr, byte op)
    {
        cpu._ry = cpu._rx;
        cpu.SetFlagZN(cpu._rx, cpu.XMem);
        cpu.Idle();
    }

    private static void Tyx(SnesCpu cpu, int addr, byte op)
    {
        cpu._rx = cpu._ry;
        cpu.SetFlagZN(cpu._rx, cpu.XMem);
        cpu.Idle();
    }

    private static void Tya(SnesCpu cpu, int addr, byte op)
    {
        cpu._ra = SetValue(cpu._ra, cpu._ry, cpu.MMem);
        cpu.SetFlagZN(cpu._ra, cpu.MMem);
        cpu.Idle();
    }

    private static void Xba(SnesCpu cpu, int addr, byte op)
    {
        int al, ah;
        (al, ah) = (cpu._ra >> 8, (byte)cpu._ra);
        cpu._ra = (ushort)(ah << 8 | al);
        cpu.Idle(); cpu.Idle();
        cpu.SetFlagZN(cpu._ra, true);
    }

    private static void Xce(SnesCpu cpu, int addr, byte op)
    {
        (cpu._emulationMode, bool c) = (cpu.FlagC != 0, cpu._emulationMode);
        cpu._ps = c ? cpu._ps |= FC : cpu._ps &= unchecked((byte)~FC);
        if (cpu._emulationMode)
        {
            cpu._ps |= FX | FM;
            cpu._rx &= 0xff;
            cpu._ry &= 0xff;
            cpu._sp &= 0xff | 1 << 8;
        }
        cpu.Idle();
    }

    private byte Pop(bool e = false)
    {
        SetSp(_sp + 1, e);
        return Read(_sp);
    }

    private ushort PopWord() => (ushort)(Read(++_sp) | Read(++_sp) << 8);

    public void Push(int v, bool e = false)
    {
        Idle();
        Write(_sp, (byte)(v & 0xff));
        SetSp(_sp - 1, e);
    }

    private void PushWord(int v, bool e = false)
    {
        Push(v >> 8, e);
        Push(v, e);
    }

    private void PushM(int v)
    {
        if (MMem)
            Push(v);
        else
            PushWord(v);
    }

    private void PushX(int value)
    {
        if (XMem)
            Push(value);
        else
        {
            Push(value >> 8);
            Push(value);
        }
        WrapStackPointer();
    }

    private static void Brk(SnesCpu cpu, int addr, byte op)
    {
        cpu.Read(cpu._pc++);
        if (cpu._emulationMode)
        {
            cpu.PushWord(cpu._pc, true);
            cpu.Push(cpu._ps | FM, true);
            cpu._pc = cpu.ReadWord(BRKe);
        }
        else
        {
            cpu.Push(cpu._pbr);
            cpu.PushWord(cpu._pc);
            cpu.Push(cpu._ps, true);
            cpu._pc = cpu.ReadWord(BRKn);
        }
        cpu._ps |= FI;
        cpu._ps &= unchecked((byte)~FD);
        cpu._pbr = 0;
    }

    private static void Cop(SnesCpu cpu, int addr, byte op)
    {
        cpu.Read(cpu._pc++);
        if (cpu._emulationMode)
        {
            cpu.PushWord(cpu._pc);
            cpu.Push(cpu._ps | FM, true);
            cpu._pc = cpu.ReadWord(COPe);
        }
        else
        {
            cpu.Push(cpu._pbr);
            cpu.PushWord(cpu._pc);
            cpu.Push(cpu._ps, true);
            cpu._pc = cpu.ReadWord(COPn);
            cpu.Idle();
        }
        cpu._ps |= FI;
        cpu._ps &= unchecked((byte)~FD);
        cpu._pbr = 0;
    }
}
