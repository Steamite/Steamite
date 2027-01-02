using Assets.Scripts.Systems.Buildings;
using Humans;
using JobFind;
using JobFind.Chunks;
using Pathing;
using Unity.Burst;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.Jobs
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(MovementSystem))]
    [BurstCompile]
    public partial struct JobSystem : ISystem
    {
        public ComponentLookup<ProgressComponent> _progressLookup;
        public ComponentLookup<FrameProgressComponent> _frameProgressLookup;
        public ComponentLookup<BuildingComponent> _buildingLookup;

        public BufferLookup<EntryPointBuffer> _entryLookup;
        public BufferLookup<StorageBuffer> _storageLookup;
        public BufferLookup<InputResourceBuffer> _inputLookups;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<HumanJobData>();
            state.RequireForUpdate<WorldComponent>();

            state.RequireForUpdate<JobCancelComponent>();

            _progressLookup = state.GetComponentLookup<ProgressComponent>();
            _frameProgressLookup = state.GetComponentLookup<FrameProgressComponent>();
            _buildingLookup = state.GetComponentLookup<BuildingComponent>();

            _entryLookup = state.GetBufferLookup<EntryPointBuffer>();
            _storageLookup = state.GetBufferLookup<StorageBuffer>();
            _inputLookups = state.GetBufferLookup<InputResourceBuffer>();

        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (GameTime.DeltaTime == 0)
                return;

            _progressLookup.Update(ref state);
            _frameProgressLookup.Update(ref state);
            _buildingLookup.Update(ref state);

            _entryLookup.Update(ref state);
            _storageLookup.Update(ref state);
            _inputLookups.Update(ref state);

            var worldComponent = SystemAPI.GetSingleton<WorldComponent>();
            var levels = SystemAPI.GetSingletonBuffer<LevelComponent>();
            var overlayBuffers = SystemAPI.GetSingletonBuffer<OverlayComponent>();

            var jobOffers = SystemAPI.GetSingletonRW<JobOffersComponent>();
            var change = SystemAPI.GetSingletonRW<OverlayChangeComponent>();

            var jobCancel = SystemAPI.GetSingleton<JobCancelComponent>();

            var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
            var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);

            foreach ((var jobData, var pathing, var inventory, var time, var nodes, var humanEntity) in SystemAPI.Query<
                RefRW<HumanJobData>,
                RefRW<PathfindComponent>,
                RefRW<HumanInventory>,
                RefRW<RemainingTime>,
                DynamicBuffer<PositionNodeBuffer>>().WithEntityAccess())
            {
                var jobType = jobData.ValueRO.jobType;
                if (jobType == JobType.Free)
                    continue;
                if (pathing.ValueRO.currentWaypoint != -1)
                    continue;



                if (jobType == JobType.Dig)
                {
                    if (DoDig(ref worldComponent, levels, overlayBuffers, ref change.ValueRW, jobCancel, ref jobData.ValueRW, ref time.ValueRW))
                    {
                        /// cancel the position and get freed in the <see cref="JobCancelSystem.OnUpdate(ref SystemState)"/>
                        jobCancel.finishHuman.Add(FinishHuman.Finish(humanEntity));
                    }
                }
                else if (jobType == JobType.Construct)
                {
                    if (ConstructionProgress(jobData.ValueRO, time))
                    {
                        jobCancel.finishHuman.Add(FinishHuman.Finish(humanEntity));
                    }
                }
                else if (jobType == JobType.Fulltime)
                {
                    FulltimeProgress(jobData.ValueRO, time);
                }
                else if ((jobType & JobType.Pickup) == JobType.Pickup)
                {
                    if (Pickup(ref inventory.ValueRW, jobData.ValueRO.currentInterest, time))
                    {
                        if (SystemAPI.HasComponent<ChunkTag>(jobData.ValueRO.currentInterest))
                            ChunkCreationUtil.DestroyChunkIfEmpty(
                                ref ecb,
                                jobData.ValueRO.currentInterest,
                                jobData.ValueRO.targetPosition,
                                jobOffers.ValueRO,
                                _storageLookup[jobData.ValueRO.currentInterest]);

                        HandleAfterPickup(worldComponent, ref levels, ref jobCancel, jobData, pathing, nodes, humanEntity);
                    }
                }
                else if ((jobType & JobType.Supply) == JobType.Supply)
                {
                    var ent = jobData.ValueRO.currentInterest;
                    if ((jobType & JobType.Construct) == JobType.Construct)
                    {
                        if (Supply(ref inventory.ValueRW, ent, time, out bool finished))
                        {
                            if (finished)
                            {
                                ecb.AddComponent<ProgressComponent>(ent);
                                _buildingLookup.GetRefRW(ent).ValueRW.state = BuildingState.Constructing;

                                jobOffers.ValueRO.constructionJobs.Add(ent);
                            }
                            jobCancel.finishHuman.Add(FinishHuman.Finish(humanEntity));
                        }
                    }
                    else if((jobType & JobType.Fulltime) == JobType.Fulltime)
                    {
                        if (Supply(ref inventory.ValueRW, ent, time, out bool finished))
                        {
                            if (finished)
                            {
                                var buildingState = _buildingLookup.GetRefRW(ent).ValueRO.state;
                                buildingState &= ~BuildingState.WaitingForResources;
                                _buildingLookup.GetRefRW(ent).ValueRW.state = buildingState;
                                
                            }
                            jobCancel.finishHuman.Add(FinishHuman.Finish(humanEntity));
                        }
                    }
                    else
                    {
                        if (Supply(ref inventory.ValueRW, ent, time, ref jobOffers.ValueRW.SourceEntities, out bool finished))
                        {
                            if (finished)
                            {
                                jobCancel.finishHuman.Add(FinishHuman.Finish(humanEntity));
                            }
                        }
                    }
                }
            }
        }
    }
}

