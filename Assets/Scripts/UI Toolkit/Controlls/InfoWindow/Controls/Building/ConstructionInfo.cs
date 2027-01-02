using Assets.Scripts.Systems.Buildings;
using InfoWindowElements;
using JobFind;
using System;
using System.Text;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class ConstructionInfo : VisualElement
{
    ProgressBar progressBar;
    Label constructTitle, statusLabel;

    HumanListSimple assignedHumans;

    DoubleResourceInfoNew<InputResourceBuffer> resourceList;
    Entity buildingEntity;

    public ConstructionInfo()
    {
        // Assigned
        Add(constructTitle = new Label("Building ID: ###"));
        Add(statusLabel = new Label("Construction Progress"));
        Add(assignedHumans = new());
        
        Add(resourceList = new(true) {Empty = "Filled", style= {flexGrow = 1}});
        
        Add(progressBar = new() { title = "###/###"});
    }

    public void Select(SelectionData building)
    {
        buildingEntity = building.entity;
        resourceList.Select(buildingEntity);

        constructTitle.text = $"Building ID: {building.LocalIndex}";

        EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;
        var progress = manager.GetComponentData<ProgressComponent>(buildingEntity);
        progressBar.highValue = progress.targetProgress;

    }

    public bool Update(ref BuildingComponent building)
    {
        EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;
        var progress = manager.GetComponentData<ProgressComponent>(buildingEntity);
        
        assignedHumans.Select(JobOfferManager.instance.GetAssignedHumans(buildingEntity));
        
        resourceList.Update();

        statusLabel.text = building.state.ToString();



        progressBar.value = progress.currentProgress;
        progressBar.title = $"{progress.currentProgress:0.##}/{progress.targetProgress:0.##}";
        return true;
    }
}
