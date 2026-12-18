using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using Assets.Scripts.Base_Assembly.Game.Grid.GridTiles.New.Modes;
using Assets.Scripts.Systems.Buildings;
using Buildings;
using Rendering;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

namespace Assets.Scripts.Systems.Rendering.Buildings
{

    [UpdateInGroup(typeof(RenderUpdateGroup)), UpdateAfter(typeof(ChunkRenderSystem))]
    public partial class BuildingRenderSystem : SystemBase
    {
        public GraphicsBuffer argBuffer;
        public IndirectDrawIndexedArgs[] args;

        public WorldBuildings buildings;
        public BuildingRenderManager manager;

        /// <summary>
        /// (0) - blueprint
        /// (1 - x) - normal buildings
        /// </summary>
        public RenderBatch[] batches;

        protected override void OnCreate()
        {
            RequireForUpdate<WorldComponent>();
            Shader.SetGlobalFloat("_CellSize", 1);
            Shader.SetGlobalFloat("_HeightY", 1);

            Enabled = false;
        }

        protected override void OnUpdate()
        {
            NativeList<int> progressChanges = new(10, Allocator.TempJob);
            foreach ((
                var progress, 
                var construction, 
                var build) in SystemAPI.Query<
                    RefRW<ProgressComponent>, 
                    Construction, 
                    BuildingComponent>())
            {
                if (progress.ValueRO.hasChanged)
                {
                    byte ammount = BuildingRecalculation.CalculateContructionProgress(progress.ValueRO.currentProgress, progress.ValueRO.targetProgress);
                    progress.ValueRW.hasChanged = false;

                    int2 batchIndex = buildings.GetBatchIndex(build.listIndex);
                    if (!progressChanges.Contains(batchIndex.x))
                        progressChanges.Add(batchIndex.x);

                    uint i = batches[batchIndex.x].instanceData[batchIndex.y];
                    batches[batchIndex.x].instanceData[batchIndex.y] = BuildingRecalculation.AddConstructionProgress(i, ammount);
                }
            }

            foreach (var item in progressChanges)
            {
                batches[item].UpdateInstanceData();
            }
            progressChanges.Dispose();



            for (int i = 0; i < batches.Length; i++)
            {
                RenderBatch batch = batches[i];
                if (batch.numberOfItems == 0)
                    continue;

                Graphics.RenderMeshIndirect(batch.renderParams, batch.mesh, argBuffer, startCommand: i);
            }
        }

    }
}
