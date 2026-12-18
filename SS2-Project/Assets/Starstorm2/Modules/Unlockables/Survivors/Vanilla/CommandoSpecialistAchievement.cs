using RoR2;
using RoR2.Achievements;
using UnityEngine;

namespace SS2.Unlocks.VanillaSurvivors
{
    public sealed class CommandoSpecialistAchievement : BaseAchievement
    {
        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex("CommandoBody");
        }
        
        public override void OnBodyRequirementMet()
        {
            base.OnBodyRequirementMet();
            Stage.onStageStartGlobal += Stage4Fast;
        }
        
        private void Stage4Fast(Stage stage)
        {
            if (Run.instance.stageClearCount == 3 && Run.instance.time < (15 * 60) && meetsBodyRequirement)
                Grant();
        }
        public override void OnBodyRequirementBroken()
        {
            base.OnBodyRequirementBroken();
            Stage.onStageStartGlobal -= Stage4Fast;
        }
    }
}