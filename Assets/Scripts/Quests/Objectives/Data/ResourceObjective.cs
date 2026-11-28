using System;
using UnityEngine;

namespace Objectives
{
    [Serializable]
    public class ResourceObjective : Objective
    {
        [SerializeField] public MoneyNew resource;

        public ResourceObjective(MoneyNew _resource)
        {
            resource = _resource;
        }
        public ResourceObjective()
        {
            resource = new();
        }

        public override string Descr => "";
        public override void Cancel(QuestController controller) { }
        public override void Load(int _currentProgressGlobal, Quest _quest, QuestController controller)
        {
            base.Load(_currentProgressGlobal, _quest, controller);
            //resource.Init();
        }
    }
}