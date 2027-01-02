using Pathing;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class DestinationManager : MonoBehaviour, IMousePosSetter
{
    Entity entity;
    NativeList<int> positions;

    private void Start()
    {
        var manager = World.DefaultGameObjectInjectionWorld.EntityManager;
        entity = manager.CreateEntity();
        manager.AddComponent<DestinationComponent>(entity);
        positions = new(10, Allocator.Persistent);
    }

    public void SetPos(int2 worldPos)
    {
        var manager = World.DefaultGameObjectInjectionWorld.EntityManager;

        var world = SceneRefs.World;

        int2 offsetStart = worldPos;
        positions.Clear();

        positions.Add(
            world.GridSizeScaled * world.CurrentLevelIndex
            + offsetStart.y * world.LargestLevelDimensionScaled
            + offsetStart.x);

        manager.SetComponentData<DestinationComponent>(entity, new()
        {
            positions = positions.AsArray(),
            level = world.CurrentLevelIndex
        });


        ref var state = ref World.DefaultGameObjectInjectionWorld.Unmanaged.GetExistingSystemState<PathfindSystem>();
        state.Enabled = true;
    }
    public void SetBuilding(int index)
    {
        var world = SceneRefs.World;
        var bEntity = world.WorldBuildings.buildingEntities[index];

        var manager = World.DefaultGameObjectInjectionWorld.EntityManager;
        var buffer = manager.GetBuffer<EntryPointBuffer>(bEntity);

        positions.Clear();
        foreach (var item in buffer)
        {
            positions.Add(item.position);
        }

        manager.SetComponentData<DestinationComponent>(entity, new()
        {
            positions = positions.AsArray(),
            level = world.CurrentLevelIndex
        });

        ref var state = ref World.DefaultGameObjectInjectionWorld.Unmanaged.GetExistingSystemState<PathfindSystem>();
        state.Enabled = true;
    }

    private void OnDestroy()
    {
        if (positions.IsCreated)
            positions.Dispose();
    }

}