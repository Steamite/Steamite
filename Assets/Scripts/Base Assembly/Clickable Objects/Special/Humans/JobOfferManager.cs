using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using Assets.Scripts.Systems.Buildings;
using Humans;
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Scripting.LifecycleManagement;
using Unity.Transforms;
using UnityEngine;

namespace JobFind
{
    public partial class JobOfferManager : MonoBehaviour, IBeforeLoad
    {
        Entity jobEntity;
        JobOffersComponent offers;
        JobCancelComponent cancels;
        HumanAssignQuery assignQuery;

        NativeList<int> toDigMarks;

        [AutoStaticsCleanup] public static JobOfferManager instance;


        private void OnDestroy()
        {
            if (toDigMarks.IsCreated)
                toDigMarks.Dispose();

            offers.Dispose();
            cancels.Dispose();
            assignQuery.Dispose();
        }

        public void ResetMark()
        {
            toDigMarks.Clear();
        }

        public void MarkTile(int mark)
        {
            toDigMarks.Add(mark);
        }

        public void ApplyMark(bool add)
        {
            if (add)
            {
                GridWorld world = SceneRefs.World;
                foreach (var item in toDigMarks)
                {
                    if (world.path[item] > 0)
                    {
                        offers.digJobs.Add(item);
                        offers.digRegions.Add(RegionChanges.GetAdjacentRegions(item, world.offsets, world.pathRegions));
                    }
                    else
                    {
                        offers.impossibleToDig.Add(item);
                    }
                }
            }
            else
            {
                cancels.digsToCancel.AddRange(toDigMarks);
            }
            toDigMarks.Clear();
        }

        public void AddConstructionJob(Entity ent)
        {
            offers.constructionJobs.Add(ent);
        }


        public void AddSupplyJob(Entity ent)
        {
            offers.supplyJobs.Add(ent);
        }

        public void CancelConstructionJob(Entity toCancel)
        {
            cancels.constructionsToCancel.Add(toCancel);
        }

        public void BeforeInit()
        {
            instance = this;

            EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;
            jobEntity = manager.CreateEntity();

            toDigMarks = new NativeList<int>(10, Allocator.Persistent);

            offers = new()
            {
                digJobs = new NativeList<int>(50, Allocator.Persistent),
                digRegions = new NativeList<uint>(50, Allocator.Persistent),
                chunksByPos = new NativeHashMap<int, Entity>(20, Allocator.Persistent),
                impossibleToDig = new NativeList<int>(50, Allocator.Persistent),
                assignedDigJobs = new NativeParallelHashMap<int, Entity>(30, Allocator.Persistent),

                assignedJobs = new NativeParallelMultiHashMap<Entity, HumanAssignment>(50, Allocator.Persistent),
                constructionJobs = new NativeList<Entity>(20, Allocator.Persistent),

                supplyJobs = new NativeList<Entity>(20, Allocator.Persistent),
                filledSupplyJobs = new NativeList<Entity>(20, Allocator.Persistent),
                impossibleSupplyJobs = new NativeList<Entity>(20, Allocator.Persistent),

                cleanupJobs = new NativeList<Entity>(20, Allocator.Persistent),
                filledCleanupJobs = new NativeList<Entity>(20, Allocator.Persistent),
                impossibleCleanupJobs = new NativeList<Entity>(20, Allocator.Persistent),

                SourceEntities = new NativeParallelMultiHashMap<byte, Entity>(50, Allocator.Persistent),
                StorageEntities = new NativeParallelMultiHashMap<byte, Entity>(50, Allocator.Persistent),
                humanPositions = new NativeParallelMultiHashMap<int3, Entity>(10, Allocator.Persistent),
            };

            cancels = new()
            {
                constructionsToCancel = new NativeList<Entity>(10, Allocator.Persistent),
                supplyCancel = new NativeList<Entity>(10, Allocator.Persistent),
                removedBuildigs = new NativeList<Entity>(10, Allocator.Persistent),
                digsToCancel = new NativeList<int>(10, Allocator.Persistent),
                cancelHuman = new NativeList<Entity>(10, Allocator.Persistent),
                workplaceAssignChanges = new NativeList<AssignChange>(10, Allocator.Persistent),
                finishHuman = new NativeList<FinishHuman>(10, Allocator.Persistent),
            };

            assignQuery = new()
            {
                unassigned = new NativeList<Entity>(10, Allocator.Persistent),
                assigned = new NativeList<Entity>(10, Allocator.Persistent),
                target = Entity.Null,
                isJob = true
            };

            manager.AddComponentData(jobEntity, offers);
            manager.AddComponentData(jobEntity, cancels);
            manager.AddComponentData(jobEntity, assignQuery);
            manager.AddComponentData(jobEntity, new HumanPositionHandle());
        }

        public bool GetAssignedHuman(int globalPosition, out Entity assigned)
        {
            if (offers.assignedDigJobs.TryGetValue(globalPosition, out assigned))
            {
                return true;
            }
            return false;
        }

        public NativeParallelMultiHashMap<Entity, HumanAssignment>.Enumerator GetAssignedHumans(Entity target)//, List<Entity> entities)
        {
            return offers.assignedJobs.GetValuesForKey(target);
        }

        public IEnumerable<Entity> GetAssignedHumans(Entity building, JobType fullTime)
        {
            List<Entity> entities = new();
            foreach (var item in offers.assignedJobs.GetValuesForKey(building))
            {
                if ((item.type & fullTime) == fullTime)
                    entities.Add(item.human);
            }

            return entities;
        }


        public void AddStorage(byte type, byte ammount, Entity ent)
        {
            if(ammount > 0)
                offers.SourceEntities.Add(type, ent);
            offers.StorageEntities.Add(type, ent);
        }

        public void RemoveStorage(byte type, Entity ent)
        {
            offers.SourceEntities.Remove(type, ent);
            offers.StorageEntities.Remove(type, ent);
        }

        public void RemoveStorageAll(Entity entity, DynamicBuffer<StorageBuffer> storage)
        {
            foreach (var item in storage)
            {
                RemoveStorage(item.resourceType, entity);
            }
        }

        public void RemoveBuilding(Entity buildEntity)
        {
            var manager = World.DefaultGameObjectInjectionWorld.EntityManager;

            if (manager.HasComponent<ConstructionTag>(buildEntity))
            {
                CancelConstructionJob(buildEntity);
            }

            if (manager.HasComponent<StorageBuffer>(buildEntity))
            {
                RemoveStorageAll(buildEntity, manager.GetBuffer<StorageBuffer>(buildEntity));
            }
            cancels.removedBuildigs.Add(buildEntity);
        }

        public bool GetChunkAtPosition(int globalPos, out float instanceId, out Entity entity)
        {
            var manager = World.DefaultGameObjectInjectionWorld.EntityManager;
            if (offers.chunksByPos.TryGetValue(globalPos, out entity))
            {
                instanceId = manager.GetComponentData<EntitySelectionId>(entity).Value;
                return true;
            }
            instanceId = -1;
            return false;
        }

        /// <summary>
        /// Might become slow if there's a lot of chunks, but since this doesn't happen frequently...
        /// It's probably a better solution than saving positions on each chunk seperetly.
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public float3 GetChunkPosition(Entity entity, int2 ab)
        {
            var world = SceneRefs.World;
            for (int x = 0; x < 5; x++)
            {
                int3 pos = new(ab.x, x, ab.y);
                int key = Recalculation.GlobalIndexFromGlobalPos(pos, world.GridSizeScaled, world.LargestLevelDimensionScaled);
                if(offers.chunksByPos.TryGetValue(key, out Entity test) && test.Equals(entity))
                {
                    return pos + new float3(0.5f, 0.5f, 0.5f);
                }
            }
            return new float3(world.LargestLevelDimensionScaled / 2, world.CurrentLevelIndex, world.LargestLevelDimensionScaled / 2);
            
            /* var entities = offers.chunksByPos.GetValueArray(Allocator.TempJob);

            int i = 0, count = entities.Length;
            for (i = 0; i < count; i++)
            {
                if(entities[i].Equals(entity))
                    break;
            }

            entities.Dispose();
            if(i == count)
                return new float3(-1);

            var positions = offers.chunksByPos.GetKeyArray(Allocator.TempJob);
            int global = positions[i];
            positions.Dispose();

            return Recalculation.GlobalPosFromGlobalIndex(global, world.LargestLevelDimensionScaled, world.GridSizeScaled) + new float3(0.5f, 0.5f, 0.5f); */
        }


        public NativeList<HumanHoverPos> GetHumansAround(int2 worldPos, int currentLevelIndex, ref NativeList<int3> visitedChunks)
        {
            var manager = World.DefaultGameObjectInjectionWorld.EntityManager;
            manager.GetComponentData<HumanPositionHandle>(jobEntity).humanPosHandle.Complete();
            NativeList<HumanHoverPos> positions = new(5, Allocator.TempJob);
            for (int i = worldPos.x - 1; i <= worldPos.x + 1; i++)
            {
                for (int j = worldPos.y - 1; j <= worldPos.y + 1; j++)
                {
                    int3 testPos = new(i, currentLevelIndex, j);
                    if (visitedChunks.Contains(testPos))
                        continue;
                    visitedChunks.Add(testPos);

                    foreach (var item in offers.humanPositions.GetValuesForKey(testPos))
                    {
                        positions.Add(new()
                        {
                            humanEntity = item,
                            realPos = manager.GetComponentData<LocalTransform>(item).Position
                        });
                    }
                }
            }

            return positions;
        }

        public HumanAssignQuery GetHumanAssignLists(Entity building, bool isProd, EntityManager manager)
        {
            assignQuery.isJob = isProd;
            assignQuery.target = building;
            manager.SetComponentData<HumanAssignQuery>(jobEntity, assignQuery);
            return assignQuery;
        }

        public void ClearQuery()
        {
            assignQuery.target = Entity.Null;
            World.DefaultGameObjectInjectionWorld.EntityManager
                .SetComponentData<HumanAssignQuery>(jobEntity, assignQuery);
        }

        public void Assign(AssignChange assignChange)
        {
            cancels.workplaceAssignChanges.Add(assignChange);
        }

    }
    public struct HumanHoverPos
    {
        public float3 realPos;
        public Entity humanEntity;
    }

}