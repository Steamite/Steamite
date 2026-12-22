using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Buildings;
using Assets.Scripts.Systems.Buildings;
using JobFind;
using System.Collections.Generic;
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


        Label constructTitle;
        Label constructSecText;


        AssignInfo assign;
        ConstructionInfo constructionInfo;

        TabView tabView;
        Tab generalTab;
        Tab constructionTab;
        Tab assignTab;

        /// <summary>
        /// 0 - general
        /// 1 - construction
        /// 2 - assign
        /// </summary>
        List<bool> additionalTabs;
        List<VisualElement> headers;
        public BuildingInfo()
        {
            Add(tabView = new());
            tabView.Add(generalTab = new("General"));
            generalTab.Add(title = new() { name = "title" });
            generalTab.Add(secText = new() { name = "secText" });

            tabView.Add(constructionTab = new("Construction"));
            constructionTab.Add(new VisualElement() { style = { display = DisplayStyle.None } });
            constructionTab.Add(constructTitle = new() { name = "title" });
            //constructionTab.Add(constructSecText = new() { name = "secText" });
            constructionTab.Add(constructionInfo = new() { name = "" });

            tabView.Add(assignTab = new("Assign"));
            assignTab.Add(assign = new() { style = { display = DisplayStyle.None } });
            firstOpen = true;

        }

        void ToggleTabs()
        {
            int firstActive = int.MaxValue;
            bool findFirst = false;
            for (int i = 0; i < additionalTabs.Count; i++)
            {
                headers[i].style.display = additionalTabs[i] ? DisplayStyle.Flex : DisplayStyle.None;
                if (tabView.selectedTabIndex == i && !additionalTabs[i])
                    findFirst = true;
                if (additionalTabs[i] && i < firstActive)
                    firstActive = i;
            }

            if (findFirst)
                tabView.selectedTabIndex = firstActive;
        }

        bool hasAssign;

        int selectedIndex;
        Entity buildingEntity;

        NativeArray<BuildingRenderData> buildingRenderDatas;
        bool firstOpen;

        public override void Select(SelectionData data)
        {
            if (firstOpen)
            {
                firstOpen = false;
                VisualElement headerList = tabView.hierarchy[0][0];

                additionalTabs = new List<bool>();
                headers = new List<VisualElement>();

                for (int i = 0; i < headerList.childCount; i++)
                {
                    VisualElement el = headerList.hierarchy[i];
                    if (el.ClassListContains("unity-tab__header"))
                    {
                        headers.Add(el);
                        additionalTabs.Add(false);
                    }
                }

                additionalTabs[0] = true;

                assign.prefab = workerButton;
            }


            base.Select(data);
            
            
            var buildings = SceneRefs.World.WorldBuildings;
            buildingRenderDatas = buildings.buildings;
            selectedIndex = data.LocalIndex;



            title.text = $"Building ID: {selectedIndex}";
            constructTitle.text = $"Building ID: {selectedIndex}";



            buildingEntity = buildings.buildingEntities[selectedIndex];

            var entManager = World.DefaultGameObjectInjectionWorld.EntityManager;
            var buildComponent = entManager.GetComponentData<BuildingComponent>(buildingEntity);

            wasWaitingForResources = 
                (buildComponent.state & BuildingState.Constructing) == BuildingState.Constructing && 
                (buildComponent.state & BuildingState.WaitingForResources) == BuildingState.WaitingForResources;


            hasAssign = entManager.HasComponent<AssignLimit>(buildingEntity);

            if (hasAssign)
            {
                assign.Select(new() { entity = buildingEntity });
            }

            for (int i = 0; i < additionalTabs.Count; i++)
                additionalTabs[i] = false;

            if ((buildComponent.state & BuildingState.Constructing) == BuildingState.Constructing)
            {
                additionalTabs[1] = true;
                constructionInfo.Select(new() {entity = buildingEntity});
            }
            else
            {
                additionalTabs[0] = true;
                additionalTabs[2] = hasAssign && (buildComponent.state & BuildingState.Constructing) != BuildingState.Constructing;
            }
            ToggleTabs();
        }

        bool wasWaitingForResources;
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
                /* var resourceComponent = entManager.GetBuffer<InputResources>(buildingEntity);
                foreach (InputResources invent in resourceComponent)
                {
                    textBuilder.AppendLine(invent.ToStringManaged());
                }
                constructSecText.text = textBuilder.ToString();
                 */
                constructionInfo.Update(firstUpdate);
            }
            else if (buildComponent.state.HasFlag(BuildingState.Constructing))
            {
                /* var constructionProgress = entManager.GetComponentData<ProgressComponent>(buildingEntity);
                textBuilder.AppendLine($"Progress: {constructionProgress.currentProgress:0.##}/{constructionProgress.targetProgress}");
                constructSecText.text = textBuilder.ToString(); */
                
                constructionInfo.Update(wasWaitingForResources || firstOpen);
                wasWaitingForResources = false;
            }
            else
            {
                if (additionalTabs[1] == true)
                {
                    additionalTabs[0] = true;
                    additionalTabs[1] = false;

                    if (hasAssign)
                    {
                        additionalTabs[2] = true;
                        assign.Update(true);

                    }
                    ToggleTabs();
                }
                else
                {
                    if (hasAssign)
                    {
                        assign.Update(firstUpdate);
                    }
                }


                textBuilder.AppendLine("Stored resources (available): ");
                var resourceComponent = entManager.GetBuffer<StorageComponent>(buildingEntity);
                foreach (var item in resourceComponent)
                {
                    textBuilder.AppendLine(item.ToString());
                }

                secText.text = textBuilder.ToString();
            }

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
