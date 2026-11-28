using Assets.Scripts.Editor.Shortcuts;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

public class QuestCompositorList<T> : MultiColumnListView where T : IQuestCompositor
{
    SerializedProperty serializedList;
    protected List<Type> types;

    protected SerializedProperty GetItemAt(int i) => serializedList.GetArrayElementAtIndex(i);

    public QuestCompositorList()
    {
        showAddRemoveFooter = true;
        allowAdd = true;
        allowRemove = true;

        columns.Add(new Column()
        {
            title = "Type",
            width = 300,
            resizable = false,
            stretchable = true,
            makeCell = () =>
            {
                return new DropdownField()
                {
                    name = "type",
                };
            },
            bindCell = (el, i) =>
            {
                DropdownField dropdownField = el as DropdownField;
                dropdownField.userData = i;
                dropdownField.choices = types.Select(q => q.Name).ToList();
                dropdownField.value = GetItemAt(i).ReferencedType();//.Split('.').Last();
                dropdownField.RegisterCallback<ChangeEvent<string>>(TypeChange);
            },
            unbindCell = (el, i) =>
            {
                DropdownField dropdownField = el as DropdownField;
                dropdownField.UnregisterCallback<ChangeEvent<string>>(TypeChange);
            }
        });
        onAdd = AddEntry;
        onRemove = RemoveEntry;

    }
    protected virtual void AddEntry(BaseListView _)
    {
        int index = serializedList.arraySize;
        serializedList.InsertArrayElementAtIndex(index);
        var param = serializedList.GetArrayElementAtIndex(index);
        param.managedReferenceValue = Activator.CreateInstance<T>();
        serializedList.serializedObject.ApplyModifiedProperties();
        RefreshItems();
    }

    protected void RemoveEntry(BaseListView _) => RemoveEntry(_.selectedIndex);
    protected virtual void RemoveEntry(int i)
    {
        serializedList.DeleteArrayElementAtIndex(i);
        serializedList.serializedObject.ApplyModifiedProperties();
        RefreshItems();
    }

    public virtual void Bind(SerializedProperty _serializedList, List<Type> _types)
    {
        serializedList = _serializedList;
        types = _types;
        ((BindableElement)this).BindProperty(serializedList);
    }

    #region Changes
    void TypeChange(ChangeEvent<string> ev)
    {
        int i = (int)((VisualElement)ev.target).userData;

        Type t = types.FirstOrDefault(q => q.Name == ev.newValue);
        if (t != null && serializedList.GetType() != t)
        {
            var a = Activator.CreateInstance(t);

            GetItemAt(i).managedReferenceValue = a;

            serializedList.serializedObject.ApplyModifiedProperties();

            RefreshItem(i);
        }
    }
    protected void ButtonClick(int i, VisualElement element)
    {
        EditorWindow win = EditorWindow.GetWindow(typeof(EmptyEditorWindow));
        win.rootVisualElement.Clear();
        win.rootVisualElement.Add(element);
    }
    #endregion
}
