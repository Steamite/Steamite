using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.Paths;
using Assets.Scripts.Systems.Human.JobFind;
using Humans;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.Jobs
{
    public partial struct JobSystem : ISystem
    {
        private static void DoDig(
            ref WorldComponent worldComponent, 
            DynamicBuffer<LevelComponent> levels, 
            DynamicBuffer<OverlayComponent> overlayBuffers, 
            ref OverlayChangeComponent change, 
            JobCancelComponent jobCancel, 
            ref HumanJobData jobData, 
            ref RemainingTime time)
        {
            int levelIndex = jobData.targetLevel;
            var level = levels[levelIndex];
            var grid = level.renderGrid;

            int localIndex = jobData.targetPosition;
            var tile = grid[localIndex];

            float durability = tile.RemoveDurability(time.remainingTime);
            if (durability <= 0)
            {
                time.remainingTime = -durability;

                // clear overlay
                int world = Recalculation.WorldIndexFromLocalIndex(localIndex, level.offsetsScaled, level.dimensionsScaled);
                var overlay = overlayBuffers[levelIndex];

                overlay.overlayGrid[world] = overlay.overlayGrid[world].R(0);
                overlay.markedTilesGrid.Set(world, false);

                change.hasChange = true;

                /// cancel the position and get freed in the <see cref="JobCancelSystem.OnUpdate(ref SystemState)"/>
                jobCancel.positionsToCancel.Add(world + levelIndex * worldComponent.largestGridSize);
            }
            else
            {
                time.remainingTime = 0;
            }
            WorldChanges.SetTileRuntime(localIndex, levelIndex, tile, ref worldComponent, levels.AsNativeArray());
        }
    }
}
