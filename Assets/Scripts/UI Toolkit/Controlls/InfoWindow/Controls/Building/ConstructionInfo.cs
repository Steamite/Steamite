using Assets.Scripts.Systems.Buildings;
using InfoWindowElements;
using System;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class ConstructionInfo : InfoWindowControl
{
    ProgressBar progressBar;
    Label progress, status;

    DoubleResourceInfoNew<InputResources> resourceList;
    Button button;

    Entity buildingEntity;

    public ConstructionInfo()
    {
        // Assigned
        VisualElement element = new()
        {
            name = "Group",
            style =
            {
                marginBottom=10
            }
        };

        element.Add(status = new Label("No state")
        {
            style =
            {
                unityTextAlign = TextAnchor.MiddleCenter,
                fontSize = 30,
                marginBottom = 20
            }
        });
        Add(element);



        Add(status = new Label("Construction Progress"));
        Add(resourceList = new(true) {Empty = "Filled"});
        
        Add(progressBar = new() { title = "###/###"});

        
        /*//inventory
        Add(resourceList = new DoubleResourceListWithEvent()
        {
            cost = true,
            useBindings = true,
            showMoney = false,
            verticalPadding = 2,
            style =
            {
                maxWidth = StyleKeyword.Auto
            }
        });

        Add(button = new Button()
        {
            text = "Empty"
        });
        button.clicked +=
            () =>
            {
                Building b = (Building)dataSource;
                b.OrderDeconstruct();
                if (b != null)
                    UpdateConstructionText(b);
            };*/
    }


    public override void Select(SelectionData data)
    {
        buildingEntity = data.entity;
        resourceList.Select(buildingEntity);
    }

    public override bool Update(bool firstUpdate)
    {
        EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;
        
        var progress = manager.GetComponentData<ProgressComponent>(buildingEntity);
        if (firstUpdate)
        {
            progressBar.highValue = progress.targetProgress;
            progressBar.value = progress.currentProgress;
        }

        resourceList.Update();

        progressBar.value = progress.currentProgress;
        progressBar.title = $"{progress.currentProgress:0.##}/{progress.targetProgress:0.##}";
        return true;
    }

    void UpdateConstructionText(BuildingComponent building)
    {
        /* if ((building.state & BuildingState.Constructing) == BuildingState.Constructing)
        {
            if (building.Deconstructing)
            {
                status.text = "Deconstructing";
                button.text = "Cancel deconstruction";
            }
            else
            {
                status.text = "Reconstructing";
                button.text = "Deconstruct";
            }
        }
        else
        {
            if (building.Deconstructing)
            {
                status.text = "Removing construction";
                button.text = "Continue construction";
            }
            else
            {
                if (building.LocalRes.Diff(building.Cost).Sum() > 0)
                    status.text = "Waiting for resources";
                else
                    status.text = "Constructing";
                button.text = "Cancel construction";
            }
        } */
    }
}
