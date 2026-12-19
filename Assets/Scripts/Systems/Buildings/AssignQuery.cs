using Humans;
using JobFind;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Buildings
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(ProgressCheckSystem))]
    public struct AssignQuery : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<JobOffersComponent>();
            state.RequireForUpdate<HumanAssignQuery>();
        }

        public void OnUpdate(ref SystemState state)
        {
            HumanAssignQuery query = SystemAPI.GetSingleton<HumanAssignQuery>();
            if (query.target == Entity.Null)
            {
                return;
            }
            var ents = query.entities;
            ents.Clear();

            foreach ((var job, var humanEnt) in SystemAPI.Query<HumanJobData>().WithEntityAccess())
            {
                
            }
        }
    }
}
