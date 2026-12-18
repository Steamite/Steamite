using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Buildings;
using Assets.Scripts.Systems.Human.Jobs;
using JobFind;
using System;
using System.Collections.Generic;
using System.Text;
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

            foreach ((var progress, var _, var building, var ent) in SystemAPI.Query<
                RefRW<ProgressComponent>, 
                RefRO<Construction>, 
                RefRW<BuildingComponent>>().WithEntityAccess())
            {
                if (progress.ValueRO.hasChanged)
                {
                    progress.ValueRW.hasChanged = false;
                    if(progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
                    {
                        // add a check to keep it for production buildings
                        ecb.RemoveComponent<InputResources>(ent);
                        ecb.RemoveComponent<ProgressComponent>(ent);
                        
                        
                        ecb.AddBuffer<StorageComponent>(ent);
                        building.ValueRW.state = BuildingState.None;
                    }
                }
            }

            foreach ((var progress, var _, var building, var production, var ent) in SystemAPI.Query<
                RefRW<ProgressComponent>, 
                RefRO<Construction>, 
                RefRW<BuildingComponent>, 
                RefRO<ProductionBuilding>>().WithEntityAccess())
            {
                if (progress.ValueRO.hasChanged)
                {
                    progress.ValueRW.hasChanged = false;
                    if (progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
                    {
                        // add a check to keep it for production buildings
                        if(production.ValueRO.keepProduction)
                            ecb.RemoveComponent<InputResources>(ent);

                        ecb.AddBuffer<StorageComponent>(ent);
                        building.ValueRW.state = BuildingState.None;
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
                    if(progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
                    {
                        progress.ValueRW.currentProgress = 0;


                        
                    }
                }
            }


        }
    }
}
