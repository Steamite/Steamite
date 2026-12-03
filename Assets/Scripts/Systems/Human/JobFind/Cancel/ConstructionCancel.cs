using Humans;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobCancelSystem : ISystem
    {
        private static void CancelConstruction(
            JobOffersComponent offers,
            JobCancelComponent cancels,
            ComponentLookup<HumanJobData> humans,
            ComponentLookup<RemainingTime> times,
            ComponentLookup<PathfindComponent> pathfind,
            BufferLookup<PositionNode> positionNodes)
        {
            foreach (var item in cancels.constructionsToCancel)
            {
                bool found = false;
                for (int i = 0; i < offers.constructionJobs.Count; i++)
                {
                    if (offers.constructionJobs[i] == item)
                    {
                        found = true;
                        offers.constructionJobs.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;

                for (int i = 0; i < offers.assignedConstructionJobs.Count; i++)
                {
                    if (offers.assignedConstructionJobs[i].building == item)
                    {
                        FreeHuman(ref humans, ref times, ref pathfind, ref positionNodes, offers.assignedConstructionJobs[i].assignHuman);

                        offers.assignedConstructionJobs.RemoveAt(i);
                        break;
                    }
                }
            }
            // clear supply
            cancels.constructionsToCancel.Clear();
        }
    }
}
