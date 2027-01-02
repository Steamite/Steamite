using Assets.Scripts.Systems.Human.Jobs;
using JobFind;
using Unity.Entities;

namespace Assets.Scripts.Systems.Buildings
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(JobSystem))]

    public partial struct ConstructionCompletionSystem : ISystem
    {

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<WorldComponent>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
            var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);

            foreach ((var progress, var construction, var building, var ent) in SystemAPI.Query<
                RefRW<ProgressComponent>,
                RefRW<ConstructionTag>,
                RefRW<BuildingComponent>>()
                .WithAbsent<ProductionBuildingTag>().WithEntityAccess())
            {
                if (progress.ValueRO.hasChanged)
                {
                    if (progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
                    {
                        // add a check to keep it for production buildings
                        ecb.RemoveComponent<InputResourceBuffer>(ent);
                        ecb.RemoveComponent<ConstructionTag>(ent);

                        ecb.RemoveComponent<ProgressComponent>(ent);

                        ecb.AddBuffer<StorageBuffer>(ent);
                        building.ValueRW.state = BuildingState.None;

                        construction.ValueRW.finished = true;
                    }
                }
            }

            foreach ((var progress, var construction, var building, var production, var ent) in SystemAPI.Query<
                RefRW<ProgressComponent>,
                RefRW<ConstructionTag>,
                RefRW<BuildingComponent>,
                RefRO<ProductionBuildingTag>
                >().WithAbsent<ProductionYieldBuffer>().WithEntityAccess())
            {
                if (progress.ValueRO.hasChanged)
                {
                    if (progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
                    {
                        ecb.RemoveComponent<ConstructionTag>(ent);
                        ecb.RemoveComponent<InputResourceBuffer>(ent);

                        building.ValueRW.state = BuildingState.None;
                        progress.ValueRW.currentProgress = 0;
                        construction.ValueRW.finished = true;
                    }
                }
            }
            

            JobOffersComponent offers = SystemAPI.GetSingleton<JobOffersComponent>();
            foreach ((var progress, var construction, var building, var prodTime, var input, var yield, var tempInput, var ent) in SystemAPI.Query<
                RefRW<ProgressComponent>,
                RefRW<ConstructionTag>,
                RefRW<BuildingComponent>,
                RefRO<TempProdTime>,
                DynamicBuffer<InputResourceBuffer>,
                DynamicBuffer<ProductionYieldBuffer>,
                DynamicBuffer<TempProdInputBuffer>>().WithEntityAccess())
            {
                if (progress.ValueRO.hasChanged)
                {
                    if (progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
                    {
                        ecb.RemoveComponent<ConstructionTag>(ent);
                        ecb.RemoveComponent<TempProdInputBuffer>(ent);
                        ecb.RemoveComponent<TempProdTime>(ent);

                        ecb.AddComponent<FrameProgressComponent>(ent);
                        
                        var storage = ecb.AddBuffer<StorageBuffer>(ent);

                        foreach (var item in yield)
                        {
                            storage.Add(new()
                            {
                                resourceType = item.Type
                            });
                        }
                        input.Clear();
                        foreach (var item in tempInput)
                        {
                            input.Add(new(item));
                        }
                        

                        building.ValueRW.state = BuildingState.WaitingForResources;
                        progress.ValueRW.currentProgress = 0;
                        progress.ValueRW.targetProgress = prodTime.ValueRO.targetTime;
                        
                        construction.ValueRW.finished = true;

                        offers.supplyJobs.Add(ent);
                    }
                }
            }
        }
    }
}
