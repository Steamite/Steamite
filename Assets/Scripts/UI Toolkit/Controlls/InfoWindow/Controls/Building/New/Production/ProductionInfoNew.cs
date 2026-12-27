using Assets.Scripts.Systems.Buildings;
using JobFind;
using Unity.Entities;
using UnityEngine.UIElements;

[UxmlElement]
public partial class ProductionInfoNew : VisualElement
{
    ProgressBar progressBar;
    DoubleResourceInfoNew<InputResources> inputResources;
    CompositeDoubleResourceInfoNew<StorageComponent, ProductionYieldComponent> productionResources;

    public ProductionInfoNew()
    {
        style.flexGrow = 1;
        
        Add(inputResources = new(true));
        Add(progressBar = new());
        Add(productionResources = new());
    }


    Entity buildingEntity;
    public void Select(Entity entity)
    {
        buildingEntity = entity;

        var manager = World.DefaultGameObjectInjectionWorld.EntityManager;

        var progress = manager.GetComponentData<ProgressComponent>(entity);
        progressBar.highValue = progress.targetProgress;

        inputResources.Select(buildingEntity);
        productionResources.Select(buildingEntity);
    }

    public void Update()
    {
        var manager = World.DefaultGameObjectInjectionWorld.EntityManager;

        var progress = manager.GetComponentData<ProgressComponent>(buildingEntity);
        progressBar.value = progress.currentProgress;
        progressBar.title = $"{progress.currentProgress:0.##}/{progress.targetProgress}";

        inputResources.Update();
        productionResources.Update();
    }
}
