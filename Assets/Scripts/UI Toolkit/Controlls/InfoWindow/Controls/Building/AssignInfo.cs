using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using Assets.Scripts.Systems.Buildings;
using Buildings;
using Humans;
using JobFind;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfoWindowViews
{
    /// <summary>Control for managing assigned <see cref="Human"/>s.</summary>
    [UxmlElement]
    public partial class AssignInfo : InfoWindowControl
    {
        #region Variables
        /// <summary>Tab title for assigned.</summary>
        [UxmlAttribute] string ASSIGN = "Assigned";
        /// <summary>Tab title for unassigned.</summary>
        [UxmlAttribute] string FREE = "Unassigned";

        /// <summary>Inspected building-</summary>
        Entity building;

        /// <summary>Header label.</summary>
        Label assignLabel;
        /// <summary>Tab view for managment.</summary>
        TabView view;

        #endregion

        ListView assignView;
        ListView freeView;

        #region Builder init
        public AssignInfo()
        {
            style.flexDirection = FlexDirection.Column;

            assignLabel = new("Assigned 0/#");
            assignLabel.style.alignSelf = Align.Center;
            Add(assignLabel);

            view = new();
            view.style.flexGrow = 1;

            Add(view);
            view.Add(InitListView(ASSIGN, out assignView, false));
            view.Add(InitListView(FREE, out freeView, true));
        }
        /// <summary>
        /// Inits one of the tabs. Links item actions and applies styles.
        /// </summary>
        /// <param name="tabName">New tab name.</param>
        /// <returns>The new ready tab.</returns>
        Tab InitListView(string tabName, out ListView listView, bool isFree)
        {
            List<Entity> humans = new();
            ListView view = new(humans)
            {
                name = tabName,
                virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight,
                selectionType = SelectionType.None,
                style =
                {
                    flexGrow = 1,
                    unityTextAlign = TextAnchor.MiddleCenter
                },
                makeItem = () =>
                {
                    VisualElement visualElement = new();
                    visualElement.AddToClassList("assign-elem");
                    visualElement.Add(new Label());

                    VisualElement buttons = new();
                    buttons.AddToClassList("assign-buttons");
                    visualElement.Add(buttons);
                    buttons.Add(new Button()
                    {
                        text = isFree ? "Assign": "Unassign", 
                        name = "assign"
                    });
                    buttons.Add(new HumanSelector()
                    {
                        name = "select"
                    });
                    return visualElement;
                }
            };
            listView = view;


            view.bindItem = (el, i) =>
            {
                el.style.backgroundColor = new(StyleKeyword.None);
                Entity human = (Entity)view.itemsSource[i];
                el.dataSource = human;

                ((Label)el[0]).text = human.Index.ToString();

                ((Button)el[1][0]).clickable = new((_) => ManageHuman(i, isFree));
                ((HumanSelector)el[1][1]).BindData(human);
            };

            view.unbindItem = (el, i) =>
            {
                //Debug.LogWarning($"Unassigned: {boo}, {el.Q<Label>("Name").text}");
            };

            Tab tab = new(tabName);
            tab.style.flexGrow = 1;
            tab.Add(view);
            return tab;
        }

        #endregion


        // 
        #region Logic
        /// <inheritdoc/>
        bool isProd;
        HumanAssignQuery assignQuery;

        public override void Select(SelectionData data)
        {
            base.Select(data);

            building = data.entity;

            EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;
            AssignLimit limit = manager.GetComponentData<AssignLimit>(building);
            isProd = !manager.HasComponent<HomeComponent>(building);

            assignLabel.text = $"Assigned {limit.current}/{limit.limit}";

            assignQuery = JobOfferManager.instance.GetHumanAssignLists(building, isProd, manager);
        }

        public override bool Update(bool firstUpdate)
        {
            if (firstUpdate)
            {
                List<Entity> entities = new(assignQuery.unassigned.Count);
                
                var entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
                var world = SceneRefs.World;
                var points = entityManager.GetBuffer<EntryPointBuffer>(building);


                foreach (var item in assignQuery.unassigned)
                {
                    if(TestPath(item, points, ref entityManager, world))
                        entities.Add(item);
                }
                freeView.itemsSource = entities;


                entities = new();
                foreach (var item in assignQuery.assigned)
                {
                    entities.Add(item);
                }
                assignView.itemsSource = entities;
            }


            return true;
        }

        /// <summary>
        /// Action triggered by clicking on the worker buttons.
        /// </summary>
        /// <param name="id">Human <see cref="ClickableObject.id"/>.</param>
        /// <param name="add">Assign if <see langword="true"/>.</param>
        void ManageHuman(int i, bool add) //adding or removing humans
        {
            EntityManager entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
            var limit = entityManager.GetComponentDataRW<AssignLimit>(building);

            Entity humanEntity;
            if (add)
            {
                if (limit.ValueRO.current >= limit.ValueRO.limit)
                    return;

                humanEntity = (Entity)freeView.itemsSource[i];


                var world = SceneRefs.World;
                var points = entityManager.GetBuffer<EntryPointBuffer>(building);

                if (TestPath(humanEntity, points, ref entityManager, world) == false)
                    return;

                var humanReferences = entityManager.GetComponentDataRW<HumanReferences>(humanEntity);
                if (isProd)
                {
                    humanReferences.ValueRW.workplace = building;
                    JobOfferManager.instance.Assign(new() { add = add, humanEntity = humanEntity });
                }
                else
                    humanReferences.ValueRW.house = building;

                limit.ValueRW.current++;

                freeView.itemsSource.RemoveAt(i);
                freeView.RefreshItems();

                assignView.itemsSource.Add(humanEntity);
                assignView.RefreshItems();
            }
            else
            {
                humanEntity = (Entity)assignView.itemsSource[i];

                var humanReferences = entityManager.GetComponentDataRW<HumanReferences>(humanEntity);
                if (isProd)
                {
                    humanReferences.ValueRW.workplace = Entity.Null;
                    JobOfferManager.instance.Assign(new() { add = add, humanEntity = humanEntity });
                }
                else
                    humanReferences.ValueRW.house = Entity.Null;

                limit.ValueRW.current--;


                assignView.itemsSource.RemoveAt(i);
                assignView.RefreshItems();

                freeView.itemsSource.Add(humanEntity);
                freeView.RefreshItems();
            }

            assignLabel.text = $"Assigned {limit.ValueRO.current}/{limit.ValueRO.limit}";

            Debug.Log($"{humanEntity.Index}: {add}");
        }

        private bool TestPath(Entity human, DynamicBuffer<EntryPointBuffer> points, ref EntityManager manager, GridWorld world)
        {
            int3 pos = (int3)math.floor(manager.GetComponentData<PathfindComponent>(human).position);
            int globalPosHuman = Recalculation.GlobalIndexFromGlobalPos(pos, world.GridSizeScaled, world.LargestLevelDimensionScaled);

            bool canFind = false;
            foreach (var item in points)
            {
                if (world.pathRegions[globalPosHuman] == world.pathRegions[item.position])
                {
                    canFind = true;
                    break;
                }
            }

            return canFind;
        }
        #endregion
    }
}