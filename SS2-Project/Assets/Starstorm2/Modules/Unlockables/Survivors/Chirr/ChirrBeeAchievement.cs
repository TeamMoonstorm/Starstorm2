using HG;
using RoR2;
using RoR2.Achievements;

namespace SS2.Unlocks.Chirr
{
    public sealed class ChirrBeeAchievement : BaseAchievement
    {
        private const int requirement = 30;
        public override void OnInstall()
        {
            base.OnInstall();
            MinionOwnership.onMinionGroupChangedGlobal += OnMinionGroupChangedGlobal;
        }

        private void OnMinionGroupChangedGlobal(MinionOwnership minionOwnership)
        {
            if (requirement > (minionOwnership.group?.memberCount ?? 0))
                return;
            
            if(localUser.cachedMaster.netId == minionOwnership.group.ownerId)
                Grant();
        }

        public override void OnUninstall()
        {
            base.OnInstall();
            MinionOwnership.onMinionGroupChangedGlobal -= OnMinionGroupChangedGlobal;
        }
        
        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex("ChirrBody");
        }
    }   
}