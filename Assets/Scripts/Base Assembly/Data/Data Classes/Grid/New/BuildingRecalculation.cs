using System;
using System.Collections.Generic;
using System.Text;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New
{
    public static class BuildingRecalculation
    {
        public static byte CalculateContructionProgress(float current, float max)
            => (byte)((current / max) * 100 + 27);

        public static uint AddConstructionProgress(uint instance, byte ammount)
            => (instance & 0x1FFFFFF) | (uint)((ammount & 0x7F) << 25);
    }
}
