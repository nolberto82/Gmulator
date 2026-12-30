using static Gmulator.Interfaces.IMmu;

namespace Gmulator.Shared
{
    public struct MemoryMap
    {
        public enum Kind : byte
        {
            OpenBus, Rom, Wram, Sram, Hram,
            Iram, Ppu, Apu, Oram, PpuReg,
            IoReg, Sa1Reg, GsuReg, DspReg,
            Cx4eg, CheatRom
        }

        public struct MemoryHandler
        {
            public Kind Kind;
            public RamType Type;
            public int Mask;
            public int Offset;
        }

        public MemoryHandler[] Handlers { get; set; }
        private readonly int _size;

        public MemoryMap(int size)
        {
            _size = size;
            Handlers = new MemoryHandler[size];
            for (int i = 0; i < size; i++)
                Handlers[i] = new();
        }

        private readonly int GetHandlerIndex(int bank, int addr)
        {
            return _size == 0x1000 ? (bank << 4) | (addr >> 12) : addr;
        }

        public readonly void Wram(int bankStart, int bankEnd, int addrStart, int addrEnd)
        {
            int offset = 0;
            for (int i = bankStart; i <= bankEnd; i++)
            {
                for (int j = addrStart; j <= addrEnd; j += 0x1000)
                {
                    ref var h = ref Handlers[GetHandlerIndex(i, j)];
                    h.Offset = offset;
                    h.Kind = Kind.Wram;
                    h.Type = RamType.Wram;
                    h.Mask = addrEnd - addrStart;
                    offset += 0x1000;
                }
                if (addrEnd == 0x1fff)
                    offset = 0;
            }
        }

        public readonly void Sram(int bankStart, int bankEnd, int addrStart, int addrEnd, int mmcbank = 0, RamType type = RamType.Sram, Kind kind = Kind.Sram)
        {
            int offset = 0;
            for (int i = bankStart; i <= bankEnd; i++)
            {
                if ((i % 2) == 0)
                    offset = 0;
                for (int j = addrStart; j <= addrEnd; j += 0x1000)
                {
                    ref var h = ref Handlers[GetHandlerIndex(i, j)];
                    h.Offset = offset | mmcbank * 2 * 0x1000;
                    h.Kind = kind;
                    h.Type = type;
                    h.Mask = addrEnd - addrStart;
                    offset += 0x1000;
                }
                if (addrStart == 0x6000)
                    offset = 0;
            }
        }

        public readonly void Register(int bankStart, int bankEnd, int addrStart, int addrEnd, Kind kind)
        {
            int offset = 0;
            for (int i = bankStart; i <= bankEnd; i++)
            {
                for (int j = addrStart; j <= addrEnd; j += 0x1000)
                {
                    ref var h = ref Handlers[GetHandlerIndex(i, j)];
                    h.Offset = addrStart + offset;
                    h.Kind = kind;
                    h.Type = RamType.Register;
                    offset += 0x1000;
                }
            }
        }

        public readonly void LoRom(int bankStart, int bankEnd, int addrStart, int addrEnd, int romLength)
        {
            int offset = 0;
            for (int i = bankStart; i <= bankEnd; i++)
            {
                for (int j = addrStart; j <= addrEnd; j += 0x1000)
                {
                    ref var h = ref Handlers[GetHandlerIndex(i, j)];
                    h.Kind = Kind.Rom;
                    h.Type = RamType.Rom;
                    h.Mask = GetRomMaskAndWrap(offset, romLength, out int wrappedOffset);
                    h.Offset = wrappedOffset;
                    offset += 0x1000;
                }
            }
        }

        public readonly void HiRom(int bankStart, int bankEnd, int addrStart, int addrEnd, int romLength, int add = 0)
        {
            int offset = addrStart;
            for (int i = bankStart; i <= bankEnd; i++)
            {
                for (int j = addrStart; j <= addrEnd; j += 0x1000)
                {
                    ref var h = ref Handlers[GetHandlerIndex(i, j)];
                    h.Offset = add == 0x400 ? 0x400000 + offset : offset;
                    h.Kind = Kind.Rom;
                    h.Type = RamType.Rom;
                    h.Mask = GetRomMaskAndWrap(h.Offset, romLength, out int wrappedOffset);
                    h.Offset = wrappedOffset;
                    offset += 0x1000;
                }
                offset += addrStart;
            }
        }

        public readonly void Iram(int bankStart, int bankEnd, int addrStart, int addrEnd)
        {
            int offset = 0;
            for (int i = bankStart; i <= bankEnd; i++)
            {
                for (int j = addrStart; j <= addrEnd; j += 0x1000)
                {
                    ref var h = ref Handlers[GetHandlerIndex(i, j)];
                    h.Offset = offset;
                    h.Kind = Kind.Iram;
                    h.Type = RamType.Iram;
                    offset += 0x1000;
                }
            }
        }

        public readonly void Set(int bank_s, int bank_e, int addr_s, int addr_e, RamType type, Kind kind, int add, int mmcbank = 0)
        {
            int page = 0;
            int offset = 0;
            for (int i = bank_s; i <= bank_e; i++)
            {
                if (addr_e - addr_s <= 0x1fff)
                    offset = 0;

                for (int j = addr_s; j <= addr_e; j += add)
                {
                    ref var h = ref Handlers[GetHandlerIndex(i, j)];
                    h.Offset = offset | mmcbank;
                    h.Kind = kind;
                    h.Type = type;
                    offset += 0x1000;
                }
                page++;
            }
        }

        private static int GetRomMaskAndWrap(int rawOffset, int romLength, out int wrappedOffset)
        {
            if ((romLength & (romLength - 1)) == 0)
            {
                int mask = romLength - 1;
                wrappedOffset = rawOffset & mask;
                return mask;
            }

            wrappedOffset = rawOffset % romLength;
            return 0xFFFFFF;
        }
    }
}
