

using Newtonsoft.Json;
using System;
using Unity.Mathematics;
using UnityEngine;

namespace TradeData.Locations
{
    [Serializable]
    public abstract class Location : INameChangable
    {
        /// <summary>Location display name.</summary>
        [Header("Location")]
        [SerializeField]
        [JsonProperty]
        string name;
        /// <summary>Location world position.</summary>
        public float2 pos;

        [JsonIgnore] public string Name { get => name; set => name = value; }
    }

}
