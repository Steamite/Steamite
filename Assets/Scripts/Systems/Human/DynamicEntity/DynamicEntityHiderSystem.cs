using Humans;
using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;

namespace Assets.Scripts.Systems.HumanHiding
{

    [BurstCompile]
    public partial struct DynamicEntityHiderSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<DynamicEntityHiderComponent>();
        }


        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            DynamicEntityHiderComponent component = SystemAPI.GetSingleton<DynamicEntityHiderComponent>();

            foreach ((var pos, var trans) in SystemAPI.Query<RefRO<PathfindComponent>, RefRW<LocalTransform>>())
            {
                int y = (int)pos.ValueRO.position.y;
                if (y != component.currentLevel)
                    trans.ValueRW.Scale = 0;
                else
                    trans.ValueRW.Scale = 1;
            }

            foreach ((var pos, var trans) in SystemAPI.Query<RefRO<ChunkLevel>, RefRW<LocalTransform>>())
            {
                if (pos.ValueRO.levelIndex != component.currentLevel)
                    trans.ValueRW.Scale = 0;
                else
                    trans.ValueRW.Scale = 1;
            }
        }
    }
}
