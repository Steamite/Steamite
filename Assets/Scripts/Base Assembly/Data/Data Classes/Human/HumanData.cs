using System;
using Unity.Entities;
using Unity.Mathematics;

namespace Humans
{
    //[InternalBufferCapacity(3)]
    public struct HumanInventory : IComponentData
    {
        /// <summary>
        /// 0 - 3
        /// 4 - 7
        /// </summary>
        public byte type;
        public byte stored;
        /// <summary>
        /// can be theoreticaly remove (and use just stored, if there's one storage trip)
        /// </summary>
        public byte ordered;

        public override string ToString()
        {
            if (type == byte.MaxValue)
                return "";
            return $"type: {ResFluidTypes.GetResByIndex(type).Name}: {stored} ({ordered})";
        }
    }

    public struct HumanReferences : IComponentData
    {
        public Entity interest;
        public Entity destination;
        public Entity house;
    }

    public struct PathfindComponent : IComponentData
    {
        public float3 position;
        public int currentWaypoint;
        public float speed;
    }


    [InternalBufferCapacity(20)]
    public struct PositionNode : IBufferElementData
    {
        public float3 position;
    }


    /// <summary>
    /// Enabled only the worker has an active job
    /// </summary>
    public struct HumanJobData : IComponentData, IEnableableComponent
    {
        public int targetLevel;
        public int targetPosition;
        public Entity currentInterest;
        public Entity destinationInterest;

        /// <summary>
        /// Prefer <strong>if</strong> statements instead of <strong>switch</strong>,
        /// since it's a flag and can have multiple states can be on at the same time.
        /// </summary>
        public JobType jobType;
        public void Clear()
        {
            targetLevel = -1;
            targetPosition = -1;
            currentInterest = Entity.Null;
            destinationInterest = Entity.Null;
            jobType = JobType.Free;
        }
    }

    public struct RemainingTime : IComponentData, IEnableableComponent
    {
        public float remainingTime;

    }

    [Flags]
    public enum JobType : byte
    {
        Free = 0,
        Dig = 0x1 << 1,
        Construct = 0x1 << 2,
        Pickup = 0x1 << 3,
        Supply = 0x1 << 4,
        Fulltime = 0x1 << 5,
    }
}
