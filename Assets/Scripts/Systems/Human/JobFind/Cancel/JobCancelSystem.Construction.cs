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
            foreach (var item in _cancels.constructionsToCancel)
            {

                bool found = false;
                for (int i = 0; i < _offers.constructionJobs.Count; i++)
                {
                    if (_offers.constructionJobs[i] == item)
                    {
                        found = true;
                        _offers.constructionJobs.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;

                foreach (var a in _offers.assignedJobs.GetValuesForKey(item))
                {
                    Clear(ref ecb, a.human);
                }
                _offers.assignedJobs.Remove(item);
            }
        }
    }
}
