using Assets.Scripts.Systems.Buildings;
using Pathing;
using System;
using System.Linq;
using Unity.Burst;
using Unity.Entities;
using UnityEngine;

namespace Assets.Scripts.Systems.Human.JobFind
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), BurstCompile]
    public partial struct JobCheckAvailabilitySystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<JobOffersComponent>();
            state.RequireForUpdate<WorldComponent>();
        }

        public void OnUpdate(ref SystemState state)
        {

            var offers = SystemAPI.GetSingleton<JobOffersComponent>();
            var world = SystemAPI.GetSingleton<WorldComponent>();
            
            TestDigs(offers, world);

            TestSupplies(offers, SystemAPI.GetBufferLookup<ConstructionInventory>());
        }

        private static void TestSupplies(in JobOffersComponent offers, BufferLookup<ConstructionInventory> inventories)
        {
            offers.impossibleSupplyJobs.AddRange(offers.supplyJobs);
            offers.supplyJobs.Clear();

            for (int i = offers.impossibleSupplyJobs.Count - 1; i >= 0; i--)// offers.impossibleSupplyJobs var supply in offers.impossibleSupplyJobs)
            {
                var supply = offers.impossibleSupplyJobs[i];
                var invent = inventories[supply];

                foreach (var item in invent)
                {
                    if(offers.SourceEntities.TryGetFirstValue(item.resourceType, out var _, out var _))
                    {
                        offers.supplyJobs.Add(supply);
                        offers.impossibleSupplyJobs.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        private static void TestDigs(in JobOffersComponent offers, in WorldComponent world)
        {
            if (WorldDirty.IsDirty)
            {
                Debug.Log("The world is dirty");

                // CheckRocks

                offers.impossibleToDig.AddRange(offers.digJobs);
                offers.digJobs.Clear();
                offers.digRegions.Clear();

                for (int i = offers.impossibleToDig.Length - 1; i >= 0; i--)
                {
                    int pos = offers.impossibleToDig[i];
                    if (world.path[pos] > 0)
                    {
                        offers.impossibleToDig.RemoveAt(i);
                        offers.digJobs.Add(pos);
                        offers.digRegions.Add(RegionChanges.GetAdjacentRegions(pos, world.offsets, world.regions));
                    }
                }
            }
        }
    }
}
