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
    public static class ChunkDetector
    {/*
        public static readonly float Radius = 0.3f;
        public static readonly float RadiusSqr = Radius * Radius;*/

        [BurstCompile]
        public static bool ChunkIntersect(float3 origin, float3 directionNormalized, float3 sphereCenter, float rangeSqr)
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

        /*[BurstCompile]
         // TODO :D
        public static bool CapsuleIntersect(float3 origin, float3 directionNormalized, float3 sphereCenter, float rangeSqr)
        {
            float3 sphereOffset = sphereCenter - origin;

            float sphereCenterDistance = math.dot(sphereOffset, sphereOffset);


            float distanceFromSphere = sphereCenterDistance - rangeSqr;
            // Origin is inside the sphere (not probable)
            if (distanceFromSphere < 0)
                return true;


            float closestPointDistance = math.dot(directionNormalized, sphereOffset);
            // Sphere is behind origin (not probable)
            if (closestPointDistance < 0)
                return false;

            float intersectDistance = sphereCenterDistance - (closestPointDistance * closestPointDistance);
            return intersectDistance <= rangeSqr;
        }*/
    }
}
