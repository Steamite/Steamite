using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.Humans;
using Humans;
using JobFind;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Profiling;

namespace Pathing
{

    [BurstCompile]
    [WithDisabled(typeof(HumanJobData))]
    [WithPresent(typeof(RemainingTime))]
    partial struct PathfindSetJob : IJobEntity
    {
        [ReadOnly] public DestinationComponent destination;
        [ReadOnly] public WorldComponent worldData;


        [BurstCompile]
        public void Execute(
            ref PathfindComponent humanPosition, 
            ref DynamicBuffer<PositionNodeBuffer> nodes, 
            ref RemainingTime remainingTime, 
            EnabledRefRW<RemainingTime> time)
        {
            int found = Pathfind.FindPath(ref humanPosition, nodes, destination.positions, worldData);

            if (found != -1)
            {
                remainingTime.remainingTime = GameTime.DeltaTime;
                time.ValueRW = true;
            }
            else
            {
                time.ValueRW = false;
            }

        }
    }
    [BurstCompile]

    public static class Pathfind
    {
        private static readonly ProfilerMarker k_InitMarker = new ProfilerMarker("Pathfind.0_Init");
        private static readonly ProfilerMarker k_FinishMarker = new ProfilerMarker("Pathfind.9_OpenSetPop");

        /// <summary>
        /// 
        /// </summary>
        /// <param name="humanPosition"></param>
        /// <param name="nodes"></param>
        /// <param name="destinations">Global world positions.</param>
        /// <param name="worldData"></param>
        /// <returns></returns>
        [BurstCompile]
        public static int FindPath(
            ref PathfindComponent humanPosition,
            in DynamicBuffer<PositionNodeBuffer> nodes,
            in NativeArray<int> destinations,
            in WorldComponent worldData,
            in bool removeLast = false,
            in NativeList<uint> digRegions = default,
            in bool clearWaypointOnFail = true)
        {
            k_InitMarker.Begin();
            NativeList<int> positions = new NativeList<int>(20, Allocator.Temp);
            int yPos = ((int)math.floor(humanPosition.position.y));

            NativeReference<int> foundDestination = new NativeReference<int>(Allocator.TempJob);

            PathfindingNew pathfindingNew = new()
            {
                destination = yPos * worldData.largestGridSize +
                    ((int)math.floor(humanPosition.position.z)) * worldData.LargestLevelDimensionScaled +
                    ((int)math.floor(humanPosition.position.x)),

                startingPositions = destinations,
                startingPositionsRegions = digRegions,
                path = worldData.path,
                regions = worldData.regions,
                gridWidth = worldData.LargestLevelDimensionScaled,
                gridSize = worldData.largestGridSize,
                offsetTable = worldData.offsets,
                positions = positions,
                closestDestination = foundDestination
            };
            k_InitMarker.End();

            pathfindingNew.Execute();
            int foundIndex = EndSearch(
                ref humanPosition, 
                nodes, 
                worldData, 
                positions, 
                foundDestination, 
                removeLast,
                clearWaypointOnFail);

            return foundIndex;
        }

        static int EndSearch(
            ref PathfindComponent humanPosition,
            in DynamicBuffer<PositionNodeBuffer> nodes,
            WorldComponent worldData,
            NativeList<int> positions,
            NativeReference<int> foundDestination,
            bool removeLast,
            bool clearWaypointOnFail)
        {
            k_FinishMarker.Begin();

            if (foundDestination.Value == -1)
            {
                if (clearWaypointOnFail)
                {
                    nodes.Clear();
                    humanPosition.currentWaypoint = -1;
                }
                
                foundDestination.Dispose();
                k_FinishMarker.End();

                return -1;
            }
            nodes.Clear();

            int len = removeLast ? positions.Length - 1 : positions.Length;

            // doesn't count the first node
            if (len <= 1)
                humanPosition.currentWaypoint = -1;
            else
            {
                humanPosition.currentWaypoint = 0;
                for (int i = 1; i < len; i++)
                {
                    int levelPosition = positions[i] % worldData.largestGridSize;
                    int yPosition = positions[i] / worldData.largestGridSize;

                    int2 pos = new int2(
                        positions[i] % worldData.LargestLevelDimensionScaled,
                        levelPosition / worldData.LargestLevelDimensionScaled);

                    nodes.Add(new()
                    {
                        position = new(
                        pos.x,
                        yPosition,
                        pos.y)
                    });
                }
            }

            int val = foundDestination.Value;
            foundDestination.Dispose();
            k_FinishMarker.End();
            return val;
        }


        public static Entity PathToBuildings(
            WorldComponent world,
            RefRW<PathfindComponent> pathfind,
            DynamicBuffer<PositionNodeBuffer> nodes,
            BufferLookup<EntryPointBuffer> bufferLookup,
            ref NativeList<Entity> possibleTargets,
            out int globalPos,
            out int targetIndex,
            bool disposeTargets = true,
            bool clearWaypointOnFail = true)
        {
            NativeList<int> entryPoints = new(possibleTargets.Count * 3, Allocator.TempJob);
            NativeArray<int> indexes = new(possibleTargets.Count, Allocator.TempJob);
            int start = 0;
            for (int x = 0; x < possibleTargets.Count; x++)// var construction in offers.constructionJobs)
            {
                var construction = possibleTargets[x];
                indexes[x] = start;

                foreach (var point in bufferLookup[construction])
                {
                    entryPoints.Add(point.position);
                    start++;
                }
            }

            int entryPointIndex = FindPath(
                ref pathfind.ValueRW,
                nodes, 
                entryPoints.AsArray(), 
                world, 
                clearWaypointOnFail: clearWaypointOnFail);
                
            if (entryPointIndex == -1)
            {
                indexes.Dispose();
                entryPoints.Dispose();
                if (disposeTargets)
                    possibleTargets.Dispose();

                globalPos = -1;
                targetIndex = -1;
                return Entity.Null;
            }


            // get the building index
            targetIndex = 0;
            for (int j = indexes.Length - 1; j >= 0; j--)
            {
                if (indexes[j] <= entryPointIndex)
                {
                    targetIndex = j;
                    break;
                }
            }
            indexes.Dispose();

            globalPos = entryPoints[entryPointIndex];
            entryPoints.Dispose();

            Entity target = possibleTargets[targetIndex];
            if (disposeTargets)
                possibleTargets.Dispose();

            return target;
        }

        /*
                public static int FindPath(
                    ref PathfindComponent humanPosition,
                    in DynamicBuffer<PositionNode> nodes,
                    in NativeArray<int> destinations,
                    in WorldComponent worldData, 
                    NativeList<uint> digRegions)
                {
                    k_InitMarker.Begin();
                    NativeList<int> positions = new NativeList<int>(20, Allocator.Temp);
                    int yPos = ((int)math.floor(humanPosition.position.y));

                    NativeReference<int> foundDestination = new NativeReference<int>(Allocator.TempJob);

                    PathfindingNew pathfindingNew = new()
                    {
                        destination = yPos * worldData.largestGridSize +
                            ((int)math.floor(humanPosition.position.z)) * worldData.LargestLevelDimensionScaled +
                            ((int)math.floor(humanPosition.position.x)),

                        startingPositions = destinations,
                        startingPositionsRegions = digRegions,
                        path = worldData.path,
                        regions = worldData.regions,
                        gridWidth = worldData.LargestLevelDimensionScaled,
                        gridSize = worldData.largestGridSize,
                        offsetTable = worldData.offsets,
                        positions = positions,
                        closestDestination = foundDestination
                    };
                    k_InitMarker.End();

                    pathfindingNew.Execute();

                    return EndSearch(ref humanPosition, nodes, worldData, positions, foundDestination);
                }*/

    }



    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(JobFindingSystem))]
    [BurstCompile]
    public partial struct PathfindSystem : ISystem
    {

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<DestinationComponent>();
            state.RequireForUpdate<WorldComponent>();
            state.Enabled = false;
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var comp = SystemAPI.GetSingleton<DestinationComponent>();
            var world = SystemAPI.GetSingleton<WorldComponent>();


            PathfindSetJob pathfindSetJob = new()
            {
                destination = comp,
                worldData = world,
            };

            state.Dependency = pathfindSetJob.ScheduleParallelByRef(state.Dependency);

            state.Enabled = false;
        }
    }
}
