using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Buildings
{
    [InternalBufferCapacity(3)]
    public struct ProductionData : IBufferElementData
    {
        public byte type;
        public byte stored;
        public byte needed;
    }
}
