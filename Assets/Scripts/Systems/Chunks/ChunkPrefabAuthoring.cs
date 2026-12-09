using JobFind;
using System;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using UnityEngine;

public struct ChunkPrefab : IComponentData
{
    public Entity prefab;
    public Entity bottom;
    public Entity top;
    public float lastId;
}

public struct ChunkTag : IComponentData
{

}





public class ChunkPrefabAuthoring : MonoBehaviour
{
    class ChunkBaker : Baker<ChunkPrefabAuthoring>
    {
        public override void Bake(ChunkPrefabAuthoring authoring)
        {
            var chunkPrefab = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent<Prefab>(chunkPrefab);

            AddBuffer<StorageComponent>(chunkPrefab);
            AddBuffer<EntryPoints>(chunkPrefab);
            AddComponent<ChunkTag>(chunkPrefab);
            
            AddComponent<EntitySelectionId>(chunkPrefab);
            //AddComponent<TopColor>(chunkPrefab, new() { Value = new(Color.beige.r, Color.beige.g, Color.beige.b, Color.beige.a) });

            var linkedGroup = AddBuffer<LinkedEntityGroup>(chunkPrefab);
            linkedGroup.Add(new LinkedEntityGroup { Value = chunkPrefab });

            ChunkPrefab pref = new()
            {
                prefab = chunkPrefab,
                lastId = 0
            };

            foreach (Transform child in authoring.transform)
            {
                Entity childEntity = GetEntity(child.gameObject, TransformUsageFlags.Dynamic);
                linkedGroup.Add(new LinkedEntityGroup { Value = childEntity });
                if(child.name == "Bottom")
                    pref.bottom = childEntity;
                else
                    pref.top = childEntity;
            }

            var prefHandle = CreateAdditionalEntity(TransformUsageFlags.None);
            AddComponent<ChunkPrefab>(prefHandle, pref);
        }
    }
}
