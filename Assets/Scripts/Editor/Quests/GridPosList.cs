using Objectives;
using System;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

public class EmptyEditorWindow : EditorWindow
{

}
public class float3List : ListView
{
    QuestHolder holder;
    Action<int> countChange;

    public float3List() : base()
    {
        style.flexGrow = 1;
        selectionType = SelectionType.Single;
        reorderable = false;
        virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;

        /*makeItem = () =>
        {
            VisualElement visualElement = new();
            visualElement.style.flexDirection = FlexDirection.Row;
            visualElement.style.flexGrow = 1;
            visualElement.focusable = true;

            IntegerField field = new IntegerField("x");
            field.style.flexGrow = 1;
            field[0].style.minWidth = 10;
            field[0].style.maxWidth = 10;
            visualElement.Add(field);

            SliderInt slider = new SliderInt("y", 0, 5);
            slider.style.flexGrow = 1;
            slider[0].style.minWidth = 10;
            slider[0].style.maxWidth = 10;
            visualElement.Add(slider);

            field = new IntegerField("z");
            field.style.flexGrow = 1;
            field[0].style.minWidth = 10;
            field[0].style.maxWidth = 10;
            visualElement.Add(field);

            return visualElement;
        };

        bindItem = (el, i) =>
        {
            float3 float3 = (float3)itemsSource[i];
            IntegerField integerField = el[0] as IntegerField;
            integerField.value = (int)float3.x;
            integerField.RegisterValueChangedCallback(ChangeValue);

            SliderInt slider = el[1] as SliderInt;
            slider.showInputField = true;
            slider.value = float3.y;
            slider.RegisterValueChangedCallback(ChangeValue);

            integerField = el[2] as IntegerField;
            integerField.value = (int)float3.z;
            integerField.RegisterValueChangedCallback(ChangeValue);
        };

        unbindItem = (el, i) =>
        {
            (el[0] as IntegerField).RegisterValueChangedCallback(ChangeValue);
            (el[1] as SliderInt).RegisterValueChangedCallback(ChangeValue);
            (el[2] as IntegerField).RegisterValueChangedCallback(ChangeValue);
        };

        onAdd = (list) =>
        {
            itemsSource.Add(new float3());
            EditorUtility.SetDirty(holder);
            RefreshItems();
            countChange?.Invoke(itemsSource.Count);
        };

        onRemove = (list) =>
        {
            if (list.selectedItem != null)
                itemsSource.Remove(list.selectedItem);
            else if (itemsSource.Count == 0)
                itemsSource.RemoveAt(list.itemsSource.Count - 1);
            EditorUtility.SetDirty(holder);
            RefreshItems();
            countChange?.Invoke(itemsSource.Count);
        };*/
        allowAdd = true;
        allowRemove = true;
        showAddRemoveFooter = true;

    }

    public void Bind(SerializedProperty _itemsSource, Action<int> _countChange)
    {
        this.BindProperty(_itemsSource.FindPropertyRelative(nameof(ExcavationObjective.needToRemove)));
        countChange = _countChange;
    }

    void ChangeValue(ChangeEvent<int> ev)
    {
        int i = ev.target.GetRowIndex(false);
        int x = (ev.target as VisualElement).parent.IndexOf(ev.target as VisualElement);
        if (ev.previousValue != ev.newValue)
        {
            float3 pos = (float3)itemsSource[i];
            if (x == 0)
                itemsSource[i] = new float3(ev.newValue, pos.y, pos.z);
            else if (x == 1)
                itemsSource[i] = new float3(pos.x, ev.newValue, pos.z);
            else
                itemsSource[i] = new float3(pos.x, pos.y, ev.newValue);
            EditorUtility.SetDirty(holder);
        }
    }
}
