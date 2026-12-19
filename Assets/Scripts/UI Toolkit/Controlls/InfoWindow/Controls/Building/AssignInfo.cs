using Assets.Scripts.Systems.Buildings;
using Humans;
using JobFind;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Entities;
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

        AssignLimit assignLimit;

        /// <summary>List of unassigned <see cref="Human"/>.</summary>
        NativeList<Entity> unassigned;

        /// <summary>HumanUtil for accesing <see cref="Human"/>.</summary>
        //HumanUtil humans;

        /// <summary>Item prefab.</summary>
        public VisualTreeAsset prefab;

        /// <summary>Header label.</summary>
        Label assignLabel;
        /// <summary>Tab view for managment.</summary>
        TabView view;

        string temp;
        [CreateProperty]
        string assignTextCap
        {
            get => temp;
            set
            {
                temp = value;
                assignLabel.text = value;
            }
        }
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
                    backgroundColor = new StyleColor(Color.black), 
                    unityTextAlign = TextAnchor.MiddleCenter 
                },
                makeItem = () =>
                {
                    VisualElement visualElement = prefab.CloneTree();
                    return visualElement;
                }
            };
            listView = view;


            view.bindItem = (el, i) =>
            {
                el.style.backgroundColor = new(StyleKeyword.None);
                Entity human = (Entity)view.itemsSource[i];
                el.dataSource = human;

                el.Q<Button>().clickable = new((_) => ManageHuman(i, isFree));

                el.Q<Label>("Name").text = human.Index.ToString();
                //el.Q<Label>("Spec").text = human.specialization.ToString();



                /*DataBinding binding = BindingUtil.CreateBinding(nameof(Human.Job));
                binding.sourceToUiConverters.AddConverter((ref JobData data) => data.job.ToString());
                InfoWindow.Window.RegisterTempBinding(new(el.Q<Label>("Job"), "text"), binding, human);*/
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
        public override void Open(object obj)
        {
         /*   building = (Entity)obj;

            EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;

            if (manager.HasComponent<Construction>(building))
                return;
            AssignLimit limit = manager.GetComponentData<AssignLimit>(building);
            bool isProd = manager.HasComponent<ProgressComponent>(building);

            assignLabel.text = $"Assigned {limit.current}/{limit.limit}";


            RenderItems(assignView, JobOfferManager.instance.GetAssignedHumans(building, JobType.Fulltime));

            unassigned = JobOfferManager.instance.GetUnassignedHumans(building, isProd, manager);
            //RenderItems(this.Q<ListView>(FREE), JobOfferManager.instance.GetUnassignedHumans(building, isProd, manager));
         */
        }

        public override void Select(SelectionData data)
        {
            base.Select(data);

            building = data.entity;

            EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;

            if (manager.HasComponent<Construction>(building))
                return;
            AssignLimit limit = manager.GetComponentData<AssignLimit>(building);
            bool isProd = manager.HasComponent<ProgressComponent>(building);

            assignLabel.text = $"Assigned {limit.current}/{limit.limit}";


            RenderItems(assignView, JobOfferManager.instance.GetAssignedHumans(building, JobType.Fulltime));

            unassigned = JobOfferManager.instance.GetUnassignedHumans(building, isProd, manager);
        }

        public override bool Update(bool firstUpdate)
        {
            if (firstUpdate)
            {
                List<Entity> entities = new(unassigned.Count);
                foreach (var item in unassigned)
                {
                    entities.Add(item);
                }
                freeView.itemsSource = entities;
            }


            return true;
        }


        /// <summary>
        /// Changes the item sources to have the same elements as humans and rebuilds the UI.
        /// </summary>
        /// <param name="listView">List view to change.</param>
        /// <param name="humans">Humans to assign to the listView.</param>
        void RenderItems(ListView listView, IEnumerable<Entity> humans)
        {
            List<Entity> rendered = new();
            foreach (Entity h in listView.itemsSource)
                rendered.Add(h);

            List<Entity> pool = rendered.ToList();
            foreach (Entity h in humans)
                pool.Remove(h);

            foreach (Entity h in humans)
            {
                int i = rendered.IndexOf(h);
                if (i == -1)
                {
                    if (pool.Count > 0)
                    {
                        i = rendered.IndexOf(pool[0]);
                        listView.itemsSource[i] = h;
                        pool.RemoveAt(0);
                    }
                    else
                    {
                        listView.itemsSource.Add(h);
                    }
                }
            }

            foreach (Entity h in pool)
            {
                listView.itemsSource.Remove(h);
            }
            listView.RefreshItems();
        }

        /// <summary>
        /// Action triggered by clicking on the worker buttons.
        /// </summary>
        /// <param name="id">Human <see cref="ClickableObject.id"/>.</param>
        /// <param name="add">Assign if <see langword="true"/>.</param>
        void ManageHuman(int i, bool add) //adding or removing humans
        {
            if (add)
            {
                Debug.Log($"{((Entity)freeView.itemsSource[i]).Index}: {add}");
                Entity ent = (Entity)freeView.itemsSource[i];

                freeView.itemsSource.RemoveAt(i);
                freeView.RefreshItems();

                assignView.itemsSource.Add(ent);
                assignView.RefreshItems();
            }
            else
            {
                Debug.Log($"{((Entity)assignView.itemsSource[i]).Index}: {add}");
                Entity ent = (Entity)assignView.itemsSource[i];
                
                assignView.itemsSource.RemoveAt(i);
                assignView.RefreshItems();

                freeView.itemsSource.Add(ent);
                freeView.RefreshItems();
            }
        }
        #endregion
    }
}