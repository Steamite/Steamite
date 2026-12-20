using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Buildings;
using Assets.Scripts.Systems.Buildings;
using JobFind;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using UnityEngine.UIElements;

namespace InfoWindowViews
{
    [UxmlElement]
    public partial class BuildingInfo : InfoWindowControl
    {
        [UxmlAttribute] VisualTreeAsset workerButton;
        Label title;
        Label secText;
        AssignInfo assign;

        public BuildingInfo()
        {
            Add(title = new() { name = "title" });
            Add(secText = new() { name = "secText" });
            Add(assign = new() { style = { display = DisplayStyle.None }});
        }


        public override void Open(object data)
        {
            /*switch (data)
            {
                case Pub pub:
                    title.text = "Increses happines of workers who live in the range.";
                    secText.text = $"Range: {pub.Range}";
                    break;
            }*/
        }


        bool hasAssign;

        int selectedIndex;
        Entity buildingEntity;

        NativeArray<BuildingRenderData> buildingRenderDatas;
        public override void Select(SelectionData data)
        {
            base.Select(data);

            var buildings = SceneRefs.World.WorldBuildings;
            selectedIndex = data.LocalIndex;

            title.text = $"Building ID: {selectedIndex}";

            buildingEntity = buildings.buildingEntities[selectedIndex];
            var entManager = World.DefaultGameObjectInjectionWorld.EntityManager;
            var buildComponent = entManager.GetComponentData<BuildingComponent>(buildingEntity);
            
            hasAssign = entManager.HasComponent<AssignLimit>(buildingEntity);
            if (hasAssign)
            {
                assign.prefab = workerButton;
                assign.Select(new() { entity = buildingEntity });
                if ((buildComponent.state & BuildingState.Constructing) == BuildingState.Constructing)
                    assign.style.display = DisplayStyle.None;
                else
                    assign.style.display = DisplayStyle.Flex;
            }
            else
                assign.style.display = DisplayStyle.None;

            buildingRenderDatas = buildings.buildings;
            
            //secText.text = ConstructInfo(entManager, buildComponent).ToString();
        }

        private void ConstructInfo(EntityManager entManager, BuildingComponent buildComponent, bool firstUpdate)
        {
            StringBuilder textBuilder = new();
            textBuilder.AppendLine(buildComponent.state.ToString());

            textBuilder.AppendLine("Assigned: ");
            foreach (var item in JobOfferManager.instance.GetAssignedHumans(buildingEntity))
            {
                textBuilder.AppendLine($"{item}");
            }

            if (buildComponent.state.HasFlag(BuildingState.WaitingForResources))
            {
                textBuilder.AppendLine("Waiting for resources: ");
                var resourceComponent = entManager.GetBuffer<InputResources>(buildingEntity);
                foreach (InputResources invent in resourceComponent)
                {
                    textBuilder.AppendLine(invent.ToStringManaged());
                }
            }
            else if (buildComponent.state.HasFlag(BuildingState.Constructing))
            {
                var constructionProgress = entManager.GetComponentData<ProgressComponent>(buildingEntity);
                textBuilder.AppendLine($"Progress: {constructionProgress.currentProgress:0.##}/{constructionProgress.targetProgress}");
            }
            else
            {
                textBuilder.AppendLine("Stored resources (available): ");
                var resourceComponent = entManager.GetBuffer<StorageComponent>(buildingEntity);
                foreach (var item in resourceComponent)
                {
                    textBuilder.AppendLine(item.ToString());
                }

                if (hasAssign)
                {
                    assign.style.display = DisplayStyle.Flex;
                    assign.Update(firstUpdate);
                }
            }

            secText.text = textBuilder.ToString();
        }

        public override bool Update(bool firstUpdate)
        {
            var entManager = World.DefaultGameObjectInjectionWorld.EntityManager;
            var buildComponent = entManager.GetComponentData<BuildingComponent>(buildingEntity);
            ConstructInfo(entManager, buildComponent, firstUpdate);

            return buildingRenderDatas[selectedIndex].IsValid;
        }
    }
}
