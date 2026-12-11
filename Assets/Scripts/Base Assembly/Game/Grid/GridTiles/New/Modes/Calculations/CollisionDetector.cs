using System;
using System.Collections.Generic;
using System.Text;
using Unity.Burst;
using Unity.Mathematics;
using UnityEditor.Graphs;
using UnityEngine;

namespace Assets.Scripts.Base_Assembly.Game.Grid.GridTiles.New.Modes.Calculations
{
    [BurstCompile]
    public static class CollisionDetector
    {/*
        public static readonly float Radius = 0.3f;
        public static readonly float RadiusSqr = Radius * Radius;*/

        [BurstCompile]
        public static bool ChunkIntersect(
            in float3 origin, 
            in float3 directionNormalized,
            in float3 sphereCenter, in float rangeSqr)
        {
            float3 sphereOffset = sphereCenter - origin;

            float sphereCenterDistance = math.dot(sphereOffset, sphereOffset);
            

            float distanceFromSphere = sphereCenterDistance - rangeSqr;
            // Origin is inside the sphere (not probable)
            if (distanceFromSphere < 0)
                return true;

            
            float closestPointDistance = math.dot(directionNormalized, sphereOffset);
            // Sphere is behind origin (not probable)
            if(closestPointDistance < 0)
                return false;

            float intersectDistance = sphereCenterDistance - (closestPointDistance * closestPointDistance);
            return intersectDistance <= rangeSqr;
        }

        [BurstCompile]
        public static bool Cylinder(
            in float3 origin,
            in float3 directionNormalized,
            in float2 h_Normalized,
            in float3 capsuleCenter, 
            in float rangeSqr, 
            in float heightHalf,
            out float t_Magnitude)
        {
            float3 sphereOffset = capsuleCenter - origin;
            t_Magnitude = math.dot(directionNormalized, sphereOffset);

            float3 closestPoint = origin + directionNormalized * t_Magnitude;

            float3 t_Dist = capsuleCenter - closestPoint;

            if (math.abs(t_Dist.y) > heightHalf)
                return false;

            float horizontalDistSqr = (t_Dist.x * t_Dist.x) + (t_Dist.z * t_Dist.z);
            return horizontalDistSqr < rangeSqr;
/*

            // Check horizontal distance first            
            float2 h_Offset = new(sphereOffset.x, sphereOffset.z);
            float h_CenterDistanceSqr = math.dot(h_Offset, h_Offset);
            float h_Magnitude = math.dot(h_Normalized, h_Offset);
            
            // pythagoras theorem 
            float h_DistanceSqr = h_CenterDistanceSqr - (h_Magnitude * h_Magnitude);
            Debug.Log(h_DistanceSqr);

            if (h_DistanceSqr > rangeSqr)
            {
                t_Magnitude = 0;
                return false;
            }

            // Get total distance
            //t_CenterDistanceSqr = math.dot(sphereOffset, sphereOffset);
            // Calculate vertical distance from horizontal and vertical
            //float t_VertDist = t_CentDist - h_Distance;

            float dest_y = origin.y + directionNormalized.y * t_Magnitude;
            return (dest_y > 0) && (math.abs(capsuleCenter.y - dest_y) < heightHalf);*/
        }
    }
}
