using Assets.Scripts.Systems.Human.JobFind;
using Humans;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Pathing
{

    [BurstCompile]
    [WithPresent(typeof(HumanJobData))]
    public partial struct MovementJob : IJobEntity
    {
        static readonly float3 offset = new float3(0.5f, 0, 0.5f);

        [NativeDisableParallelForRestriction]
        public NativeParallelMultiHashMap<int3, Entity> humanPosition;

        [BurstCompile]
        public void Execute(
            ref PathfindComponent path,
            ref LocalTransform transform,
            ref RemainingTime time,
            in DynamicBuffer<PositionNode> nodes,
            EnabledRefRW<RemainingTime> timeEnabled,
            EnabledRefRO<HumanJobData> jobData, 
            in Entity entity)
        {
            if (path.currentWaypoint == -1 || path.currentWaypoint >= nodes.Length)
            {
                humanPosition.Add((int3)math.floor(path.position), entity);
                return;
            }

            float sp = path.speed * time.remainingTime;
            float maxDistance = sp * sp;// math.pow(path.speed * DeltaTime, 2);

            float3 pos = transform.Position - offset;
            float3 waypoint = nodes[path.currentWaypoint].position;
            float2 dir = new(waypoint.x - pos.x, waypoint.z - pos.z);// waypoint - pos;// math.normalizesafe();


            float dist = /*math.sqrt(*/(dir.x * dir.x) + (dir.y * dir.y);//);

            if (dist < maxDistance)
            {
                // keep rest for the next movement
                time.remainingTime -= (dist / path.speed);

                path.position = waypoint;
                transform.Position = new float3(waypoint.x, 1, waypoint.z) + offset;
                path.currentWaypoint++;
                if (path.currentWaypoint == nodes.Length)
                {
                    path.currentWaypoint = -1;
                    if (!jobData.ValueRO)
                        timeEnabled.ValueRW = false;
                }
            }
            else
            {
                time.remainingTime = 0;
                dir = math.normalizesafe(dir) * sp;
                transform.Position += new float3(dir.x, 0, dir.y);
            }
            humanPosition.Add((int3)math.floor(path.position), entity);
        }
    }

    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(PathfindSystem))]
    [BurstCompile]
    public partial struct MovementSystem : ISystem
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
            MovementJob job = new()
            {
                humanPosition = positions
            };
            state.Dependency = job.ScheduleParallelByRef(state.Dependency);
        }
    }
}
