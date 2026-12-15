using Assets.Scripts.Systems.Buildings;
using Humans;
using JobFind;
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
        BufferLookup<StorageComponent> _storageLookups;
        BufferLookup<InputResources> _constructionLookups;
        BufferLookup<EntryPoints> _entryPoints;


        WorldComponent _world;
        JobOffersComponent _offers;
        DynamicBuffer<LevelComponent> _levels;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<JobOffersComponent>();
            state.RequireForUpdate<WorldComponent>();

            _storageLookups = state.GetBufferLookup<StorageComponent>();
            _constructionLookups = state.GetBufferLookup<InputResources>();
            _entryPoints = state.GetBufferLookup<EntryPoints>();
        }


        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            _offers = SystemAPI.GetSingleton<JobOffersComponent>();

            if (AreThereJobs(_offers))
                return;

            _world = SystemAPI.GetSingleton<WorldComponent>();
            _levels = SystemAPI.GetSingletonBuffer<LevelComponent>();
/*
            if (_offers.supplyJobs.Count > 0)
            {*/
                _storageLookups.Update(ref state);// = SystemAPI.GetBufferLookup<StorageComponent>();
                _constructionLookups.Update(ref state);// = SystemAPI.GetBufferLookup<InputResources>();
                _entryPoints.Update(ref state);// = SystemAPI.GetBufferLookup<EntryPoints>();
            //}

            foreach ((var pathfind, var nodes, var job, var inventory, var hasJob, var time, var humanEntity) in SystemAPI.Query<
                    RefRW<PathfindComponent>,
                    DynamicBuffer<PositionNode>,
                    RefRW<HumanJobData>,
                    RefRW<HumanInventory>,
                    EnabledRefRW<HumanJobData>,
                    EnabledRefRW<RemainingTime>>()
                    .WithDisabled<HumanJobData>()
                    .WithPresent<RemainingTime>()
                    .WithEntityAccess())
            {
                if (AreThereJobs(_offers))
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
        bool AreThereJobs(JobOffersComponent offers)
            => offers.digJobs.Count == 0 && offers.constructionJobs.Count == 0 && offers.supplyJobs.Count == 0;
    }
}
