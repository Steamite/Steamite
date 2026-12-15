using Humans;
using Unity.Burst;
using Unity.Entities;

namespace JobFind.Cancels
{
    public partial struct JobCancelSystem : ISystem
    {
        [BurstCompile]
        private void CancelSupply(
            in JobOffersComponent offers,
            in JobCancelComponent cancels)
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
