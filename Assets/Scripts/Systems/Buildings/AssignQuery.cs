using Humans;
using JobFind;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Buildings
{
    /// <summary>
    /// Updates <see cref="HumanAssignQuery.unassigned"/> of entities that match the query, each query runs only once.
    /// </summary>
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(ProgressCheckSystem))]
    public partial struct AssignQuery : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<JobOffersComponent>();
            state.RequireForUpdate<HumanAssignQuery>();
        }

        public void OnUpdate(ref SystemState state)
        {
            RefRW<HumanAssignQuery> queryRW = SystemAPI.GetSingletonRW<HumanAssignQuery>();

            var query = queryRW.ValueRO;
            if (query.target == Entity.Null)
                return;

            var unassigned = query.unassigned;
            unassigned.Clear();

            var assigned = query.assigned;
            assigned.Clear();


            if (query.isJob)
            {
                foreach ((var references, var humanEnt) in SystemAPI.Query<HumanReferences>().WithEntityAccess())
                {
                    if (references.workplace.Equals(query.target))
                        assigned.Add(humanEnt);
                    else
                        unassigned.Add(humanEnt);
                }
            }
            else
            {
                foreach ((var references, var humanEnt) in SystemAPI.Query<HumanReferences>().WithEntityAccess())
                {
                    if (references.house.Equals(query.target))
                        assigned.Add(humanEnt);
                    else
                        unassigned.Add(humanEnt);
                }
            }

            queryRW.ValueRW.target = Entity.Null;
        }
    }
}
