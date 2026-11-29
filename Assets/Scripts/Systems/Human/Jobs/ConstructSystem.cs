using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.Paths;
using Assets.Scripts.Systems.Buildings;
using Assets.Scripts.Systems.Human.JobFind;
using Grid.New;
using Humans;
using Pathing;
using Rendering;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.Jobs
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(DigSystem))]
    public partial struct ConstructSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<HumanJobData>();
            state.RequireForUpdate<WorldComponent>();

            state.RequireForUpdate<JobCancelComponent>();
        }

        public void OnUpdate(ref SystemState state)
        {
            if (GameTime.DeltaTime == 0)
                return;

            var jobCancel = SystemAPI.GetSingleton<JobCancelComponent>();

            var constructionLookup = SystemAPI.GetComponentLookup<ConstructionProgressComponent>();

            foreach ((var jobData, var pathing, var isFree, var time) in SystemAPI.Query<
                RefRW<HumanJobData>, 
                RefRO<PathfindComponent>, 
                EnabledRefRW<HumanJobData>, 
                RefRW<RemainingTime>>())
            {
                if (jobData.ValueRO.jobType == JobType.Free)
                    continue;
                if (pathing.ValueRO.currentWaypoint != -1)
                    continue;

                if (jobData.ValueRO.jobType == JobType.Construct)
                {
                    var construction = constructionLookup.GetRefRW(jobData.ValueRO.buildingInterest);
                    construction.ValueRW.currentProgress += time.ValueRO.remainingTime;
                    

                    if(construction.ValueRO.currentProgress >= construction.ValueRO.maxProgress)
                    {
                        time.ValueRW.remainingTime = construction.ValueRO.currentProgress - construction.ValueRO.maxProgress;

                        jobCancel.constructionsToCancel.Add(jobData.ValueRO.buildingInterest);
                    }
                    else
                    {
                        time.ValueRW.remainingTime = 0;
                    }
                    
                    /*float durability = tile.RemoveDurability(time.ValueRO.remainingTime);
                    if (durability <= 0)
                    {
                        time.ValueRW.remainingTime = -durability;

                        // clear overlay
                        int world = Recalculation.WorldIndexFromLocalIndex(localIndex, level.offsetsScaled, level.dimensionsScaled);
                        var overlay = overlayBuffers[levelIndex];

                        overlay.overlayGrid[world] = overlay.overlayGrid[world].R(0);
                        overlay.markedTilesGrid.Set(world, false);

                        change.ValueRW.hasChange = true;

                        /// cancel the position and get freed in the <see cref="JobCancelSystem.OnUpdate(ref SystemState)"/>
                        jobCancel.positionsToCancel.Add(world + levelIndex * worldComponent.largestGridSize);
                    }
                    else
                    {
                        time.ValueRW.remainingTime = 0;
                    }
                    WorldChanges.SetTileRuntime(localIndex, levelIndex, tile, ref worldComponent, levels.AsNativeArray());*/
                }
            }
        }
    }
}
