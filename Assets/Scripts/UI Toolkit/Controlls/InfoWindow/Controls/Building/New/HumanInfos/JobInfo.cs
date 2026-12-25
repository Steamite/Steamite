using Humans;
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

    public void Update(HumanJobData humanJobData)
    {
        var jobType = humanJobData.jobType;
        if(jobType == JobType.Free)
        {
            jobLabel.text = "Free";
            interestInfo.style.display = DisplayStyle.None;
            destinationInfo.style.display = DisplayStyle.None;
            return;
        }
        interestInfo.style.display = DisplayStyle.Flex;


        if ((jobType & JobType.Pickup) == JobType.Pickup)
        {
            jobLabel.text = "Gathering resources";
            interestInfo.label.text = $"From: {humanJobData.currentInterest.Index}";
            interestInfo.selector.BindData(humanJobData.currentInterest);
            
            destinationInfo.style.display = DisplayStyle.Flex;
            destinationInfo.label.text = $"To: {humanJobData.destinationInterest.Index}";
            destinationInfo.selector.BindData(humanJobData.destinationInterest);
            return;
        }

        if ((jobType & JobType.Supply) == JobType.Supply)
        {
            jobLabel.text = "Depositing resources";
            interestInfo.label.text = $"To: {humanJobData.currentInterest.Index}";
            interestInfo.selector.BindData(humanJobData.currentInterest);

            destinationInfo.style.display = DisplayStyle.None;
            return;
        }

        if ((jobType & JobType.Construct) == JobType.Construct)
        {
            jobLabel.text = "Constructing";
            interestInfo.label.text = $"Construction: {humanJobData.currentInterest.Index}";
            interestInfo.selector.BindData(humanJobData.currentInterest);

            destinationInfo.style.display = DisplayStyle.None;
            return;
        }

        if ((jobType & JobType.Dig) == JobType.Dig)
        {
            var level = SceneRefs.World.levelArray[humanJobData.targetLevel];
            jobLabel.text = "Excavating Rocks";

            interestInfo.label.text = 
            $"At level: {humanJobData.targetLevel} \n" +
            $"position: {Recalculation.WorldPosFromLocalIndex(humanJobData.targetPosition, level.offsetsScaled, level.dimensionsScaled)}";
            interestInfo.selector.BindData(humanJobData.targetPosition, humanJobData.targetLevel);
            
            destinationInfo.style.display = DisplayStyle.None;
            return;
        }
    }
}

