using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Buildings;
using Assets.Scripts.Editor.New.Resources;
using Assets.Scripts.Editor.Shortcuts;
using Objectives;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

[UxmlElement]
public partial class ObjectiveGridEditor : QuestCompositorList<Objective>
{
    List<Type> buildingTypes = TypeCache.GetTypesDerivedFrom(typeof(BuildingNew)).ToList();

    public ObjectiveGridEditor() : base()
    {
        columns.Add(new Column()
        {
            title = "Max Progress",
            width = 125,
            resizable = false,
            stretchable = true,
            makeCell = () =>
            {
                IntegerField intField = new IntegerField();
                return intField;
            },
            bindCell = (el, i) =>
            {
                IntegerField intField = el as IntegerField;
                var item = GetItemAt(i);

                switch (item.ReferencedType())
                {
                    case nameof(ExcavationObjective):
                        intField.value = item.FindPropertyRelative(nameof(ExcavationObjective.needToRemove)).arraySize;//[i] as ExcavationObjective).needToRemove.Count);
                        intField.enabledSelf = false;
                        break;
                    case nameof(ResourceObjective):
                        intField.enabledSelf = false;
                        break;
                    default:
                        /// <see cref="Objective.MaxProgress"/>
                        intField.BindProperty(item.FindPropertyRelative("maxProgress"));
                        break;
                }
            },
            unbindCell = (el, i) =>
            {
                IntegerField intField = el as IntegerField;
                intField.enabledSelf = true;
                intField.Unbind();
            }
        });

        columns.Add(new Column()
        {
            title = "Special",
            width = 150,
            resizable = false,
            stretchable = true,
            makeCell = () => new VisualElement() { style = { flexGrow = 1 } },
            bindCell = (el, i) =>
            {
                el.Clear();
                var item = GetItemAt(i);
                Button button;
                switch (item.ReferencedType())
                {
                    case nameof(ExcavationObjective):
                        button = new Button() { text = "set positions" };
                        el.Add(button);

                        GridPosList list = new GridPosList();
                        button.clicked += () => ButtonClick(i, list);
                        list.Bind(item, (x) => RefreshItem(i));
                        break;
                    case nameof(ResourceObjective):// objective:
                        ResourceCellNew cell = new();

                        button = new Button() { text = "set resources" };
                        el.Add(button);
                        button.clicked += () => ButtonClick(i, cell);


                        cell.Bind(item.FindPropertyRelative(nameof(ResourceObjective.resource)));
                        break;
                    case nameof(BuildingObjective):// building:
                        DropdownField field = new();
                        el.Add(field);

                        field.choices = buildingTypes.Select(q => q.Name).ToList();
                        field.BindProperty(GetItemAt(i));

                        break;
                }
            },
            unbindCell = (el, i) =>
            {
                el.Clear();
            }

        });
    }


    public override void Bind(SerializedProperty _data, List<Type> _types)
    {
        if (_data.GetType() == typeof(Order))
        {
            _types = new() { typeof(ResourceObjective) };
        }

        base.Bind(_data.FindPropertyRelative(nameof(Quest.objectives)), _types);
    }

    #region Changes
    /*void MaxProgressChange(ChangeEvent<int> ev)
    {
        int i = ev.target.GetRowIndex();
        if (ev.newValue != ev.previousValue)
        {
            (itemsSource[i] as Objective).MaxProgress = ev.newValue;
            EditorUtility.SetDirty(holder);
        }
    }
    void BuildingTypeChange(ChangeEvent<string> ev)
    {
        int i = ev.target.GetRowIndex();
        if (ev.newValue != ev.previousValue)
        {
            (itemsSource[i] as BuildingObjective).BuildingTypeName = ev.newValue;
            EditorUtility.SetDirty(holder);
        }
    }*/
    #endregion
}