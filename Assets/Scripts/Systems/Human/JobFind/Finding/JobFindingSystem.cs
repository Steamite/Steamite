using Assets.Scripts.Systems.Buildings;
using Humans;
using Unity.Burst;
using Unity.Entities;

namespace JobFind
{
    /// <summary>
    /// Only the header of the system.
    /// All specific jobs have their own file.
    /// </summary>
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(JobCheckAvailabilitySystem))]
    [BurstCompile]
    public partial struct JobFindingSystem : ISystem
    {
        BufferLookup<StorageBuffer> _storageLookups;
        BufferLookup<InputResourceBuffer> _supplyLookups;
        ComponentLookup<ConstructionTag> _constructionLookups;
        ComponentLookup<ProductionBuildingTag> _productionLookups;
        BufferLookup<EntryPointBuffer> _entryPoints;


        WorldComponent _world;
        JobOffersComponent _offers;
        DynamicBuffer<LevelComponent> _levels;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<JobOffersComponent>();
            state.RequireForUpdate<WorldComponent>();

            _storageLookups = state.GetBufferLookup<StorageBuffer>();
            _supplyLookups = state.GetBufferLookup<InputResourceBuffer>();
            _entryPoints = state.GetBufferLookup<EntryPointBuffer>();
             
            _constructionLookups = state.GetComponentLookup<ConstructionTag>();
            _productionLookups = state.GetComponentLookup<ProductionBuildingTag>();
        }


        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            _offers = SystemAPI.GetSingleton<JobOffersComponent>();

            if (AreThereJobs())
                return;

            _world = SystemAPI.GetSingleton<WorldComponent>();
            _levels = SystemAPI.GetSingletonBuffer<LevelComponent>();
            _storageLookups.Update(ref state);
            _supplyLookups.Update(ref state);
            _entryPoints.Update(ref state);
            
            _constructionLookups.Update(ref state);
            _productionLookups.Update(ref state);

            foreach ((var pathfind, var nodes, var job, var inventory, var hasJob, var time, var humanEntity) in SystemAPI.Query<
                    RefRW<PathfindComponent>,
                    DynamicBuffer<PositionNodeBuffer>,
                    RefRW<HumanJobData>,
                    RefRW<HumanInventory>,
                    EnabledRefRW<HumanJobData>,
                    EnabledRefRW<RemainingTime>>()
                    .WithDisabled<HumanJobData>()
                    .WithPresent<RemainingTime>()
                    .WithEntityAccess())
            {
                if (AreThereJobs())
                    break;

                bool found =
                    FindDigJobs(pathfind, nodes, job, humanEntity) ||

                    FindConstructionJob(pathfind, nodes, job, humanEntity) ||

                    FindSupplyJob(pathfind, nodes, job, inventory, humanEntity);

                if (found)
                {
                    hasJob.ValueRW = true;
                    time.ValueRW = true;
                }
            }
        }

        bool AreThereJobs()
            => _offers.digJobs.Count == 0 && _offers.constructionJobs.Count == 0 && _offers.supplyJobs.Count == 0;
    }
}
