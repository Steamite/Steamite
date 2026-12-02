using Humans;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobCancelSystem : ISystem
    {
        private static void CancelDigs(JobOffersComponent offers, JobCancelComponent cancels, ComponentLookup<HumanJobData> humans, ComponentLookup<RemainingTime> times, ComponentLookup<PathfindComponent> pathfind, BufferLookup<PositionNode> positionNodes)
        {
            foreach (var position in cancels.positionsToCancel)
            {
                bool found = false;
                for (int i = 0; i < offers.impossibleToDig.Count; i++)
                {
                    if (offers.impossibleToDig[i] == position)
                    {
                        found = true;
                        offers.impossibleToDig.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;

                for (int i = 0; i < offers.digJobs.Count; i++)
                {
                    if (offers.digJobs[i] == position)
                    {
                        found = true;
                        offers.digJobs.RemoveAt(i);
                        offers.digRegions.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;


                for (int i = 0; i < offers.assignedDigJobs.Count; i++)
                {
                    if (offers.assignedDigJobs[i].position == position)
                    {
                        var ent = offers.assignedDigJobs[i].assignHuman;
                        FreeHuman(ref humans, ref times, ref pathfind, ref positionNodes, ent);

                        offers.assignedDigJobs.RemoveAt(i);

                        break;
                    }
                }
            }
            cancels.positionsToCancel.Clear();
        }
    }
}
