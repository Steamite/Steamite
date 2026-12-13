using System;
using System.Collections.Generic;
using System.Text;
using Unity.Burst;
using Unity.Mathematics;
using UnityEditor.Graphs;
using UnityEngine;
using UnityEngine.InputSystem.Processors;

namespace Assets.Scripts.Base_Assembly.Game.Grid.GridTiles.New.Modes.Calculations
{
    [BurstCompile]
    public static class CollisionDetector
    {
        [BurstCompile]
        public static bool ChunkIntersect(
            in float3 origin, 
            in float3 directionNormalized,
            in float3 sphereCenter, 
            in float rangeSqr)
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


        /// <summary>
        /// 
        /// </summary>
        /// <param name="origin"></param>
        /// <param name="n_dir"></param>
        /// <param name="humanPos"></param>
        /// <param name="rangeSqr"></param>
        /// <returns></returns>
        public static bool Capsule(
            in float3 origin,
            in float3 n_dir, 
            in float3 humanPos,
            in float humanHeight,
            in float range,
            in float rangeSqr, 

            out float rayDot,
            out float yDist) 
        {
            float rayDistMoved = 0;

            float3 distanceVector = humanPos - origin;
            rayDot = math.dot(n_dir, distanceVector);

            float denom = math.max(1e-5f, 1f - (n_dir.y * n_dir.y));

            yDist = (rayDot * n_dir.y - distanceVector.y) / denom;// (1 - (distanceDot * distanceDot));
            /*if (yDist > humanHeight + range || yDist < -range)
                return false;*/

            yDist = math.clamp(yDist, 0, humanHeight);

            float3 spinePosition = humanPos + new float3(0, yDist, 0);
            float3 dist = spinePosition - origin;
            
            rayDistMoved = math.dot(n_dir, dist);
            float rayDistMovedSqr = rayDistMoved * rayDistMoved;
            float spineDistance = math.dot(dist, dist);


            float distanceSqr = spineDistance - rayDistMovedSqr;

            return distanceSqr < rangeSqr;
        }
    }
}
