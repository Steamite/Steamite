using Assets.Scripts.Systems.Buildings;
using InfoWindowElements;
using ResourceInterface;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class ResourceInfoNew<T> : ListView 
where T : unmanaged, IBufferElementData, IResourceElementData
{

    protected Entity buildingEntity;
    protected List<UIResourceNew> resources;

    [UxmlAttribute]
    public string Empty = "Empty";

    #region Item Actions

    /// <summary>
    /// Customizible function for instantiating items.
    /// </summary>
    /// <returns>The instantiated item.</returns>
    protected virtual VisualElement MakeItem() => new ResourceListElem(1);


    /// <summary>
    /// Customizible function for binding data to items.
    /// </summary>
    /// <param name="el">Element to bind to.</param>
    /// <param name="i">Index of the element.</param>
    protected virtual void BindItem(VisualElement el, int i)
    {
        el.RemoveFromClassList("unity-collection-view__item");

        (el as ResourceListElem).SetTextIcon(resources[i]);
    }


    protected virtual void DestroyItem(VisualElement el)
    {
        (el as ResourceListElem).icon.UnregisterLocalMenu();
    }


    /// <summary>
    /// Customizible function for creating the empty element.
    /// </summary>
    /// <returns>Created none element.</returns>
    protected virtual VisualElement MakeNoneElement()
    {
        Label l = new Label($"{Empty}"); // Free {(itemsSource != null ? itemsSource.Count : 0)}
        l.style.marginBottom = 0;
        l.style.marginTop = 0;
        l.style.marginLeft = 0;
        l.style.marginRight = 0;

        l.style.paddingBottom = 0;
        l.style.paddingTop = 0;
        l.style.paddingLeft = 0;
        l.style.paddingRight = 0;


        l.AddToClassList("unity-list-view__empty-label");
        return l;
    }
    #endregion

    public ResourceInfoNew()
    {
        makeItem = MakeItem;
        bindItem = BindItem;
        makeNoneElement = MakeNoneElement;
        destroyItem = DestroyItem;

        resources = new();
        itemsSource = resources;

        

        style.flexGrow = 1;
        selectionType = SelectionType.None;
        reorderable = false;
        virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
    }


    public void Select(Entity building)
    {
        buildingEntity = building;
    }

    public virtual bool Update()
    {
        EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;

        var resourceBuffer = manager.GetBuffer<T>(buildingEntity);
        resources.Clear();
        foreach (var item in resourceBuffer)
        {
            resources.Add(new(item));
        }
        RefreshItems();
        return true;
    }
}
