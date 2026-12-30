using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Gmulator.Core.Snes;

public partial class SnesCpu : IDisposable
{
    protected delegate*<SnesCpu, int, byte, void>* _opcodeTable;
    private bool disposedValue;

    private unsafe void GenerateOpcodeTable()
    {
        _opcodeTable = (delegate*<SnesCpu, int, byte, void>*)NativeMemory.AllocZeroed(256, (nuint)sizeof(delegate*<SnesCpu, void>));
        for (int i = 0; i < 256; i++)
        {
            var method = Disasm[i].Action.Method;
            if (!method.IsStatic)
                throw new InvalidOperationException($"Opcode 0x{i:x2} {method.Name} is not static");

            _opcodeTable[i] = (delegate*<SnesCpu, int, byte, void>)method.MethodHandle.GetFunctionPointer();
        }
    }

    protected unsafe virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            if (disposing)
            {
                // TODO: dispose managed state (managed objects)
            }

            NativeMemory.Free(_opcodeTable);
            _opcodeTable = null;
            disposedValue = true;
        }
    }

    // // TODO: override finalizer only if 'Dispose(bool disposing)' has code to free unmanaged resources
    ~SnesCpu()
    {
        //     // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        Dispose(disposing: false);
    }

    public void Dispose()
    {
        // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
