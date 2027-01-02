using System.Linq;
using Assets.Scripts.Systems.Human.Jobs;
using JobFind;
using Unity.Entities;
using UnityEngine;

namespace Assets.Scripts.Systems.Buildings
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(ConstructionCompletionSystem))]

    public partial struct ProductionTimeSystem : ISystem
    {

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<WorldComponent>();
        }

        public void OnUpdate(ref SystemState state)
        {
            JobOffersComponent jobOffersComponent = SystemAPI.GetSingleton<JobOffersComponent>();

            foreach ((var frame, var progress, var building, var stored, var input, var yield, var entity) in SystemAPI.Query<
                RefRW<FrameProgressComponent>,
                RefRW<ProgressComponent>,
                RefRW<BuildingComponent>, 
                DynamicBuffer<StorageBuffer>,
                DynamicBuffer<InputResourceBuffer>,
                DynamicBuffer<ProductionYieldBuffer>>().WithEntityAccess())
            {
                if(frame.ValueRO.change > 0)
                {
                    if(building.ValueRO.state != BuildingState.None)
                    {
                        frame.ValueRW.change = 0;
                        progress.ValueRW.hasChanged = false;
                        return;
                    }

                    progress.ValueRW.currentProgress += frame.ValueRO.change;
                    frame.ValueRW.change = 0;
                    progress.ValueRW.hasChanged = true;

                    if (progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
                    {
                        progress.ValueRW.currentProgress -= progress.ValueRO.targetProgress;
                        
                        var fixedStored = stored;
                        for (int i = 0; i < fixedStored.Length; i++)
                        {
                            var fix = fixedStored[i];
                            if(fix.amountAvailable == 0)
                                jobOffersComponent.SourceEntities.Add(fix.resourceType, entity);
                            fix.amountAvailable += yield[i].Ammount;
                            fix.amountReal += yield[i].Ammount;

                            
                            fixedStored[i] = fix;
                        }

                        var fixedInput = input;
                        for (int i = 0; i < input.Length; i++)
                        {
                            var fix = fixedInput[i];
                            fix.stored -= fix.cost;
                            fixedInput[i] = fix;
                        }

                        building.ValueRW.state = BuildingState.WaitingForResources;
                        jobOffersComponent.supplyJobs.Add(entity);
                    }
                }
                else
                {
                    progress.ValueRW.hasChanged = false;
                }
            }
        }
    }
}
