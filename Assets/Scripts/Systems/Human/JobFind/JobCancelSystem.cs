using Humans;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.JobFind
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateBefore(typeof(JobCheckAvailabilitySystem))]
    public partial struct JobCancelSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<JobOffersComponent>();
            state.RequireForUpdate<JobCancelComponent>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var offers = SystemAPI.GetSingleton<JobOffersComponent>();
            var cancels = SystemAPI.GetSingleton<JobCancelComponent>();


            var humans = SystemAPI.GetComponentLookup<HumanJobData>();
            var times = SystemAPI.GetComponentLookup<RemainingTime>();
            var pathfind = SystemAPI.GetComponentLookup<PathfindComponent>();
            var positionNodes = SystemAPI.GetBufferLookup<PositionNode>();
            CancelDigs(offers, cancels, humans, times, pathfind, positionNodes);

            foreach (var item in cancels.constructionsToCancel)
            {
                bool found = false;
                for (int i = 0; i < offers.constructionJobs.Count; i++)
                {
                    if (offers.constructionJobs[i] == item)
                    {
                        found = true;
                        offers.constructionJobs.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;
                
                for (int i = 0; i < offers.assignedConstructionJobs.Count; i++)
                {
                    if (offers.assignedConstructionJobs[i].building == item)
                    {
                        FreeHuman(ref humans, ref times, ref pathfind, ref positionNodes, offers.assignedConstructionJobs[i].assignHuman);

                        offers.assignedConstructionJobs.RemoveAt(i);
                        break;
                    }
                }
            }

            cancels.positionsToCancel.Clear();
        }

        private static void CancelDigs(JobOffersComponent offers, JobCancelComponent cancels, ComponentLookup<HumanJobData> humans, ComponentLookup<RemainingTime> times, ComponentLookup<PathfindComponent> pathfind, BufferLookup<PositionNode> positionNodes)
        {
            foreach (var position in cancels.positionsToCancel)
            {
                bool found = false;
                for (int i = 0; i < offers.impossibleToDig.Count; i++)
                {
                    if (offers.impossibleToDig[i] == position)
                    {
                        found = true;
                        offers.impossibleToDig.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;

                for (int i = 0; i < offers.digJobs.Count; i++)
                {
                    if (offers.digJobs[i] == position)
                    {
                        found = true;
                        offers.digJobs.RemoveAt(i);
                        offers.digRegions.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;


                for (int i = 0; i < offers.assignedDigJobs.Count; i++)
                {
                    if (offers.assignedDigJobs[i].position == position)
                    {
                        var ent = offers.assignedDigJobs[i].assignHuman;
                        FreeHuman(ref humans, ref times, ref pathfind, ref positionNodes, ent);

                        offers.assignedDigJobs.RemoveAt(i);

                        break;
                    }
                }
            }
        }

        private static void FreeHuman(ref ComponentLookup<HumanJobData> humans, ref ComponentLookup<RemainingTime> times, ref ComponentLookup<PathfindComponent> pathfind, ref BufferLookup<PositionNode> positionNodes, Entity ent)
        {
            humans.SetComponentEnabled(ent, false);
            times.SetComponentEnabled(ent, false);
            humans.GetRefRW(ent).ValueRW.Clear();



            var rw = pathfind.GetRefRW(ent);
            var nodes = positionNodes[ent];

            if (rw.ValueRO.currentWaypoint > -1)
            {
                var node = nodes[rw.ValueRO.currentWaypoint];
                nodes.Clear();

                nodes.Add(node);
                rw.ValueRW.currentWaypoint = 0;
            }
            else
                nodes.Clear();
        }
    }
}
