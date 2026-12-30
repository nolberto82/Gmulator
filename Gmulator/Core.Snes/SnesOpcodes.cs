using System.Text.Json.Serialization;

namespace Gmulator.Core.Snes;

public partial class SnesCpu
{
    public struct Opcode(string name, string oper, Action<SnesCpu, int, byte> method, int mode, bool imm, int size)
    {
        public string Name = name;
        public string Oper = oper;
        public Action<SnesCpu, int, byte> Action = method;
        public int Mode = mode;
        public bool Immediate = imm;
        public int Size = size;
    };

    public List<Opcode> Disasm = [];

    public void CreateOpcodes()
    {
        Disasm.Add(new("brk", "", Brk, StackInterrupt, false, 2)); //00
        Disasm.Add(new("ora", "(${0:x2},x)", Ora, DPIndexedIndirectX, false, 2)); //01
        Disasm.Add(new("cop", "#${0:x2}", Cop, StackInterrupt, false, 2)); //02
        Disasm.Add(new("ora", "sr,s", Ora, StackRelative, false, 2)); //03
        Disasm.Add(new("tsb", "${0:x2}", Tsb, DirectPage, false, 2)); //04
        Disasm.Add(new("ora", "${0:x2}", Ora, DirectPage, false, 2)); //05
        Disasm.Add(new("asl", "${0:x2}", Asl, DirectPage, false, 2)); //06
        Disasm.Add(new("ora", "[${0:x2}]", Ora, DPIndirectLong, false, 2)); //07
        Disasm.Add(new("php", "", Php, StackPush, false, 1)); //08
        Disasm.Add(new("ora", "#${0:x2}", Ora, ImmediateMemory, true, 2)); //09
        Disasm.Add(new("asl", "a", Asl, Accumulator, false, 1)); //0A
        Disasm.Add(new("phd", "", Phd, StackPush, false, 1)); //0B
        Disasm.Add(new("tsb", "${0:x4}", Tsb, Absolute, false, 3)); //0C
        Disasm.Add(new("ora", "${0:x4}", Ora, Absolute, false, 3)); //0D
        Disasm.Add(new("asl", "${0:x4}", Asl, Absolute, false, 3)); //0E
        Disasm.Add(new("ora", "${0:x6}", Ora, AbsoluteLong, false, 4)); //0F
        Disasm.Add(new("bpl", "${0:x4}", Bpl, ProgramCounterRelative, false, 2)); //10
        Disasm.Add(new("ora", "(${0:x2}),y", Ora, DPIndirectIndexedY, false, 2)); //11
        Disasm.Add(new("ora", "(${0:x2})", Ora, DPIndirect, false, 2)); //12
        Disasm.Add(new("ora", "(sr,s),y", Ora, SRIndirectIndexedY, false, 2)); //13
        Disasm.Add(new("trb", "${0:x2}", Trb, DirectPage, false, 2)); //14
        Disasm.Add(new("ora", "${0:x2},x", Ora, DPIndexedX, false, 2)); //15
        Disasm.Add(new("asl", "${0:x2},x", Asl, DPIndexedX, false, 2)); //16
        Disasm.Add(new("ora", "[${0:x2}],y", Ora, DPIndirectLongIndexedY, false, 2)); //17
        Disasm.Add(new("clc", "", Clc, Implied, false, 1)); //18
        Disasm.Add(new("ora", "${0:x4},y", Ora, AbsoluteIndexedY, false, 3)); //19
        Disasm.Add(new("inc", "a", Inc, Accumulator, false, 1)); //1A
        Disasm.Add(new("tcs", "", Tcs, Implied, false, 1)); //1B
        Disasm.Add(new("trb", "${0:x4}", Trb, Absolute, false, 3)); //1C
        Disasm.Add(new("ora", "${0:x4},x", Ora, AbsoluteIndexedX, false, 3)); //1D
        Disasm.Add(new("asl", "${0:x4},x", Asl, AbsoluteIndexedX, false, 3)); //1E
        Disasm.Add(new("ora", " ${0:x6},x", Ora, AbsoluteLongIndexedX, false, 4)); //1F
        Disasm.Add(new("jsr", "${0:x4}", Jsr, Absolute, false, 3)); //20
        Disasm.Add(new("and", "(${0:x2},x)", And, DPIndexedIndirectX, false, 2)); //21
        Disasm.Add(new("jsl", "${0:x6}", Jsl, AbsoluteLong, false, 4)); //22
        Disasm.Add(new("and", "sr,s", And, StackRelative, false, 2)); //23
        Disasm.Add(new("bit", "${0:x2}", Bit, DirectPage, false, 2)); //24
        Disasm.Add(new("and", "${0:x2}", And, DirectPage, false, 2)); //25
        Disasm.Add(new("rol", "${0:x2}", Rol, DirectPage, false, 2)); //26
        Disasm.Add(new("and", "[${0:x2}]", And, DPIndirectLong, false, 2)); //27
        Disasm.Add(new("plp", "", Plp, StackPull, false, 1)); //28
        Disasm.Add(new("and", "#${0:x2}", And, ImmediateMemory, true, 2)); //29
        Disasm.Add(new("rol", "a", Rol, Accumulator, false, 1)); //2A
        Disasm.Add(new("pld", "", Pld, StackPull, false, 1)); //2B
        Disasm.Add(new("bit", "${0:x4}", Bit, Absolute, false, 3)); //2C
        Disasm.Add(new("and", "${0:x4}", And, Absolute, false, 3)); //2D
        Disasm.Add(new("rol", "${0:x4}", Rol, Absolute, false, 3)); //2E
        Disasm.Add(new("and", "${0:x6}", And, AbsoluteLong, false, 4)); //2F
        Disasm.Add(new("bmi", "${0:x4}", Bmi, ProgramCounterRelative, false, 2)); //30
        Disasm.Add(new("and", "(${0:x2}),y", And, DPIndirectIndexedY, false, 2)); //31
        Disasm.Add(new("and", "(${0:x2})", And, DPIndirect, false, 2)); //32
        Disasm.Add(new("and", "(sr,s),y", And, SRIndirectIndexedY, false, 2)); //33
        Disasm.Add(new("bit", "${0:x2},x", Bit, DPIndexedX, false, 2)); //34
        Disasm.Add(new("and", "${0:x2},x", And, DPIndexedX, false, 2)); //35
        Disasm.Add(new("rol", "${0:x2},x", Rol, DPIndexedX, false, 2)); //36
        Disasm.Add(new("and", "[${0:x2}],y", And, DPIndirectLongIndexedY, false, 2)); //37
        Disasm.Add(new("sec", "", Sec, Implied, false, 1)); //38
        Disasm.Add(new("and", "${0:x4},y", And, AbsoluteIndexedY, false, 3)); //39
        Disasm.Add(new("dec", "a", Dec, Accumulator, false, 1)); //3A
        Disasm.Add(new("tsc", "", Tsc, Implied, false, 1)); //3B
        Disasm.Add(new("bit", "${0:x4},x", Bit, AbsoluteIndexedX, false, 3)); //3C
        Disasm.Add(new("and", "${0:x4},x", And, AbsoluteIndexedX, false, 3)); //3D
        Disasm.Add(new("rol", "${0:x4},x", Rol, AbsoluteIndexedX, false, 3)); //3E
        Disasm.Add(new("and", " ${0:x6},x", And, AbsoluteLongIndexedX, false, 4)); //3F
        Disasm.Add(new("rti", "", Rti, StackRTI, false, 1)); //40
        Disasm.Add(new("eor", "(${0:x2},x)", Eor, DPIndexedIndirectX, false, 2)); //41
        Disasm.Add(new("wdm", "", Wdm, NoMode, false, 2)); //42
        Disasm.Add(new("eor", "sr,s", Eor, StackRelative, false, 2)); //43
        Disasm.Add(new("mvp", "srcbk,destbk", Mvp, BlockMove, false, 3)); //44
        Disasm.Add(new("eor", "${0:x2}", Eor, DirectPage, false, 2)); //45
        Disasm.Add(new("lsr", "${0:x2}", Lsr, DirectPage, false, 2)); //46
        Disasm.Add(new("eor", "[${0:x2}]", Eor, DPIndirectLong, false, 2)); //47
        Disasm.Add(new("pha", "", Pha, StackPush, false, 1)); //48
        Disasm.Add(new("eor", "#${0:x2}", Eor, ImmediateMemory, true, 2)); //49
        Disasm.Add(new("lsr", "a", Lsr, Accumulator, false, 1)); //4A
        Disasm.Add(new("phk", "", Phk, StackPush, false, 1)); //4B
        Disasm.Add(new("jmp", "${0:x4}", Jmp, Absolute, false, 3)); //4C
        Disasm.Add(new("eor", "${0:x4}", Eor, Absolute, false, 3)); //4D
        Disasm.Add(new("lsr", "${0:x4}", Lsr, Absolute, false, 3)); //4E
        Disasm.Add(new("eor", "${0:x6}", Eor, AbsoluteLong, false, 4)); //4F
        Disasm.Add(new("bvc", "${0:x4}", Bvc, ProgramCounterRelative, false, 2)); //50
        Disasm.Add(new("eor", "(${0:x2}),y", Eor, DPIndirectIndexedY, false, 2)); //51
        Disasm.Add(new("eor", "(${0:x2})", Eor, DPIndirect, false, 2)); //52
        Disasm.Add(new("eor", "(sr,s),y", Eor, SRIndirectIndexedY, false, 2)); //53
        Disasm.Add(new("mvn", "srcbk,destbk", Mvn, BlockMove, false, 3)); //54
        Disasm.Add(new("eor", "${0:x2},x", Eor, DPIndexedX, false, 2)); //55
        Disasm.Add(new("lsr", "${0:x2},x", Lsr, DPIndexedX, false, 2)); //56
        Disasm.Add(new("eor", "[${0:x2}],y", Eor, DPIndirectLongIndexedY, false, 2)); //57
        Disasm.Add(new("cli", "", Cli, Implied, false, 1)); //58
        Disasm.Add(new("eor", "${0:x4},y", Eor, AbsoluteIndexedY, false, 3)); //59
        Disasm.Add(new("phy", "", Phy, StackPush, false, 1)); //5A
        Disasm.Add(new("tcd", "", Tcd, Implied, false, 1)); //5B
        Disasm.Add(new("jml", "${0:x6}", Jml, AbsoluteLong, false, 4)); //5C
        Disasm.Add(new("eor", "${0:x4},x", Eor, AbsoluteIndexedX, false, 3)); //5D
        Disasm.Add(new("lsr", "${0:x4},x", Lsr, AbsoluteIndexedX, false, 3)); //5E
        Disasm.Add(new("eor", " ${0:x6},x", Eor, AbsoluteLongIndexedX, false, 4)); //5F
        Disasm.Add(new("rts", "", Rts, StackRTS, false, 1)); //60
        Disasm.Add(new("adc", "(${0:x2},x)", Adc, DPIndexedIndirectX, false, 2)); //61
        Disasm.Add(new("per", "label", Per, StackPCRelativeLong, false, 3)); //62
        Disasm.Add(new("adc", "sr,s", Adc, StackRelative, false, 2)); //63
        Disasm.Add(new("stz", "${0:x2}", Stz, DirectPage, false, 2)); //64
        Disasm.Add(new("adc", "${0:x2}", Adc, DirectPage, false, 2)); //65
        Disasm.Add(new("ror", "${0:x2}", Ror, DirectPage, false, 2)); //66
        Disasm.Add(new("adc", "[${0:x2}]", Adc, DPIndirectLong, false, 2)); //67
        Disasm.Add(new("pla", "", Pla, StackPull, false, 1)); //68
        Disasm.Add(new("adc", "#${0:x2}", Adc, ImmediateMemory, true, 2)); //69
        Disasm.Add(new("ror", "a", Ror, Accumulator, false, 1)); //6A
        Disasm.Add(new("rtl", "", Rtl, StackRTL, false, 1)); //6B
        Disasm.Add(new("jmp", "(${0:x4})", Jmp, AbsoluteIndirect, false, 3)); //6C
        Disasm.Add(new("adc", "${0:x4}", Adc, Absolute, false, 3)); //6D
        Disasm.Add(new("ror", "${0:x4}", Ror, Absolute, false, 3)); //6E
        Disasm.Add(new("adc", "${0:x6}", Adc, AbsoluteLong, false, 4)); //6F
        Disasm.Add(new("bvs", "${0:x4}", Bvs, ProgramCounterRelative, false, 2)); //70
        Disasm.Add(new("adc", "( ${0:x2}),y", Adc, DPIndirectIndexedY, false, 2)); //71
        Disasm.Add(new("adc", "(${0:x2})", Adc, DPIndirect, false, 2)); //72
        Disasm.Add(new("adc", "(sr,s),y", Adc, SRIndirectIndexedY, false, 2)); //73
        Disasm.Add(new("stz", "${0:x2},x", Stz, DPIndexedX, false, 2)); //74
        Disasm.Add(new("adc", "${0:x2},x", Adc, DPIndexedX, false, 2)); //75
        Disasm.Add(new("ror", "${0:x2},x", Ror, DPIndexedX, false, 2)); //76
        Disasm.Add(new("adc", "[${0:x2}],y", Adc, DPIndirectLongIndexedY, false, 2)); //77
        Disasm.Add(new("sei", "", Sei, Implied, false, 1)); //78
        Disasm.Add(new("adc", "${0:x4},y", Adc, AbsoluteIndexedY, false, 3)); //79
        Disasm.Add(new("ply", "", Ply, StackPull, false, 1)); //7A
        Disasm.Add(new("tdc", "", Tdc, Implied, false, 1)); //7B
        Disasm.Add(new("jmp", "(${0:x4},x)", Jmp, AbsoluteIndexedIndirect, false, 3)); //7C
        Disasm.Add(new("adc", "${0:x4},x", Adc, AbsoluteIndexedX, false, 3)); //7D
        Disasm.Add(new("ror", "${0:x4},x", Ror, AbsoluteIndexedX, false, 3)); //7E
        Disasm.Add(new("adc", " ${0:x6},x", Adc, AbsoluteLongIndexedX, false, 4)); //7F
        Disasm.Add(new("bra", "${0:x4}", Bra, ProgramCounterRelative, false, 2)); //80
        Disasm.Add(new("sta", "(${0:x2},x)", Sta, DPIndexedIndirectX, false, 2)); //81
        Disasm.Add(new("brl", "label", Brl, ProgramCounterRelativeLong, false, 3)); //82
        Disasm.Add(new("sta", "sr,s", Sta, StackRelative, false, 2)); //83
        Disasm.Add(new("sty", "${0:x2}", Sty, DirectPage, false, 2)); //84
        Disasm.Add(new("sta", "${0:x2}", Sta, DirectPage, false, 2)); //85
        Disasm.Add(new("stx", "${0:x2}", Stx, DirectPage, false, 2)); //86
        Disasm.Add(new("sta", "[${0:x2}]", Sta, DPIndirectLong, false, 2)); //87
        Disasm.Add(new("dey", "", Dey, Implied, false, 1)); //88
        Disasm.Add(new("bit", "#${0:x2}", Bit, ImmediateMemory, true, 2)); //89
        Disasm.Add(new("txa", "", Txa, Implied, false, 1)); //8A
        Disasm.Add(new("phb", "", Phb, StackPush, false, 1)); //8B
        Disasm.Add(new("sty", "${0:x4}", Sty, Absolute, false, 3)); //8C
        Disasm.Add(new("sta", "${0:x4}", Sta, Absolute, false, 3)); //8D
        Disasm.Add(new("stx", "${0:x4}", Stx, Absolute, false, 3)); //8E
        Disasm.Add(new("sta", "${0:x6}", Sta, AbsoluteLong, false, 4)); //8F
        Disasm.Add(new("bcc", "${0:x4}", Bcc, ProgramCounterRelative, false, 2)); //90
        Disasm.Add(new("sta", "(${0:x2}),y", Sta, DPIndirectIndexedY, false, 2)); //91
        Disasm.Add(new("sta", "(${0:x2})", Sta, DPIndirect, false, 2)); //92
        Disasm.Add(new("sta", "(sr,s),y", Sta, SRIndirectIndexedY, false, 2)); //93
        Disasm.Add(new("sty", "${0:x2},x", Sty, DPIndexedX, false, 2)); //94
        Disasm.Add(new("sta", "_${0:x2}_x", Sta, DPIndexedX, false, 2)); //95
        Disasm.Add(new("stx", "${0:x2},y", Stx, DPIndexedY, false, 2)); //96
        Disasm.Add(new("sta", "[${0:x2}],y", Sta, DPIndirectLongIndexedY, false, 2)); //97
        Disasm.Add(new("tya", "", Tya, Implied, false, 1)); //98
        Disasm.Add(new("sta", "${0:x4},y", Sta, AbsoluteIndexedY, false, 3)); //99
        Disasm.Add(new("txs", "", Txs, Implied, false, 1)); //9A
        Disasm.Add(new("txy", "", Txy, Implied, false, 1)); //9B
        Disasm.Add(new("stz", "${0:x4}", Stz, Absolute, false, 3)); //9C
        Disasm.Add(new("sta", "${0:x4},x", Sta, AbsoluteIndexedX, false, 3)); //9D
        Disasm.Add(new("stz", "${0:x4},x", Stz, AbsoluteIndexedX, false, 3)); //9E
        Disasm.Add(new("sta", " ${0:x6},x", Sta, AbsoluteLongIndexedX, false, 4)); //9F
        Disasm.Add(new("ldy", "#${0:x2}", Ldy, ImmediateIndex, true, 2)); //A0
        Disasm.Add(new("lda", "(${0:x2},x)", Lda, DPIndexedIndirectX, false, 2)); //A1
        Disasm.Add(new("ldx", "#${0:x2}", Ldx, ImmediateIndex, true, 2)); //A2
        Disasm.Add(new("lda", "sr,s", Lda, StackRelative, false, 2)); //A3
        Disasm.Add(new("ldy", "${0:x2}", Ldy, DirectPage, false, 2)); //A4
        Disasm.Add(new("lda", "${0:x2}", Lda, DirectPage, false, 2)); //A5
        Disasm.Add(new("ldx", "${0:x2}", Ldx, DirectPage, false, 2)); //A6
        Disasm.Add(new("lda", "[${0:x2}]", Lda, DPIndirectLong, false, 2)); //A7
        Disasm.Add(new("tay", "", Tay, Implied, false, 1)); //A8
        Disasm.Add(new("lda", "#${0:x2}", Lda, ImmediateMemory, true, 2)); //A9
        Disasm.Add(new("tax", "", Tax, Implied, false, 1)); //AA
        Disasm.Add(new("plb", "", Plb, StackPull, false, 1)); //AB
        Disasm.Add(new("ldy", "${0:x4}", Ldy, Absolute, false, 3)); //AC
        Disasm.Add(new("lda", "${0:x4}", Lda, Absolute, false, 3)); //AD
        Disasm.Add(new("ldx", "${0:x4}", Ldx, Absolute, false, 3)); //AE
        Disasm.Add(new("lda", "${0:x6}", Lda, AbsoluteLong, false, 4)); //AF
        Disasm.Add(new("bcs", "${0:x4}", Bcs, ProgramCounterRelative, false, 2)); //B0
        Disasm.Add(new("lda", "(${0:x2}),y", Lda, DPIndirectIndexedY, false, 2)); //B1
        Disasm.Add(new("lda", "(${0:x2})", Lda, DPIndirect, false, 2)); //B2
        Disasm.Add(new("lda", "(sr,s),y", Lda, SRIndirectIndexedY, false, 2)); //B3
        Disasm.Add(new("ldy", "${0:x2},x", Ldy, DPIndexedX, false, 2)); //B4
        Disasm.Add(new("lda", "${0:x2},x", Lda, DPIndexedX, false, 2)); //B5
        Disasm.Add(new("ldx", "${0:x2},y", Ldx, DPIndexedY, false, 2)); //B6
        Disasm.Add(new("lda", "[${0:x2}],y", Lda, DPIndirectLongIndexedY, false, 2)); //B7
        Disasm.Add(new("clv", "", Clv, Implied, false, 1)); //B8
        Disasm.Add(new("lda", "${0:x4},y", Lda, AbsoluteIndexedY, false, 3)); //B9
        Disasm.Add(new("tsx", "", Tsx, Implied, false, 1)); //BA
        Disasm.Add(new("tyx", "", Tyx, Implied, false, 1)); //BB
        Disasm.Add(new("ldy", "${0:x4},x", Ldy, AbsoluteIndexedX, false, 3)); //BC
        Disasm.Add(new("lda", "${0:x4},x", Lda, AbsoluteIndexedX, false, 3)); //BD
        Disasm.Add(new("ldx", "${0:x4},y", Ldx, AbsoluteIndexedY, false, 3)); //BE
        Disasm.Add(new("lda", " ${0:x6},x", Lda, AbsoluteLongIndexedX, false, 4)); //BF
        Disasm.Add(new("cpy", "#${0:x2}", Cpy, ImmediateIndex, true, 2)); //C0
        Disasm.Add(new("cmp", "(${0:x2},x)", Cmp, DPIndexedIndirectX, false, 2)); //C1
        Disasm.Add(new("rep", "#${0:x2}", Rep, Immediate, true, 2)); //C2
        Disasm.Add(new("cmp", "sr,s", Cmp, StackRelative, false, 2)); //C3
        Disasm.Add(new("cpy", "${0:x2}", Cpy, DirectPage, false, 2)); //C4
        Disasm.Add(new("cmp", "${0:x2}", Cmp, DirectPage, false, 2)); //C5
        Disasm.Add(new("dec", "${0:x2}", Dec, DirectPage, false, 2)); //C6
        Disasm.Add(new("cmp", "[${0:x2}]", Cmp, DPIndirectLong, false, 2)); //C7
        Disasm.Add(new("iny", "", Iny, Implied, false, 1)); //C8
        Disasm.Add(new("cmp", "#${0:x2}", Cmp, ImmediateMemory, true, 2)); //C9
        Disasm.Add(new("dex", "", Dex, Implied, false, 1)); //CA
        Disasm.Add(new("wai", "", Wai, Implied, false, 1)); //CB
        Disasm.Add(new("cpy", "${0:x4}", Cpy, Absolute, false, 3)); //CC
        Disasm.Add(new("cmp", "${0:x4}", Cmp, Absolute, false, 3)); //CD
        Disasm.Add(new("dec", "${0:x4}", Dec, Absolute, false, 3)); //CE
        Disasm.Add(new("cmp", "${0:x6}", Cmp, AbsoluteLong, false, 4)); //CF
        Disasm.Add(new("bne", "${0:x4}", Bne, ProgramCounterRelative, false, 2)); //D0
        Disasm.Add(new("cmp", "(${0:x2}),y", Cmp, DPIndirectIndexedY, false, 2)); //D1
        Disasm.Add(new("cmp", "(${0:x2})", Cmp, DPIndirect, false, 2)); //D2
        Disasm.Add(new("cmp", "(sr,s),y", Cmp, SRIndirectIndexedY, false, 2)); //D3
        Disasm.Add(new("pei", "(${0:x2})", Pei, StackDPIndirect, false, 2)); //D4
        Disasm.Add(new("cmp", "${0:x2},x", Cmp, DPIndexedX, false, 2)); //D5
        Disasm.Add(new("dec", "${0:x2},x", Dec, DPIndexedX, false, 2)); //D6
        Disasm.Add(new("cmp", "[${0:x2}],y", Cmp, DPIndirectLongIndexedY, false, 2)); //D7
        Disasm.Add(new("cld", "", Cld, Implied, false, 1)); //D8
        Disasm.Add(new("cmp", "${0:x4},y", Cmp, AbsoluteIndexedY, false, 3)); //D9
        Disasm.Add(new("phx", "", Phx, StackPush, false, 1)); //DA
        Disasm.Add(new("stp", "", Stp, Implied, false, 1)); //DB
        Disasm.Add(new("jmp", "[${0:x4}]", Jmp, AbsoluteIndirectLong, false, 3)); //DC
        Disasm.Add(new("cmp", "${0:x4},x", Cmp, AbsoluteIndexedX, false, 3)); //DD
        Disasm.Add(new("dec", "${0:x4},x", Dec, AbsoluteIndexedX, false, 3)); //DE
        Disasm.Add(new("cmp", " ${0:x6},x", Cmp, AbsoluteLongIndexedX, false, 4)); //DF
        Disasm.Add(new("cpx", "#${0:x2}", Cpx, ImmediateIndex, true, 2)); //E0
        Disasm.Add(new("sbc", "(${0:x2},x)", Sbc, DPIndexedIndirectX, false, 2)); //E1
        Disasm.Add(new("sep", "#${0:x2}", Sep, Immediate, true, 2)); //E2
        Disasm.Add(new("sbc", "sr,s", Sbc, StackRelative, false, 2)); //E3
        Disasm.Add(new("cpx", "${0:x2}", Cpx, DirectPage, false, 2)); //E4
        Disasm.Add(new("sbc", "${0:x2}", Sbc, DirectPage, false, 2)); //E5
        Disasm.Add(new("inc", "${0:x2}", Inc, DirectPage, false, 2)); //E6
        Disasm.Add(new("sbc", "[${0:x2}]", Sbc, DPIndirectLong, false, 2)); //E7
        Disasm.Add(new("inx", "", Inx, Implied, false, 1)); //E8
        Disasm.Add(new("sbc", "#${0:x2}", Sbc, ImmediateMemory, true, 2)); //E9
        Disasm.Add(new("nop", "", Nop, Implied, false, 1)); //EA
        Disasm.Add(new("xba", "", Xba, Implied, false, 1)); //EB
        Disasm.Add(new("cpx", "${0:x4}", Cpx, Absolute, false, 3)); //EC
        Disasm.Add(new("sbc", "${0:x4}", Sbc, Absolute, false, 3)); //ED
        Disasm.Add(new("inc", "${0:x4}", Inc, Absolute, false, 3)); //EE
        Disasm.Add(new("sbc", "${0:x6}", Sbc, AbsoluteLong, false, 4)); //EF
        Disasm.Add(new("beq", "${0:x4}", Beq, ProgramCounterRelative, false, 2)); //F0
        Disasm.Add(new("sbc", "(${0:x2}),y", Sbc, DPIndirectIndexedY, false, 2)); //F1
        Disasm.Add(new("sbc", "(${0:x2})", Sbc, DPIndirect, false, 2)); //F2
        Disasm.Add(new("sbc", "(sr,s),y", Sbc, SRIndirectIndexedY, false, 2)); //F3
        Disasm.Add(new("pea", "${0:x4}", Pea, StackAbsolute, false, 3)); //F4
        Disasm.Add(new("sbc", "${0:x2},x", Sbc, DPIndexedX, false, 2)); //F5
        Disasm.Add(new("inc", "${0:x2},x", Inc, DPIndexedX, false, 2)); //F6
        Disasm.Add(new("sbc", "[${0:x2}],y", Sbc, DPIndirectLongIndexedY, false, 2)); //F7
        Disasm.Add(new("sed", "", Sed, Implied, false, 1)); //F8
        Disasm.Add(new("sbc", "${0:x4},y", Sbc, AbsoluteIndexedY, false, 3)); //F9
        Disasm.Add(new("plx", "", Plx, StackPull, false, 1)); //FA
        Disasm.Add(new("xce", "", Xce, Implied, false, 1)); //FB
        Disasm.Add(new("jsr", "(${0:x4},x))", Jsr, AbsoluteIndexedIndirect, false, 3)); //FC
        Disasm.Add(new("sbc", "${0:x4},x", Sbc, AbsoluteIndexedX, false, 3)); //FD
        Disasm.Add(new("inc", "${0:x4},x", Inc, AbsoluteIndexedX, false, 3)); //FE
        Disasm.Add(new("sbc", " ${0:x6},x", Sbc, AbsoluteLongIndexedX, false, 4)); //FF
    }

    //Opcodes

    //AddrMode
    public const int ImmediateMemory = 0x00;
    public const int ImmediateIndex = 0x01;
    public const int DPIndexedIndirectX = 0x02;
    public const int StackRelative = 0x03;
    public const int DirectPage = 0x04;
    public const int DPIndirectLong = 0x05;
    public const int Absolute = 0x06;
    public const int AbsoluteLong = 0x07;
    public const int DPIndirectIndexedY = 0x08;
    public const int DPIndirect = 0x09;
    public const int SRIndirectIndexedY = 0x0A;
    public const int DPIndexedX = 0x0B;
    public const int DPIndirectLongIndexedY = 0x0C;
    public const int AbsoluteIndexedY = 0x0D;
    public const int AbsoluteIndexedX = 0x0E;
    public const int AbsoluteLongIndexedX = 0x0F;
    public const int Accumulator = 0x10;
    public const int ProgramCounterRelative = 0x11;
    public const int StackInterrupt = 0x12;
    public const int ProgramCounterRelativeLong = 0x13;
    public const int Implied = 0x14;
    public const int AbsoluteIndirect = 0x15;
    public const int AbsoluteIndexedIndirect = 0x16;
    public const int AbsoluteIndirectLong = 0x17;
    public const int DPIndexedY = 0x18;
    public const int BlockMove = 0x19;
    public const int StackAbsolute = 0x1A;
    public const int StackDPIndirect = 0x1B;
    public const int StackPCRelativeLong = 0x1C;
    public const int StackPush = 0x1D;
    public const int StackPull = 0x1E;
    public const int Immediate = 0x1F;
    public const int StackRTI = 0x20;
    public const int StackRTL = 0x21;
    public const int StackRTS = 0x22;
    public const int NoMode = 0x23;
}