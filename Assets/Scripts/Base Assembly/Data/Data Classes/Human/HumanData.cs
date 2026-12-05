using System;
using System.Collections.Generic;
using System.Text;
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
        public Entity buildingInterest;
        public Entity destinationInterest;

        public JobType jobType;
        public void Clear()
        {
            targetLevel = -1;
            targetPosition = -1;
            buildingInterest = Entity.Null;
            destinationInterest = Entity.Null;
            jobType = JobType.Free;
        }
    }

    public struct RemainingTime : IComponentData, IEnableableComponent
    {
        public float remainingTime;

    }

    public enum JobType : short
    {
        Free,
        Dig,
        Construct,
        Pickup,
        Supply,
        Fulltime,

        //////////////////////
        
        /*Const,
        Prods,
        Clean*/
    }
}
