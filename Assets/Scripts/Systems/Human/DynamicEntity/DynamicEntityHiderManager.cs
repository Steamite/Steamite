using Unity.Entities;
using UnityEngine;

namespace Assets.Scripts.Systems.HumanHiding
{
    public class DynamicEntityHiderManager : MonoBehaviour, IAfterLoad
    {
        Entity entity;

        void OnLevelChange(int oldLevel, int newLevel)
        {
            var man = World.DefaultGameObjectInjectionWorld.EntityManager;

            man.SetComponentData<DynamicEntityHiderComponent>(entity, new()
            {
                prevLevel = oldLevel,
                currentLevel = newLevel
            });
            /*
                        ref var state = ref World.DefaultGameObjectInjectionWorld.Unmanaged.GetExistingSystemState<SphereHiderSystem>();
                        state.Enabled = true;*/
        }

        public void AfterLoad()
        {
            var man = World.DefaultGameObjectInjectionWorld.EntityManager;
            entity = man.CreateEntity();
            man.AddComponent<DynamicEntityHiderComponent>(entity);
            man.SetComponentData<DynamicEntityHiderComponent>(entity, new() { prevLevel = -1, currentLevel = 0 });

            SceneRefs.World.AttachChange(OnLevelChange);
        }

    }
}
