using Humans;
using NUnit;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobCancelSystem : ISystem
    {
        private static void CancelDigs(ComponentLookup<HumanJobData> humans, ComponentLookup<RemainingTime> times, ComponentLookup<PathfindComponent> pathfind, BufferLookup<PositionNode> positionNodes)
        {
            foreach (var position in s_cancels.digsToCancel)
            {
                bool found = false;
                for (int i = 0; i < s_offers.impossibleToDig.Count; i++)
                {
                    if (s_offers.impossibleToDig[i] == position)
                    {
                        found = true;
                        s_offers.impossibleToDig.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;

                for (int i = 0; i < s_offers.digJobs.Count; i++)
                {
                    if (s_offers.digJobs[i] == position)
                    {
                        found = true;
                        s_offers.digJobs.RemoveAt(i);
                        s_offers.digRegions.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;


                if(s_offers.assignedDigJobs.TryGetValue(position, out Entity humanEnt))
                {
                    Clear(pathfind, positionNodes, humans, times, humanEnt);
                    s_offers.assignedDigJobs.Remove(position);
                }
            }
            s_cancels.digsToCancel.Clear();
        }
    }
}
