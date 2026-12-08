using System;
using System.Collections.Generic;
using System.Text;

namespace Gmulator.Interfaces;

public interface IApu
{
    List<RegisterInfo> GetState();
    void Save(BinaryWriter bw);
    void Load(BinaryReader br);
}
