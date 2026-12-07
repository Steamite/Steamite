
using Unity.Entities;

namespace Assets.Scripts.Systems.HumanHiding
{
    public partial struct SphereHiderComponent : IComponentData
    {
        public int prevLevel;
        public int currentLevel;
    }
}
