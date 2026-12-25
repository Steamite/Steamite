
using Unity.Entities;

namespace Assets.Scripts.Systems.HumanHiding
{
    public partial struct DynamicEntityHiderComponent : IComponentData
    {
        public int prevLevel;
        public int currentLevel;
    }
}
