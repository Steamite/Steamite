using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.Paths;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Burst;

public abstract class WorldDirty
{
    private class DirtyKey { };
    static readonly SharedStatic<bool> dirty = SharedStatic<bool>.GetOrCreate<WorldDirty, DirtyKey>();

    /// <summary>
    /// Was the world changed since last frame.
    /// </summary>
    public static bool IsDirty => dirty.Data;

    /// <summary>
    /// Call when changing grid in runtime (<see cref="WorldChanges.SetTileRuntime(int, int, in Grid.New.LevelGridTile, ref WorldComponent, in Unity.Collections.NativeArray{LevelComponent})"/>).
    /// </summary>
    public static void SetDirty()
        => dirty.Data = true;

    /// <summary>
    /// Call after job canceling (before first possible grid changes in each frame)
    /// </summary>
    public static void ResetDirty()
        => dirty.Data = false;
}