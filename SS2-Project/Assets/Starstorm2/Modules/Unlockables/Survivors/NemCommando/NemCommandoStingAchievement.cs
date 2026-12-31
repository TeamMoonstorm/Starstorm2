using HG;
using RoR2;
using RoR2.Achievements;
using RoR2.Skills;
using UnityEngine;
namespace SS2.Unlocks.NemCommando
{
    public sealed class NemCommandoStingAchievement : BaseAchievement
    {
        // might as well check the entire loadout in case new skills are added ,.,. though could be a problem if like a 
        // projectile util was added or something ,.., :soyidk: .,,.
        public SkillDef primaryRequirement;
        public SkillDef secondaryRequirement;
        public SkillDef utilityRequirement;
        public SkillDef specialRequirement;
        public bool skillsRequirement;
        
        public override void OnInstall()
        {
            base.OnInstall();
            Run.onClientGameOverGlobal += OnClientGameOverGlobal;
        }
        
        private void OnClientGameOverGlobal(Run run, RunReport runReport)
        {
            if (runReport.FindPlayerInfo(localUser)?.bodyIndex == requiredBodyIndex && 
                runReport.snapshotRunTime.t <= (30 * 60) && 
                skillsRequirement && 
                runReport.gameEnding?.isWin == true)
            {
                Grant(); 
            }
        }

        public override void OnUninstall()
        {
            base.OnUninstall();
            Run.onClientGameOverGlobal -= OnClientGameOverGlobal;
        }

        public override void OnBodyRequirementMet()
        {
            base.OnBodyRequirementMet();

            primaryRequirement = SkillCatalog.GetSkillDef(SkillCatalog.FindSkillIndex("NemCommandoSwingSword"));
            secondaryRequirement = SkillCatalog.GetSkillDef(SkillCatalog.FindSkillIndex("NemCommandoSwordBeam"));
            utilityRequirement = SkillCatalog.GetSkillDef(SkillCatalog.FindSkillIndex("NemCommandoDodge")); 
            specialRequirement = SkillCatalog.GetSkillDef(SkillCatalog.FindSkillIndex("NemCommandoBossAttack"));

            skillsRequirement = localUser.cachedBody.skillLocator.primary.skillDef == primaryRequirement;
            skillsRequirement &= localUser.cachedBody.skillLocator.secondary.skillDef == secondaryRequirement;
            skillsRequirement &= localUser.cachedBody.skillLocator.utility.skillDef == utilityRequirement;
            skillsRequirement &= localUser.cachedBody.skillLocator.special.skillDef == specialRequirement;
        }
        
        public override void OnBodyRequirementBroken()
        {
            base.OnBodyRequirementBroken();
            if (localUser.cachedBody?.AsValidOrNull())
                skillsRequirement = false;

        }
        
        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex("NemCommandoBody");
        }
    }
    
}