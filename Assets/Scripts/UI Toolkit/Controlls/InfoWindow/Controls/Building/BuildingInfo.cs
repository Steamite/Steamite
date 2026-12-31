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
        Label title;
        HumanListSimple assignSimple;
        DoubleResourceInfoNew<StorageComponent> storageInfo;

        AssignInfo assign;
        ConstructionInfo constructionInfo;

        TabView tabView;
        Tab generalTab;
        Tab constructionTab;
        Tab assignTab;

        Tab productionTab;
        ProductionInfoNew productionInfo;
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
            generalTab.Add(assignSimple = new());
            generalTab.Add(storageInfo = new(false));

            tabView.Add(constructionTab = new("Construction"));
            constructionTab.Add(constructionInfo = new() { name = "" });

            tabView.Add(assignTab = new("Assign"));
            assignTab.Add(assign = new());
            
            tabView.Add(productionTab = new("Production"));
            productionTab.Add(productionInfo = new());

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
        bool hasProduction;

        int selectedIndex;
        Entity buildingEntity;

        NativeArray<BuildingRenderData> buildingRenderDatas;

        public override void Select(SelectionData data)
        {
            base.Select(data);
            
            
            var buildings = SceneRefs.World.WorldBuildings;
            buildingRenderDatas = buildings.buildings;
            selectedIndex = data.LocalIndex;



            title.text = $"Building ID: {selectedIndex}";



            buildingEntity = buildings.buildingEntities[selectedIndex];

            var entManager = World.DefaultGameObjectInjectionWorld.EntityManager;
            var buildComponent = entManager.GetComponentData<BuildingComponent>(buildingEntity);

            hasAssign = entManager.HasComponent<AssignLimit>(buildingEntity);
            hasProduction = entManager.HasComponent<ProductionBuilding>(buildingEntity);


            if (hasAssign)
            {
                assign.Select(new() { entity = buildingEntity });
            }

            for (int i = 0; i < additionalTabs.Count; i++)
                additionalTabs[i] = false;

            if ((buildComponent.state & BuildingState.Constructing) == BuildingState.Constructing)
            {
                additionalTabs[1] = true;
                constructionInfo.Select(new() {entity = buildingEntity, LocalIndex = selectedIndex});
            }
            else
            {
                additionalTabs[0] = true;
                storageInfo.Select(buildingEntity);
                additionalTabs[2] = hasAssign && (buildComponent.state & BuildingState.Constructing) != BuildingState.Constructing;
                if (hasProduction)
                {
                    additionalTabs[3] = true;
                    productionInfo.Select(buildingEntity);
                }
            }
            ToggleTabs();
        }

        private void ConstructInfo(BuildingComponent buildComponent, bool firstUpdate)
        {
            if (buildComponent.state.HasFlag(BuildingState.WaitingForResources) || buildComponent.state.HasFlag(BuildingState.Constructing))
            {
                constructionInfo.Update(ref buildComponent);
            }
            else
            {
                if (additionalTabs[1] == true)
                {
                    additionalTabs[0] = true;
                    additionalTabs[1] = false;
                    storageInfo.Select(buildingEntity);

                    if (hasAssign)
                    {
                        additionalTabs[2] = true;
                        assign.Update(true);
                    }
                    if (hasProduction)
                    {
                        additionalTabs[3] = true;       
                        productionInfo.Select(buildingEntity);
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

                assignSimple.Select(JobOfferManager.instance.GetAssignedHumans(buildingEntity));
                storageInfo.Update();
                if(hasProduction)
                    productionInfo.Update();
            }

        }

        public override bool Update(bool firstUpdate)
        {
            var entManager = World.DefaultGameObjectInjectionWorld.EntityManager;
            var buildComponent = entManager.GetComponentData<BuildingComponent>(buildingEntity);
            ConstructInfo(buildComponent, firstUpdate);

            return buildingRenderDatas[selectedIndex].IsValid;
        }
    }
}
