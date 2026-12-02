using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using Assets.Scripts.Systems.Buildings;
using Assets.Scripts.Systems.Human.JobFind;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UIElements;

namespace JobFind
{
    public class JobOfferManager : MonoBehaviour, IBeforeLoad, IDigManager
    {
        Entity jobEntity;
        JobOffersComponent offers;
        JobCancelComponent cancels;

        NativeList<int> toDigMarks;

        private void OnDestroy()
        {
            if (toDigMarks.IsCreated)
                toDigMarks.Dispose();

            offers.Dispose();
            cancels.Dispose();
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
                cancels.positionsToCancel.AddRange(toDigMarks);
            }
            toDigMarks.Clear();
        }

        public void AddConstructionJob(Entity ent)
        {
            // ignore loaded, will pull later
            /*if(jobEntity != Entity.Null)
            {*/
                offers.constructionJobs.Add(ent);
            //}
        }


        public void AddSupplyJob(Entity ent)
        {
            /*if(jobEntity != Entity.Null)
            {

            }*/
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
                impossibleToDig = new NativeList<int>(50, Allocator.Persistent),
                assignedDigJobs = new NativeList<DigAssign>(10, Allocator.Persistent),

                assignedConstructionJobs = new NativeList<EntityAssign>(10, Allocator.Persistent),
                constructionJobs = new NativeList<Entity>(20, Allocator.Persistent),

                supplyJobs = new NativeList<Entity>(20, Allocator.Persistent),
                filledSupplyJobs = new NativeList<Entity>(20, Allocator.Persistent),
                impossibleSupplyJobs = new NativeList<Entity>(20, Allocator.Persistent),

                storagePlaces = new NativeParallelMultiHashMap<byte, Entity>(50, Allocator.Persistent)
            };

            cancels = new()
            {
                constructionsToCancel = new NativeList<Entity>(10, Allocator.Persistent),
                supplyCancel = new NativeList<Entity>(10, Allocator.Persistent),
                positionsToCancel = new NativeList<int>(10, Allocator.Persistent)
            };

            manager.AddComponentData(jobEntity, offers);
            manager.AddComponentData(jobEntity, cancels);
        }

        public static JobOfferManager instance;

        public bool GetAssignedHuman(int globalPosition, out Entity assigned) 
        {
            foreach (var item in offers.assignedDigJobs)
            {
                if(item.position == globalPosition)
                {
                    assigned = item.assignHuman;
                    return true;
                }
            }

            assigned = default;
            return false;
        }

        public void AddStorage(byte type, Entity ent)
        {
            offers.storagePlaces.Add(type, ent);
        }

        public void RemoveStorage(byte type, Entity ent)
        {
            offers.storagePlaces.Remove(type, ent);
        }
    }
}
