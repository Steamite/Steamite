using Humans;
using Unity.Burst;
using Unity.Entities;

namespace JobFind.Cancels
{
    public partial struct JobCancelSystem : ISystem
    {
        [BurstCompile]
        private void CancelConstruction(ref EntityCommandBuffer ecb)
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
                    Clear(ref ecb, a.human);
                }
                s_offers.assignedJobs.Remove(item);
            }

            // clear supply
            s_cancels.constructionsToCancel.Clear();
        }
    }
}
