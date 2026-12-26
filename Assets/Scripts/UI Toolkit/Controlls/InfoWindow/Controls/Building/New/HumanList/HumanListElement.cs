using System;
using Humans;
using Unity.Entities;
using UnityEngine.UIElements;

public partial class HumanListElement : VisualElement
{
    Entity humanEntity;
    Label id, job, interest;
    public HumanListElement()
    {
        style.flexDirection = FlexDirection.Row;
        style.justifyContent = Justify.SpaceBetween;

        Add(id = new());
        Add(job = new());
        Add(interest = new());
    }

    public void Select(Entity entity) => humanEntity = entity;

    public void Update()
    {
        EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;

        var jobData = manager.GetComponentData<HumanJobData>(humanEntity);

        id.text = humanEntity.Index.ToString();

        job.text = jobData.jobType.ToString();
        if(jobData.currentInterest == Entity.Null)
            interest.text = "None";
        else
            interest.text = jobData.currentInterest.Index.ToString();
    }
}
