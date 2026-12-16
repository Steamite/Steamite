using System;
using Unity.Entities;

namespace Assets.Scripts.Systems.Buildings
{
    [Flags]
    public enum BuildingState : byte
    {
        None = 0,
        Constructing = 1,
        Deconstructing = 1 << 1,
        WaitingForResources = 1 << 2,
        OutputFull = 1 << 3,
        NoSource = 1 << 4
    }

    public struct BuildingComponent : IComponentData
    {
        public int listIndex;
        //public int 
        public BuildingState state;
    }

    public struct Construction : IComponentData {}

    public struct ProgressComponent : IComponentData
    {
        public float currentProgress;
        public float maxProgress;
        public bool hasChanged;
    }


    /// <summary>
    /// Works for both constructions and productions.
    /// </summary>
    [InternalBufferCapacity(3)]
    public struct InputResources : IBufferElementData
    {
        public byte resourceType;
        public byte stored;
        public byte ordered;
        public byte cost;

        public readonly override string ToString()
        {
            return $"type: {resourceType} stored: {stored} / {cost}";
        }

        public readonly string ToStringManaged()
        {
            return $"type: {ResFluidTypes.GetResByIndex(resourceType).Name}, stored: {stored} / {cost}";
        }
    }
}
