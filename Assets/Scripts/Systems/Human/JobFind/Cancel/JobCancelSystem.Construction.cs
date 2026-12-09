using Humans;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobCancelSystem : ISystem
    {
        private static void CancelConstruction(
            ref EntityCommandBuffer ecb,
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
                    Clear(ref ecb, pathfind, positionNodes, humans, times, a.human);
                }
                s_offers.assignedJobs.Remove(item);
            }

            // clear supply
            s_cancels.constructionsToCancel.Clear();
        }
    }
}
