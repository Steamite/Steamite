using Humans;
using JobFind;
using Pathing;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace Assets.Scripts.Systems.Pathfind
{

    [BurstCompile]
    public partial struct HumanPositionJob : IJobEntity
    {
        public NativeParallelMultiHashMap<int3, Entity> humanPosition;

        [BurstCompile]
        public void Execute(
            ref PathfindComponent path,
            in Entity entity)
        {
            humanPosition.Add((int3)path.position, entity);
        }
    }

    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(MovementSystem))]
    [BurstCompile]
    public partial struct HumanPositionSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<PathfindComponent>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (GameTime.DeltaTime == 0)
                return;


            var positions = SystemAPI.GetSingleton<JobOffersComponent>().humanPositions;
            positions.Clear();

            HumanPositionJob job = new() { humanPosition = positions };
            JobHandle handle = job.ScheduleByRef(state.Dependency);
            state.Dependency = handle;
        //    handle.Complete();
            
            SystemAPI.GetSingletonRW<HumanPositionHandle>().ValueRW.humanPosHandle = handle;
        }
    }
}
