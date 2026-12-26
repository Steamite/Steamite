using Humans;
using Unity.Entities;
using UnityEngine.UIElements;

[UxmlElement]
public partial class JobInfo : VisualElement
{
    Label jobLabel;
    
    InterestInfo interestInfo, destinationInfo;

    public JobInfo()
    {
        Add(jobLabel = new());

        Add(interestInfo = new());
        Add(destinationInfo = new());
    }

    public void Update(Entity entity, ref EntityManager manager)
    {
        var jobComponent = manager.GetComponentData<HumanJobData>(entity);
        var jobType = jobComponent.jobType;
        if(jobType == JobType.Free)
        {
            jobLabel.text = "Free";
            interestInfo.style.display = DisplayStyle.None;
            destinationInfo.style.display = DisplayStyle.None;
            return;
        }
        interestInfo.style.display = DisplayStyle.Flex;

        if(jobType == JobType.Fulltime)
        {
            jobLabel.text = "Assigned";
            interestInfo.label.text = $"To: {jobComponent.currentInterest.Index}";
            interestInfo.selector.BindData(jobComponent.currentInterest);


            destinationInfo.style.display = DisplayStyle.None;
        }




        if ((jobType & JobType.Pickup) == JobType.Pickup)
        {
            jobLabel.text = "Gathering resources";
            interestInfo.label.text = $"From: {jobComponent.currentInterest.Index}";
            interestInfo.selector.BindData(jobComponent.currentInterest);
            
            destinationInfo.style.display = DisplayStyle.Flex;
            destinationInfo.label.text = $"To: {jobComponent.destinationInterest.Index}";
            destinationInfo.selector.BindData(jobComponent.destinationInterest);
            return;
        }

        if ((jobType & JobType.Supply) == JobType.Supply)
        {
            jobLabel.text = "Depositing resources";
            interestInfo.label.text = $"To: {jobComponent.currentInterest.Index}";
            interestInfo.selector.BindData(jobComponent.currentInterest);

            destinationInfo.style.display = DisplayStyle.None;
            return;
        }

        if ((jobType & JobType.Construct) == JobType.Construct)
        {
            jobLabel.text = "Constructing";
            interestInfo.label.text = $"Construction: {jobComponent.currentInterest.Index}";
            interestInfo.selector.BindData(jobComponent.currentInterest);

            destinationInfo.style.display = DisplayStyle.None;
            return;
        }

        if ((jobType & JobType.Dig) == JobType.Dig)
        {
            var level = SceneRefs.World.levelArray[jobComponent.targetLevel];
            jobLabel.text = "Excavating Rocks";

            interestInfo.label.text = 
            $"At level: {jobComponent.targetLevel} \n" +
            $"position: {Recalculation.WorldPosFromLocalIndex(jobComponent.targetPosition, level.offsetsScaled, level.dimensionsScaled)}";
            interestInfo.selector.BindData(jobComponent.targetPosition, jobComponent.targetLevel);
            
            destinationInfo.style.display = DisplayStyle.None;
            return;
        }
    }
}

