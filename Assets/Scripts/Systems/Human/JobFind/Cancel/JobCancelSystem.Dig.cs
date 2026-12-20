using Humans;
using Unity.Entities;

namespace JobFind.Cancels
{
    public partial struct JobCancelSystem : ISystem
    {
        private void CancelDigs(ref EntityCommandBuffer ecb)
        {
            foreach (var position in _cancels.digsToCancel)
            {
                bool found = false;
                for (int i = 0; i < _offers.impossibleToDig.Count; i++)
                {
                    if (_offers.impossibleToDig[i] == position)
                    {
                        found = true;
                        _offers.impossibleToDig.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;

                for (int i = 0; i < _offers.digJobs.Count; i++)
                {
                    if (_offers.digJobs[i] == position)
                    {
                        found = true;
                        _offers.digJobs.RemoveAt(i);
                        _offers.digRegions.RemoveAt(i);
                        break;
                    }
                }
                if (found)
                    continue;


                if (_offers.assignedDigJobs.TryGetValue(position, out Entity humanEnt))
                {
                    Clear(ref ecb, humanEnt);
                    _offers.assignedDigJobs.Remove(position);
                }
            }
        }
    }
}
