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
    {/*
        public static readonly float Radius = 0.3f;
        public static readonly float RadiusSqr = Radius * Radius;*/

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

            out float rayDistMoved,
            out float yDist) 
        {
            rayDistMoved = 0;

            float3 distanceVector = humanPos - origin;
            float rayDot = math.dot(n_dir, distanceVector);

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
            /*
            float distance;

            float crossDistanceSqr = math.dot(cross, cross);
            if (crossDistanceSqr < 0.01f)
            {
                // parallel
                float3 parallelCross = math.cross(distanceVector, n_dir);
                distance = math.sqrt(math.dot(parallelCross, parallelCross)) / math.sqrt(math.dot(n_dir, n_dir));
            }
            else
            {
                //skew
                distance = math.abs(math.dot(distanceVector, cross)) / math.sqrt(crossDistanceSqr);
            }

            return distance < rangeSqr;*/
        }

        [BurstCompile]
        public static bool Cylinder(
            in float3 origin,
            in float3 directionNormalized,
            in float2 h_Normalized,
            in float3 capsuleCenter, 
            in float rangeSqr, 
            in float heightHalf,
            out float t_Magnitude,
            out float h_Magnitude)
        {
            float3 sphereOffset = capsuleCenter - origin;
            t_Magnitude = math.dot(directionNormalized, sphereOffset);
            /*

            float3 closestPoint = origin + directionNormalized * t_Magnitude;

            float3 t_Dist = capsuleCenter - closestPoint;

            if (math.abs(t_Dist.y) > heightHalf)
                return false;

            float horizontalDistSqr = (t_Dist.x * t_Dist.x) + (t_Dist.z * t_Dist.z);
            return horizontalDistSqr < rangeSqr;*/


            // Check horizontal distance first            
            float2 h_Offset = new(sphereOffset.x, sphereOffset.z);
            float h_CenterDistanceSqr = math.dot(h_Offset, h_Offset);
            h_Magnitude = math.dot(h_Normalized, h_Offset);

            // pythagoras theorem 
            float h_DistanceSqr = h_CenterDistanceSqr - (h_Magnitude * h_Magnitude);
            Debug.Log(h_DistanceSqr);

            if (h_DistanceSqr > rangeSqr)
            {
                t_Magnitude = 0;
                return false;
            }
            return true;
            float2 h_Diff = h_Normalized * h_Magnitude;
            float magnitude = h_Diff.x / directionNormalized.x;
            float changeY = directionNormalized.y * magnitude;
            float dest_y = origin.y + changeY;

            // Get total distance
            //t_CenterDistanceSqr = math.dot(sphereOffset, sphereOffset);
            // Calculate vertical distance from horizontal and vertical
            //float t_VertDist = t_CentDist - h_Distance;

            //float dest_y = origin.y + directionNormalized.y * t_Magnitude;
            return (dest_y > 0) && (math.abs(capsuleCenter.y - dest_y) < heightHalf);
        }


    }
}
