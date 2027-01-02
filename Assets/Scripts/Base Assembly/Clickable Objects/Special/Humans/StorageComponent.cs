using ResourceInterface;
using Unity.Entities;

namespace JobFind
{
    [InternalBufferCapacity(5)]
    public struct StorageBuffer : IBufferElementData, IDoubleResourceElementData
    {
        public byte resourceType;
        public byte amountReal;
        public byte amountAvailable;

        public readonly byte SecondAmmount => amountAvailable;

        public readonly byte Ammount => amountReal;

        public readonly byte Type => resourceType;

        public override string ToString()
        {
            return $"type: {ResFluidTypes.GetResByIndex(resourceType).Name}, {amountReal} ({amountAvailable})";
        }

        public StorageBuffer(IDoubleResourceElementData doubleResourceElementData)
        {
            resourceType = doubleResourceElementData.Type;
            amountReal = doubleResourceElementData.Ammount;
            amountAvailable = doubleResourceElementData.SecondAmmount;
        }
    }
}