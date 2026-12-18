using System.Collections.Generic;
using HG;
using RoR2;
using RoR2.Achievements;
using SS2.Components;
using UnityEngine;

namespace SS2.Unlocks.Chirr
{
    public sealed class ChirrAngelAchievement : BaseAchievement
    {
        private List<BodyIndex> befriendedIndexes = new();
        
        public override void OnInstall()
        {
            base.OnInstall();
            FriendManager.Befriend += BefriendedBody;
            if (localUser != null)
                localUser.onMasterChanged += LocalUserOnMasterChanged;
        }
        
        private void LocalUserOnMasterChanged()
        {
            befriendedIndexes.Clear();
        }

        private void BefriendedBody(GameObject gameObject, CharacterMaster characterMaster)
        {
            if (localUser.cachedMasterObject != gameObject) return;
            
            var friendBody = characterMaster.GetBody();
            if (!friendBody?.AsValidOrNull()) return;
            
            if (!befriendedIndexes.Contains(friendBody.bodyIndex))
                befriendedIndexes.Add(friendBody.bodyIndex);
            
            SS2Log.Debug(befriendedIndexes.Count);
            if(befriendedIndexes.Count >= 20)
                Grant();
        }

        public override void OnUninstall()
        {
            base.OnUninstall();
            FriendManager.Befriend -= BefriendedBody;
            if (localUser != null)
                localUser.onMasterChanged -= LocalUserOnMasterChanged;
        }

        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex("ChirrBody");
        }
    }   
}