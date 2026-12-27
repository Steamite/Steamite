
using ResourceInterface;
using Unity.Entities;

namespace JobFind
{
    [InternalBufferCapacity(5)]

    public struct ProductionYieldComponent : IBufferElementData, IResourceElementData
    {
        public byte resourceType;
        public byte yield;

        public readonly byte Type => resourceType;
        public readonly byte Ammount => yield;

        public ProductionYieldComponent(IResourceElementData data)
        {
            resourceType = data.Type;
            yield = data.Ammount;
        }
    }
}