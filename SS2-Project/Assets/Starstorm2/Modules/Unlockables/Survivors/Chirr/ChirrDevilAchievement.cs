using System.Linq;
using R2API;
using RoR2;
using RoR2.Achievements;
using RoR2.ContentManagement;
using UnityEngine;
using SS2.Components;
using Starstorm2.Components.Chirr;
using UnityEngine.Networking;

namespace SS2.Unlocks.Chirr
{
    public sealed class ChirrDevilAchievement : BaseAchievement
    {
        public static bool active;
        
        public override void OnInstall()
        {
            base.OnInstall();
            active = true;
            BefriendDevilNetwork.grantAchievement += ListenForAltarDeath;
        }
        
        public override void OnBodyRequirementMet()
        {
            base.OnBodyRequirementMet();
            base.SetServerTracked(true);
        }
        public override void OnBodyRequirementBroken()
        {
            base.OnBodyRequirementBroken();
            base.SetServerTracked(false);
        }

        private void ListenForAltarDeath(CharacterBody characterBody)
        {
            if(localUser.cachedBody == characterBody)
                Grant();
        }

        public override void OnUninstall()
        {
            base.OnUninstall();
            active = false;
            BefriendDevilNetwork.grantAchievement -= ListenForAltarDeath;
        }
        
        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex("ChirrBody");
        }
        
        private class ChirrDevilServerAchievement : BaseServerAchievement
        {
            public override void OnInstall()
            {
                base.OnInstall();
                Stage.onServerStageBegin += StageOnServerStageBegin;
            }

            private void StageOnServerStageBegin(Stage stage)
            {
                if (stage.sceneDef.baseSceneName != "foggyswamp") return;
                if (BefriendDevilNetwork.instance) return;
                GameObject networkDevil = Object.Instantiate(SS2Assets.LoadAsset<GameObject>("NetworkDevilAchievement", SS2Bundle.Chirr));
                NetworkServer.Spawn(networkDevil);
            }
            
            public override void OnUninstall()
            {
                base.OnUninstall();
                Stage.onServerStageBegin -= StageOnServerStageBegin;
            }
        }

        public static HurtBox SearchForSkeletonAltar(Ray aimRay, BullseyeSearch bullseyeSearch)
        {
            TeamMask filter = TeamMask.none;
            filter.AddTeam(TeamIndex.Neutral);
            bullseyeSearch.teamMaskFilter = filter;
            bullseyeSearch.filterByLoS = true;
            bullseyeSearch.searchOrigin = aimRay.origin;
            bullseyeSearch.searchDirection = aimRay.direction;
            bullseyeSearch.sortMode = BullseyeSearch.SortMode.Angle;
            bullseyeSearch.maxDistanceFilter = 70;
            bullseyeSearch.maxAngleFilter = 75;
            bullseyeSearch.RefreshCandidates();
            HurtBox[] hurtBoxes = bullseyeSearch.GetResults().ToArray();
            foreach(HurtBox hurtBox in hurtBoxes)
            {
                if(!hurtBox.healthComponent.body.HasModdedBodyFlag(BefriendLockedReaverController.achievementBefriendFlag)) continue;

                return hurtBox;
            }

            return null;
        }
    }   
}