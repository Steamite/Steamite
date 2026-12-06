using Humans;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;
using UnityEngine;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobCancelSystem : ISystem
    {
        private static void CancelConstruction(
            ComponentLookup<HumanJobData> humans,
            ComponentLookup<RemainingTime> times,
            ComponentLookup<PathfindComponent> pathfind,
            BufferLookup<PositionNode> positionNodes)
        {
            foreach (var item in s_cancels.constructionsToCancel)
            {
                bool found = false;
                for (int i = 0; i < s_offers.constructionJobs.Count; i++)
                {
                    if (s_offers.constructionJobs[i] == item)
                    {
                        found = true;
                        s_offers.constructionJobs.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;

                if(s_offers.assignedJobs.TryGetFirstValue(item, out HumanAssignment assignment, out var iterator))
                {
                    do
                    {
                        Clear(pathfind, positionNodes, humans, times, assignment.human);
                        s_offers.assignedJobs.Remove(iterator);

                    } while (s_offers.assignedJobs.TryGetNextValue(out assignment, ref iterator));
                }
            }

            // clear supply
            s_cancels.constructionsToCancel.Clear();
        }
    }
}
