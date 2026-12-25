using Assets.Scripts.Systems.Buildings;
using Unity.Entities;
using Unity.Mathematics;

public partial class InterestSelector : EntitySelector
{
    int localPosition, levelIndex;

    public void BindData(int localPosition, int levelIndex)
    {
        target = Entity.Null;

        this.localPosition = localPosition;
        this.levelIndex = levelIndex;
    }

    public override void BindData(Entity entity)
    {
        localPosition = -1;
        levelIndex = -1;

        target = entity;
    }

    protected override void SelectObject()
    {
        if(target == Entity.Null)
        {
            SceneRefs.MouseController.ForcedGridSelect(localPosition, levelIndex);
        }
        else
        {
            var manager = World.DefaultGameObjectInjectionWorld.EntityManager;
            if (manager.HasComponent<BuildingComponent>(target))
            {
                SceneRefs.MouseController.ForcedBuildingSelect(target);
            }
            else if (manager.HasComponent<ChunkTag>(target))
            {
                SceneRefs.MouseController.ForcedChunkSelect(target);
            }
        }
    }
}