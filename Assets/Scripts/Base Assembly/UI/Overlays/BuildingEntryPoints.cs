using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public struct EntryTile
{
    public float3 pos;
    public bool isActive;

    public EntryTile(float3 pos, bool isActive)
    {
        this.pos = pos;
        this.isActive = isActive;
    }
}

[Serializable]
public class BuildingEntryPoints
{
    List<EntryTile> entryTiles;

    public RectTransform Group => group;
    readonly RectTransform group;


    public IEnumerable<float3> AllTiles
        => entryTiles.Select(q => q.pos);
    public IEnumerable<float3> EnabledTiles
        => entryTiles.Where(q => q.isActive).Select(q => q.pos);

    public int Enabled => entryTiles.Count(q => q.isActive);
    public int Disabled => entryTiles.Count(q => !q.isActive);

    public int Count => entryTiles.Count;

    public BuildingEntryPoints(List<EntryTile> entryTiles, RectTransform group)
    {
        this.entryTiles = entryTiles;
        this.group = group;
    }

    public bool IsActiveAt(float3 pos)
    {
        int i = entryTiles.FindIndex(q => q.pos.Equals(pos));
        if (i == -1)
            return false;

        return entryTiles[i].isActive;
    }

    public void TogglePoint(float3 pos, bool newState)
    {
        int i = entryTiles.FindIndex(q => q.pos.Equals(pos));
        if (i == -1)
            return;
        entryTiles[i] = new(pos, newState);
        group.GetChild(i).GetComponent<Image>().enabled = newState;
    }
}