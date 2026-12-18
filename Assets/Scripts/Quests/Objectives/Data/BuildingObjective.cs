using Objectives;
using UnityEngine;

public class BuildingObjective : Objective
{
    public DataAssign buildingAssign;

    public override string Descr => $"Construct {buildingAssign}:";
    public BuildingObjective() { }

    public override bool UpdateProgress(object data, QuestController controller)
    {
        bool res = false;
        /*if (  == building)
        {
            res = base.UpdateProgress(data, controller);
            if (res)
                Cancel(controller);
        }*/
        return res;
    }

    public override void Load(int _currentProgressGlobal, Quest _quest, QuestController controller)
    {
        base.Load(_currentProgressGlobal, _quest, controller);
        controller.buildingObjectives.Add(this);
    }

    public override void Cancel(QuestController controller)
    {
        controller.buildingObjectives.Remove(this);
    }

}
