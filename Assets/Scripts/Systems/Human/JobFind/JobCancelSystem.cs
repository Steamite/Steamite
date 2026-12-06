using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Humans;
using Assets.Scripts.Systems.Buildings;
using Humans;
using JobFind;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Assets.Scripts.Systems.Human.JobFind
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateBefore(typeof(JobCheckAvailabilitySystem))]
    public partial struct JobCancelSystem : ISystem
    {
        static BufferLookup<ConstructionInventory> constructions;
        static BufferLookup<StorageComponent> storages;
        static ComponentLookup<HumanInventory> inventories;

        static JobOffersComponent offers;
        static JobCancelComponent cancels;


        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<JobOffersComponent>();
            state.RequireForUpdate<JobCancelComponent>();
        }

        public void OnUpdate(ref SystemState state)
        {
            offers = SystemAPI.GetSingleton<JobOffersComponent>();
            cancels = SystemAPI.GetSingleton<JobCancelComponent>();

            var humanJobs = SystemAPI.GetComponentLookup<HumanJobData>();
            var remainingTime = SystemAPI.GetComponentLookup<RemainingTime>();
            var pathfind = SystemAPI.GetComponentLookup<PathfindComponent>();
            var positionNodes = SystemAPI.GetBufferLookup<PositionNode>();

            constructions = SystemAPI.GetBufferLookup<ConstructionInventory>();
            storages = SystemAPI.GetBufferLookup<StorageComponent>();
            inventories = SystemAPI.GetComponentLookup<HumanInventory>();


            foreach (var item in cancels.finishHuman)
            {
                FreeHuman(humanJobs, remainingTime, pathfind, positionNodes, item);
            }
            foreach (var item in cancels.cancelHuman)
            {
                Interrupt(humanJobs, remainingTime, pathfind, positionNodes, item);
            }


            CancelDigs(humanJobs, remainingTime, pathfind, positionNodes);
            CancelConstruction(humanJobs, remainingTime, pathfind, positionNodes);

            cancels.finishHuman.Clear();
            cancels.cancelHuman.Clear();
        }

        /// <summary>
        /// Human completed the job normally, if clear is false the human already has a new job that doesn't need cleaning.
        /// </summary>
        /// <param name="humans"></param>
        /// <param name="times"></param>
        /// <param name="pathfind"></param>
        /// <param name="positionNodes"></param>
        /// <param name="finishHuman"></param>
        /// <param name="offers"></param>
        static void FreeHuman(
            ComponentLookup<HumanJobData> humans,
            ComponentLookup<RemainingTime> times,
            ComponentLookup<PathfindComponent> pathfind,
            BufferLookup<PositionNode> positionNodes,
            FinishHuman finishHuman)
        {
            Entity humanEntity = finishHuman.human;

            var data = humans[humanEntity];

            if (finishHuman.clear)
                Clear(pathfind, positionNodes, humans, times, humanEntity);

            switch (data.jobType)
            {
                case JobType.Free:
                    Debug.LogError("Why - I'm already free!?");
                    break;
                case JobType.Dig:
                    offers.assignedDigJobs.Remove(data.targetPosition);
                    break;
                case JobType.Fulltime:
                    break;
                case JobType.Construct:
                case JobType.Supply:
                    RemoveAssignedJob(humanEntity, offers.assignedJobs, data.buildingInterest);
                    break;
                case JobType.Pickup:
                    RemoveAssignedJob(humanEntity, offers.assignedJobs, data.buildingInterest);
                    if (finishHuman.clear == false)
                    {
                        var rw = humans.GetRefRW(humanEntity);
                        rw.ValueRW.jobType = JobType.Supply;
                        rw.ValueRW.buildingInterest = rw.ValueRO.destinationInterest;
                        rw.ValueRW.destinationInterest = Entity.Null;
                    }
                    break;
            }
        }

        static void ResourceClear(HumanJobData job, RefRW<HumanInventory> inventory)
        {
            ResourceOrderUtil.UnOrderResource(
                constructions,
                storages,
                offers.SourceEntities,
                job,
                inventory.ValueRO);

            inventory.ValueRW.ordered = 0;
            if (inventory.ValueRO.stored > 0)
            {
                inventory.ValueRW.stored = 0;
                // Do as the log says
                Debug.LogError("Handle cleaning up");
            }
        }

        static void Clear(
            ComponentLookup<PathfindComponent> pathfind,
            BufferLookup<PositionNode> positionNodes,
            ComponentLookup<HumanJobData> humans, 
            ComponentLookup<RemainingTime> times,
            Entity humanEntity)
        {
            RefRW<HumanJobData> humanData = humans.GetRefRW(humanEntity);

            times.SetComponentEnabled(humanEntity, false);
            humans.SetComponentEnabled(humanEntity, false);

            var invent = inventories.GetRefRW(humanEntity);
            if (invent.ValueRO.ordered > 0 || invent.ValueRO.stored > 0)
            {
                ResourceClear(humanData.ValueRO, invent);
            }

            humanData.ValueRW.Clear();

            var path = pathfind.GetRefRW(humanEntity);
            var nodes = positionNodes[humanEntity];

            if (path.ValueRO.currentWaypoint > -1)
            {
                var node = nodes[path.ValueRO.currentWaypoint];
                nodes.Clear();

                nodes.Add(node);
                path.ValueRW.currentWaypoint = 0;
            }
            else
                nodes.Clear();
        }

        static void RemoveAssignedJob(Entity humanEntity, NativeParallelMultiHashMap<Entity, HumanAssignment> assignedJobs, Entity targetEntity)
        {
            assignedJobs.TryGetFirstValue(targetEntity, out var assignment, out var it);
            do
            {
                if (assignment.human == humanEntity)
                {
                    assignedJobs.Remove(it);
                    break;
                }
            } while (assignedJobs.TryGetNextValue(out assignment, ref it));
        }

        #region Interrupt
        static void Interrupt(
            ComponentLookup<HumanJobData> humans,
            ComponentLookup<RemainingTime> times,
            ComponentLookup<PathfindComponent> pathfind,
            BufferLookup<PositionNode> positionNodes,
            Entity humanEntity)
        {
            throw new NotImplementedException();

            Clear(pathfind, positionNodes, humans, times, humanEntity);

            var data = humans[humanEntity];
            switch (data.jobType)
            {
                case JobType.Free:
                    Debug.LogError("Why - I'm already free!?");
                    break;
                case JobType.Dig:
                    offers.assignedDigJobs.Remove(data.targetPosition);
                    offers.impossibleToDig.Add(data.targetPosition);
                    break;
                case JobType.Construct:
                    //MoveJob(humanEntity, )
                    break;
                case JobType.Pickup:
                case JobType.Supply:
                    //RemoveAssignedJob(humanEntity, offers.assignedJobs, data.buildingInterest);
                    break;
            }

        }
        static void MoveJob(Entity humanEntity, NativeParallelMultiHashMap<Entity, HumanAssignment> assignedJobs, Entity targetEntity, JobType type, ref NativeList<Entity> jobArrs)
        {
            assignedJobs.TryGetFirstValue(targetEntity, out var assignment, out var it);
            do
            {
                if (assignment.human == humanEntity && assignment.type == type)
                {
                    assignedJobs.Remove(it);
                    jobArrs.Add(targetEntity);
                    break;
                }
            } while (assignedJobs.TryGetNextValue(out assignment, ref it));
        }
        #endregion 
    }
}
