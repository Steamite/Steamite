using ResourceInterface;
using Unity.Entities;

namespace JobFind
{
    [InternalBufferCapacity(5)]
    public struct StorageComponent : IBufferElementData, IDoubleResourceElementData
    {
        public byte resourceType;
        public byte amountReal;
        public byte amountAvailable;

        public byte Cost => amountAvailable;

        public byte Ammount => amountReal;

        public byte Type => resourceType;

        public override string ToString()
        {
            return $"type: {ResFluidTypes.GetResByIndex(resourceType).Name}, {amountReal} ({amountAvailable})";
        }
    }
}