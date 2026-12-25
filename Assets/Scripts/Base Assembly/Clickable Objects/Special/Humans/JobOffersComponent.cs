using Humans;
using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace JobFind
{
    public struct HumanAssignment
    {
        public Entity human;
        public JobType type;

        public override string ToString()
        {
            return $"{type}: {human.Index}";
        }
    }

    public struct DigAssign
    {
        public int position;
        public Entity assignHuman;
    }

    public struct HumanPositionHandle : IComponentData
    {
        public JobHandle humanPosHandle;
    }

    public struct JobOffersComponent : IComponentData, IDisposable
    {
        //--------------- DIGS --------------\\
        /// <summary>
        /// Absolute world positions of the rocks.
        /// </summary>
        public NativeList<int> digJobs;
        /// <summary>
        /// Stores regions of reachable rocks, for faster pathfinding.
        /// </summary>
        public NativeList<uint> digRegions;
        public NativeList<int> impossibleToDig;


        public NativeHashMap<int, Entity> chunksByPos;
        /// <summary>
        /// Key is position, entity is Human.
        /// </summary>
        public NativeParallelHashMap<int, Entity> assignedDigJobs;


        //------------- STORAGE -----------\\
        /// <summary>
        /// Key is resource type. <br/>
        /// Values is the entity that has space for the resources, can also be .
        /// </summary>
        public NativeParallelMultiHashMap<byte, Entity> StorageEntities;

        /// <summary>
        /// Key is resource type. <br/>
        /// Values is the entity that has atleast some resources.
        /// </summary>
        public NativeParallelMultiHashMap<byte, Entity> SourceEntities;


        //------------- OTHERS -----------\\
        /// <summary>
        /// Key is the target, data is the human an the type of it's assignment.
        /// Works for all but digging
        /// </summary>
        public NativeParallelMultiHashMap<Entity, HumanAssignment> assignedJobs;


        /// <summary>
        /// Jobs that need resources for constructing.
        /// </summary>
        public NativeList<Entity> supplyJobs;
        /*
        public NativeList<Entity> inputSupplyJobs;*/
        public NativeList<Entity> cleanupJobs;


        public NativeList<Entity> filledSupplyJobs;
        /*
        public NativeList<Entity> filledInputSupplyJobs;*/
        public NativeList<Entity> filledCleanupJobs;


        public NativeList<Entity> impossibleSupplyJobs;
        /*
        public NativeList<Entity> impossibleInputSupplyJobs;*/
        public NativeList<Entity> impossibleCleanupJobs;

        /// <summary>
        /// Building to construct (final step)
        /// </summary>
        public NativeList<Entity> constructionJobs;
        public NativeParallelMultiHashMap<int3, Entity> humanPositions;

        public void Dispose()
        {
            if (digJobs.IsCreated)
                digJobs.Dispose();
            if (digRegions.IsCreated)
                digRegions.Dispose();
            if (impossibleToDig.IsCreated)
                impossibleToDig.Dispose();

            if (chunksByPos.IsCreated)
                chunksByPos.Dispose();

            if (supplyJobs.IsCreated)
                supplyJobs.Dispose();
            if (filledSupplyJobs.IsCreated)
                filledSupplyJobs.Dispose();
            if (impossibleSupplyJobs.IsCreated)
                impossibleSupplyJobs.Dispose();

            if (cleanupJobs.IsCreated)
                cleanupJobs.Dispose();
            if (filledCleanupJobs.IsCreated)
                filledCleanupJobs.Dispose();
            if (impossibleCleanupJobs.IsCreated)
                impossibleCleanupJobs.Dispose();

            if (constructionJobs.IsCreated)
                constructionJobs.Dispose();

            if (SourceEntities.IsCreated)
                SourceEntities.Dispose();

            if (StorageEntities.IsCreated)
                StorageEntities.Dispose();

            if (humanPositions.IsCreated)
                humanPositions.Dispose();

            if (assignedDigJobs.IsCreated)
                assignedDigJobs.Dispose();

            if (assignedJobs.IsCreated)
                assignedJobs.Dispose();
        }
    }
    public struct FinishHuman
    {
        public Entity human;
        public bool clear;

        public static FinishHuman Finish(Entity entity) => new() { clear = true, human = entity };
        public static FinishHuman OnlyRemoveJob(Entity entity) => new() { clear = false, human = entity };
    }

    public struct AssignChange
    {
        public Entity humanEntity;
        public bool add;
    }
    public struct JobCancelComponent : IComponentData, IDisposable
    {
        /// <summary>
        /// Canceled by player
        /// </summary>
        public NativeList<int> digsToCancel;
        public NativeList<Entity> constructionsToCancel;
        public NativeList<Entity> supplyCancel;

        public NativeList<Entity> removedBuildigs;

        public NativeList<FinishHuman> finishHuman;
        public NativeList<Entity> cancelHuman;

        public NativeList<AssignChange> workplaceAssignChanges;

        public void Dispose()
        {
            if (digsToCancel.IsCreated)
                digsToCancel.Dispose();


            if (constructionsToCancel.IsCreated)
                constructionsToCancel.Dispose();

            if (supplyCancel.IsCreated)
                supplyCancel.Dispose();

            if (removedBuildigs.IsCreated)
                removedBuildigs.Dispose();

            if (finishHuman.IsCreated)
                finishHuman.Dispose();

            if (cancelHuman.IsCreated)
                cancelHuman.Dispose();

            if (workplaceAssignChanges.IsCreated)
                workplaceAssignChanges.Dispose();
        }

        public void Clear()
        {
            digsToCancel.Clear();
            constructionsToCancel.Clear();
            supplyCancel.Clear();
            removedBuildigs.Clear();
            finishHuman.Clear();
            cancelHuman.Clear();
            workplaceAssignChanges.Clear();
        }
    }

    public struct HumanAssignQuery : IComponentData, IDisposable
    {
        public NativeList<Entity> assigned;
        public NativeList<Entity> unassigned;
        public Entity target;

        public bool isJob;

        public void Dispose()
        {
            assigned.Dispose();
            unassigned.Dispose();
        }
    }
}
