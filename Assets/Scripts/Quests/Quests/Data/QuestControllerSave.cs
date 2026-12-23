using Objectives;
using System.Collections.Generic;
using System.Linq;

public class QuestControllerSave
{
    public List<QuestSave> finishedQuests;
    public List<QuestSave> activeQuests;
    public QuestSave order;
    public int trust;
    public int finishedOrdersCount;
    public List<OrderChoiceSave> orderChoiceSaves;

    public QuestControllerSave() { }
}

public class OrderChoiceSave
{
    public float timeToFail;
    public MoneyNew resources;
    public int gain;
    public int penalty;
    public OrderChoiceSave() { }
    public OrderChoiceSave(Order order)
    {
        timeToFail = order.TimeToFail;
        resources = (order.objectives[0] as ResourceObjective).resource;
        gain = (order.rewards[0] as TrustReward).gainAmmount;
        penalty = (order.penalties[0] as TrustPenalty).penaltyAmmount;
    }
}

public class QuestSave
{
    public int objectId;
    public List<int> currentProgress;
    public QuestState state;
    public float timeToFail;

    public QuestSave() { }
    public QuestSave(Quest quest)
    {
        objectId = quest.id;
        currentProgress = quest.objectives.Select(q => q.CurrentProgress).ToList();
        state = quest.state;
        timeToFail = quest.TimeToFail;
    }
}