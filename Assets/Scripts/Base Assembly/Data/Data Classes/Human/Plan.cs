

using System;
using System.Collections.Generic;
using Unity.Mathematics;

/// <summary>Pathfinding result, needs to parsed to <see cref="JobData"/>.</summary>
[Serializable]
public class Plan
{
    public List<float3> path = new();
    public int index = -1; // index in objects
    public bool foundNormaly = true;

    public Plan(List<float3> _path, int _index)
    {
        path = _path;
        index = _index;
    }
    public Plan()
    {

    }
}
