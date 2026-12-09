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
    public partial class GeneralInfo : InfoWindowControl
    {
        Label title;
        Label secText;

        public GeneralInfo()
        {
            Add(title = new() { name = "title" });
            Add(secText = new() { name = "secText" });
        }


        public override void Open(object data)
        {
            switch (data)
            {
                case Pub pub:
                    title.text = "Increses happines of workers who live in the range.";
                    secText.text = $"Range: {pub.Range}";
                    break;
            }
        }


        int selectedIndex;
        Entity buildingEntity;

        NativeArray<BuildingRenderData> buildingRenderDatas;
        public override void Select(SelectionData data)
        {
            base.Select(data);

            selectedIndex = SceneRefs.World.currentLevel.renderGrid[data.localPosition].Amount;
            var buildings = SceneRefs.World.WorldBuildings;

            title.text = $"Building ID: {selectedIndex}";

            buildingEntity = buildings.buildingEntities[selectedIndex];
            var entManager = World.DefaultGameObjectInjectionWorld.EntityManager;
            var buildComponent = entManager.GetComponentData<BuildingComponent>(buildingEntity);


            secText.text = ConstructInfo(entManager, buildComponent).ToString();
            buildingRenderDatas = buildings.buildings;
        }

        private StringBuilder ConstructInfo(EntityManager entManager, BuildingComponent buildComponent)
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
                var resourceComponent = entManager.GetBuffer<ConstructionInventory>(buildingEntity);
                foreach (ConstructionInventory invent in resourceComponent)
                {
                    textBuilder.AppendLine(invent.ToStringManaged());
                }
            }
            else if (buildComponent.state.HasFlag(BuildingState.Constructing))
            {
                var constructionProgress = entManager.GetComponentData<ConstructionProgressComponent>(buildingEntity);
                textBuilder.AppendLine($"Progress: {constructionProgress.currentProgress:0.##}/{constructionProgress.maxProgress}");
            }
            else
            {
                textBuilder.AppendLine("Stored resources (available): ");
                var resourceComponent = entManager.GetBuffer<StorageComponent>(buildingEntity);
                foreach (var item in resourceComponent)
                {
                    textBuilder.AppendLine(item.ToString());
                }
            }

            return textBuilder;
        }

        public override bool Update()
        {
            var entManager = World.DefaultGameObjectInjectionWorld.EntityManager;
            var buildComponent = entManager.GetComponentData<BuildingComponent>(buildingEntity);
            secText.text = ConstructInfo(entManager, buildComponent).ToString();

            return buildingRenderDatas[selectedIndex].IsValid;
        }
    }
}
