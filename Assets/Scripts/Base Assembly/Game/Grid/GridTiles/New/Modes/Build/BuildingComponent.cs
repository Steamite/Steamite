using System;
using ResourceInterface;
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

    public struct ConstructionTag : IComponentData
    {
        public bool finished;
    }

    /// <summary>
    /// Marks a production building (tag for filtering, might add a buffer link for assigned humans)
    /// </summary>
    public struct ProductionBuildingTag : IComponentData
    {
        
    }

    /// <summary>
    /// Hold information about assigned worker, be carefull to manage it well
    /// </summary>
    public struct AssignLimit : IComponentData
    {
        public byte limit;
        public byte current;
    }

    public struct FrameProgressComponent: IComponentData
    {
        public float change;
    }

    public struct ProgressComponent : IComponentData
    {
        public float currentProgress;
        public float targetProgress;
        public bool hasChanged;
    }


    /// <summary>
    /// Works for both constructions and productions.
    /// </summary>
    [InternalBufferCapacity(3)]
    public struct InputResourceBuffer : IBufferElementData, IDoubleResourceElementData
    {
        public byte resourceType;
        public byte stored;
        public byte ordered;
        public byte cost;

        public readonly byte SecondAmmount => cost;

        public readonly byte Ammount => stored;

        public readonly byte Type => resourceType;

        public readonly override string ToString()
        {
            return $"type: {resourceType} stored: {stored} / {cost}";
        }

        public readonly string ToStringManaged()
        {
            return $"type: {ResFluidTypes.GetResByIndex(resourceType).Name}, stored: {stored} / {cost}";
        }

        public InputResourceBuffer(IDoubleResourceElementData data)
        {
            resourceType = data.Type;
            stored = data.Ammount;
            cost = data.SecondAmmount;
            
            ordered = 0;
        }
        public InputResourceBuffer(IResourceElementData data)
        {
            resourceType = data.Type;
            stored = 0;
            cost = data.Ammount;
            
            ordered = 0;
        }
    }


    /// <summary>
    /// Temporary holds input resource for the default recipe.
    /// </summary>
    [InternalBufferCapacity(3)]
    public struct TempProdInputBuffer : IBufferElementData, IResourceElementData
    {
        public byte ammount;
        public byte type;


        public readonly byte Ammount => ammount;
        public readonly byte Type => type;
        public TempProdInputBuffer(IResourceElementData data)
        {
            type = data.Type;
            ammount = data.Ammount;
        }
    }
    
    public struct TempProdTime : IComponentData
    {
        public float targetTime;
    }
}