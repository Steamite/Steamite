using System;
using JetBrains.Annotations;
using UnityEngine;

public abstract class IGameDataController<T> : MonoBehaviour
{
    public abstract Awaitable LoadState(T saveData);

    protected void EnableUI()
    {
        GetComponent<IGameDatacontrollerWindow>().UIInit(this);
    }

    public abstract T SaveState();
}

public interface IGameDatacontrollerWindow
{
    public void UIInit(object obj);
}