using Assets.Scripts.Systems.Human.JobFind;
using Grid.New;
using Humans;
using Pathing;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Assets.Scripts.Systems
{
    public partial class HumanSpawner : SystemBase
    {

        protected override void OnCreate()
        {
            RequireForUpdate<HumanPrefab>();
            RequireForUpdate<WorldComponent>();
            RequireForUpdate<JobOffersComponent>();
        }

        protected override void OnUpdate()
        {
            // Spheres
            var rand = new Unity.Mathematics.Random(1); // Provide seed

            var buffer = new EntityCommandBuffer(Allocator.TempJob);

            // people
            rand = new Unity.Mathematics.Random(1); // Provide seed

            var humanPositions = SystemAPI.GetSingleton<JobOffersComponent>().humanPositions;

            HumanPrefab pref = SystemAPI.GetSingleton<HumanPrefab>();
            if (pref.count == 1)
            {
                CreateHuman(ref buffer, ref pref, pref.pos, 1, humanPositions);
            }
            else
            {
                WorldComponent worldComponent = SystemAPI.GetSingleton<WorldComponent>();
                DynamicBuffer<LevelComponent> levels = SystemAPI.GetSingletonBuffer<LevelComponent>();
                int center = worldComponent.LargestLevelDimensionScaled / 2;
                int2 spawnRange = new(center - LevelComponent.CHUNK_DIMENSIONS, center + LevelComponent.CHUNK_DIMENSIONS);
                for (int i = 0; i < pref.count; i++)
                {
                    int yPos = rand.NextInt(0, 5);
                    int2 pos = default;
                    do
                    {
                        pos = rand.NextInt2(
                            new(spawnRange.x, spawnRange.x),
                            new(spawnRange.y, spawnRange.y));
                    } while (levels[yPos]
                        .renderGrid[Recalculation.LocalIndexFromWorldPos(
                            pos,
                            levels[yPos].offsetsScaled,
                            levels[yPos].dimensionsScaled)]
                        .TType != TileType.Road);

                    CreateHuman(ref buffer, ref pref, new(pos.x, yPos, pos.y), i, humanPositions);
                }
            }

            buffer.Playback(EntityManager);
            buffer.Dispose();

            Enabled = false;
        }

        private static void CreateHuman(ref EntityCommandBuffer buffer, ref HumanPrefab pref, int3 pos, float i, NativeParallelMultiHashMap<int3, Entity> humanPositions)
        {
            var ent = buffer.Instantiate(pref.entity);
            
            humanPositions.Add(pos, ent);
            
            
            buffer.SetComponent<EntitySelectionId>(ent, new() { Value = i });
            buffer.SetComponent<PathfindComponent>(ent, new()
            {
                currentWaypoint = -1,
                speed = pref.speed,
                position = pos
            });
            pos.y = 0;
            buffer.SetComponent<LocalTransform>(ent, new()
            {
                Position = pos + new float3(0.5f, 1, 0.5f),
                Scale = 1
            });

        }
    }
}
