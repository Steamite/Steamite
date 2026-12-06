using Assets.Scripts.Systems.Buildings;
using Humans;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;
using UnityEditor.SceneManagement;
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

                foreach (var a in s_offers.assignedJobs.GetValuesForKey(item))
                {
                    Clear(pathfind, positionNodes, humans, times, a.human);
                }
                s_offers.assignedJobs.Remove(item);
            }

            // clear supply
            s_cancels.constructionsToCancel.Clear();
        }
    }
}
