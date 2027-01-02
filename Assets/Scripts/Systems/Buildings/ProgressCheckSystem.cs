using Assets.Scripts.Systems.Human.Jobs;
using JobFind;
using Unity.Entities;

namespace Assets.Scripts.Systems.Buildings
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(JobSystem))]

    public partial struct ProgressCheckSystem : ISystem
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
                RefRW<Construction>,
                RefRW<BuildingComponent>>()
                .WithAbsent<ProductionBuilding>().WithEntityAccess())
            {
                if (progress.ValueRO.hasChanged)
                {
                    if (progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
                    {
                        // add a check to keep it for production buildings
                        ecb.RemoveComponent<InputResources>(ent);
                        ecb.RemoveComponent<Construction>(ent);

                        ecb.RemoveComponent<ProgressComponent>(ent);

                        ecb.AddBuffer<StorageComponent>(ent);
                        building.ValueRW.state = BuildingState.None;

                        construction.ValueRW.finished = true;
                    }
                }
            }

            foreach ((var progress, var construction, var building, var production, var ent) in SystemAPI.Query<
                RefRW<ProgressComponent>,
                RefRW<Construction>,
                RefRW<BuildingComponent>,
                RefRO<ProductionBuilding>
                >().WithAbsent<ProductionYieldBuffer>().WithEntityAccess())
            {
                if (progress.ValueRO.hasChanged)
                {
                    if (progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
                    {
                        ecb.RemoveComponent<Construction>(ent);
                        ecb.RemoveComponent<InputResources>(ent);

                        building.ValueRW.state = BuildingState.None;
                        progress.ValueRW.currentProgress = 0;
                        construction.ValueRW.finished = true;
                    }
                }
            }
            
            foreach ((var progress, var construction, var building, var production, var input, var yield, var tempInput, var ent) in SystemAPI.Query<
                RefRW<ProgressComponent>,
                RefRW<Construction>,
                RefRW<BuildingComponent>,
                RefRO<ProductionBuilding>,
                DynamicBuffer<InputResources>,
                DynamicBuffer<ProductionYieldBuffer>,
                DynamicBuffer<TempProdInputBuffer>>().WithEntityAccess())
            {
                if (progress.ValueRO.hasChanged)
                {
                    if (progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
                    {
                        ecb.RemoveComponent<Construction>(ent);
                        ecb.RemoveComponent<TempProdInputBuffer>(ent);

                        var storage = ecb.AddBuffer<StorageComponent>(ent);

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
                        

                        building.ValueRW.state = BuildingState.None;
                        progress.ValueRW.currentProgress = 0;
                        construction.ValueRW.finished = true;
                    }
                }
            }





            foreach ((var progress, var building) in SystemAPI.Query<
                RefRW<ProgressComponent>,
                RefRO<ProductionBuilding>>().WithAbsent<Construction>())
            {
                if (progress.ValueRO.hasChanged)
                {
                    progress.ValueRW.hasChanged = false;
                    if (progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
                    {
                        progress.ValueRW.currentProgress = 0;



                    }
                }
            }


        }
    }
}
