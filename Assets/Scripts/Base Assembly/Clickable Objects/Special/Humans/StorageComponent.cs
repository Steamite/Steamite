using Unity.Entities;
using UnityEngine.Rendering;
using UnityEngine.SocialPlatforms.Impl;

namespace JobFind
{
    [InternalBufferCapacity(5)]
    public struct StorageComponent : IBufferElementData
    {
        public byte resType;
        public byte amountReal;
        public byte amountAvailable;

        public override string ToString()
        {
            return $"type: {ResFluidTypes.GetResByIndex(resType).Name}, {amountReal} ({amountAvailable})";
        }
    }
}