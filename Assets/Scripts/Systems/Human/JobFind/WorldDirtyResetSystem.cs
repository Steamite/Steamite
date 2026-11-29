using System;
using System.Collections.Generic;
using System.Text;
using Unity.Burst;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.JobFind
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(JobCheckAvailabilitySystem))]
    partial struct WorldDirtyResetSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<WorldComponent>();
        }

        public void OnUpdate(ref SystemState state)
        {
            WorldDirty.ResetDirty();
        }
    }
}
