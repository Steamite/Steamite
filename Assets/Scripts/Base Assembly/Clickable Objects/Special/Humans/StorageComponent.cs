using Unity.Entities;
using UnityEngine.Rendering;
using UnityEngine.SocialPlatforms.Impl;

namespace JobFind
{
    [InternalBufferCapacity(5)]
    public struct StorageComponent : IBufferElementData
    {
        public byte resourceType;
        public byte amountReal;
        public byte amountAvailable;

        public override string ToString()
        {
            return $"type: {ResFluidTypes.GetResByIndex(resourceType).Name}, {amountReal} ({amountAvailable})";
        }
    }
}