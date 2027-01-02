
using System;
using System.Collections.Generic;
using Humans;
using JobFind;
using ModesNew;
using Unity.Collections;
using Unity.Entities;
using UnityEngine.UIElements;

public partial class HumanListSimple : MultiColumnListView
{
    List<HumanAssignment> entities;
    public HumanListSimple()
    {
        style.flexDirection = FlexDirection.Row;
        style.justifyContent = Justify.SpaceBetween;

        columns.Add(new()
        {
           title = "Id",
           makeCell = () => new Label(),
           bindCell = (el, i) =>
           {
                (el as Label).text = entities[i].human.Index.ToString();
           },
           resizable = true,
           stretchable = true
        });



        columns.Add(new()
        {
            title = "Job",
            makeCell = () => new Label(),
            bindCell = (el, i) =>
            {
                (el as Label).text = entities[i].type.ToString();
            },
            resizable = true,
            stretchable = true
        });

        columns.Add(new()
        {
            title = "Select",
            makeCell = () => 
            {
                Label l = new Label () {text = "select"};
                l.AddToClassList("unity-button");
                return l;
            },
            bindCell = (el, i) =>
            {
                Label button = el as Label;
                button.userData = i;
                button.RegisterCallback<PointerDownEvent>(Clicked);
            },
            unbindCell = (el, i) =>
            {
                Label button = el as Label;
                button.UnregisterCallback<PointerDownEvent>(Clicked);
            },
            resizable = true,
            stretchable = true,
            maxWidth = new Length(20, LengthUnit.Percent),
            minWidth = new Length(20, LengthUnit.Percent)
        });

        selectionType = SelectionType.None;
        virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;

        entities = new();
        itemsSource = entities;
        Rebuild();
    }

    private void Clicked(PointerDownEvent evt)
    {
        SceneRefs.MouseController.ForcedHumanSelect(entities[(int)(evt.currentTarget as VisualElement).userData].human);
    }

    public void Select(NativeParallelMultiHashMap<Entity, HumanAssignment>.Enumerator entityList)
    {
        if(panel == null)
            return;

        entities.Clear();
        foreach (var item in entityList)
        {
            entities.Add(item);
        }

        RefreshItems();
    }
}