using Unity.Entities;

namespace Assets.Scripts.Systems.Rendering
{
    [UpdateInGroup(typeof(SimulationSystemGroup)), UpdateBefore(typeof(EndSimulationEntityCommandBufferSystem))]

    public partial class RenderUpdateGroup : ComponentSystemGroup
    {

    }
}
