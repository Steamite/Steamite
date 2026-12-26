using Assets.Scripts.Systems.Buildings;
using Unity.Entities;
using UnityEngine.UIElements;

[UxmlElement]
public partial class ProductionInfoNew : VisualElement
{
    ProgressBar progressBar;
    public ProductionInfoNew()
    {
        Add(progressBar = new());
        style.flexGrow = 1;

    }


    Entity buildingEntity;
    public void Select(Entity entity)
    {
        buildingEntity = entity;

        var manager = World.DefaultGameObjectInjectionWorld.EntityManager;

        var progress = manager.GetComponentData<ProgressComponent>(entity);
        progressBar.highValue = progress.targetProgress;
        progressBar.value = progress.currentProgress;
        progressBar.title = $"{progress.currentProgress}/{progress.targetProgress}";
    }

    public void Update()
    {
        var manager = World.DefaultGameObjectInjectionWorld.EntityManager;

        var progress = manager.GetComponentData<ProgressComponent>(buildingEntity);
        progressBar.value = progress.currentProgress;
        progressBar.title = $"{progress.currentProgress:0.##}/{progress.targetProgress}";
    }
}