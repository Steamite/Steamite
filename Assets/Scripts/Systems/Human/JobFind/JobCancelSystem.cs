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
            CancelConstruction(offers, cancels, humans, times, pathfind, positionNodes);
            //CancelSupply(offers, cancels, humans, times, pathfind, positionNodes);

            cancels.positionsToCancel.Clear();
        }

        static void FreeHuman(ref ComponentLookup<HumanJobData> humans, ref ComponentLookup<RemainingTime> times, ref ComponentLookup<PathfindComponent> pathfind, ref BufferLookup<PositionNode> positionNodes, Entity ent)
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
