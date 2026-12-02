using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public struct JobOffersComponent : IComponentData, IDisposable
    {
        /// <summary>
        /// Absolute world positions of the rocks.
        /// </summary>
        public NativeList<int> digJobs;
        /// <summary>
        /// Stores regions of reachable rocks, for faster pathfinding.
        /// </summary>
        public NativeList<uint> digRegions;

        public NativeList<int> impossibleToDig;

        public NativeList<DigAssign> assignedDigJobs;
        public NativeList<EntityAssign> assignedConstructionJobs;

        /// <summary>
        /// Key is resource type <br/>
        /// Values is the entity that has atleast some resources
        /// </summary>
        public NativeParallelMultiHashMap<byte, Entity> storagePlaces;

        /*
        /// <summary>
        /// Jobs that need resources for production, etc.
        /// </summary>
        public NativeList<Entity> supplyJobs;
        */

        /// <summary>
        /// Jobs that need resources for constructing.
        /// </summary>
        public NativeList<Entity> supplyJobs;
        public NativeList<Entity> filledSupplyJobs;
        public NativeList<Entity> impossibleSupplyJobs;

        /// <summary>
        /// Building to construct (final step)
        /// </summary>
        public NativeList<Entity> constructionJobs;

        public void Dispose()
        {
            if (digJobs.IsCreated)
                digJobs.Dispose();
            if (digRegions.IsCreated)
                digRegions.Dispose();
            if (impossibleToDig.IsCreated)
                impossibleToDig.Dispose();

            if (supplyJobs.IsCreated)
                supplyJobs.Dispose();
            if (filledSupplyJobs.IsCreated)
                filledSupplyJobs.Dispose();
            if (impossibleSupplyJobs.IsCreated)
                impossibleSupplyJobs.Dispose();

            if (constructionJobs.IsCreated)
                constructionJobs.Dispose();

            if (storagePlaces.IsCreated)
                storagePlaces.Dispose();

            if (assignedDigJobs.IsCreated)
                assignedDigJobs.Dispose();

            if (assignedConstructionJobs.IsCreated)
                assignedConstructionJobs.Dispose();
        }
    }

    public struct DigAssign
    {
        public int position;
        public Entity assignHuman;
    }

    public struct EntityAssign
    {
        public Entity building;
        public Entity assignHuman;
    }


    public struct JobCancelComponent : IComponentData, IDisposable
    {
        /// <summary>
        /// Canceled by player
        /// </summary>
        public NativeList<int> positionsToCancel;
        public NativeList<Entity> constructionsToCancel;
        public NativeList<Entity> supplyCancel;

        public void Dispose()
        {
            if (positionsToCancel.IsCreated)
                positionsToCancel.Dispose();


            if (constructionsToCancel.IsCreated)
                constructionsToCancel.Dispose();

            if (supplyCancel.IsCreated)
                supplyCancel.Dispose();
        }
    }
}
