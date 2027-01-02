using Humans;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Pathing
{
    public class HumanPrefabAuthoring : MonoBehaviour
    {
        [SerializeField] HumanPrefabData prefabData;

        class PathfindPrefabBaker : Baker<HumanPrefabAuthoring>
        {
            public override void Bake(HumanPrefabAuthoring authoring)
            {
                int count = authoring.prefabData.count;
                float speed = authoring.prefabData.speed;
                int3 pos = authoring.prefabData.position;

                var ent = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent<Prefab>(ent);

                AddComponent<PathfindComponent>(ent, new() { position = 6008 });

                AddComponent<HumanJobData>(ent, new() { jobType = JobType.Free, currentInterest = Entity.Null, targetPosition = -1, destinationInterest = Entity.Null, targetLevel = -1 });
                AddComponent<RemainingTime>(ent, new() { remainingTime = 0 });
                AddComponent<EntitySelectionId>(ent);
                SetComponentEnabled<RemainingTime>(ent, false);
                SetComponentEnabled<HumanJobData>(ent, false);
                AddComponent<HumanReferences>(ent);

                AddComponent<HumanInventory>(ent, new HumanInventory()
                {
                    type = 255,
                    ordered = 0,
                    stored = 0

                });
                AddBuffer<PositionNodeBuffer>(ent);

                var e = CreateAdditionalEntity(TransformUsageFlags.None);
                AddComponent<HumanPrefab>(e, new() { entity = ent, count = count, speed = speed, pos = pos });
            }
        }
    }

    public struct HumanPrefab : IComponentData
    {
        public float speed;
        public int count;
        public Entity entity;
        internal int3 pos;
    }
}
