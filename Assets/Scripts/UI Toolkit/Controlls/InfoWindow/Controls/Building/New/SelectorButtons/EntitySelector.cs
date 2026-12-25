using System;
using Unity.Entities;
using Unity.IO.LowLevel.Unsafe;
using UnityEngine.UIElements;

public abstract partial class EntitySelector : Button
{
    public EntitySelector()
    {
        clicked += SelectObject;
        this.text = "Select";
    }

    public EntitySelector(string text = "Select")
    {
        clicked += SelectObject;
        this.text = text;
    }

    protected abstract void SelectObject();

    protected Entity target;

    public virtual void BindData(Entity entity)
    {
        target = entity;
    }
}