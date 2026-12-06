using Humans;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobCancelSystem : ISystem
    {
        private static void CancelSupply(
            JobOffersComponent offers, 
            JobCancelComponent cancels, 
            
            ComponentLookup<HumanJobData> humans, 
            ComponentLookup<RemainingTime> times, 
            ComponentLookup<PathfindComponent> pathfind, 
            BufferLookup<PositionNode> positionNodes)
        {
            foreach (var item in cancels.supplyCancel)
            {
                offers.constructionJobs.Add(item);
                //offers.supplyJobs.RemoveAt()
            }
            cancels.supplyCancel.Clear();
        }
    }
}
