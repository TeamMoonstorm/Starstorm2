using System;
using R2API;
using RoR2;
using SS2;
using SS2.Components;
using SS2.Unlocks.Chirr;
using UnityEngine;
using UnityEngine.Networking;

namespace Starstorm2.Components.Chirr
{
    public class BefriendDevilNetwork : NetworkBehaviour
    {
        public static BefriendDevilNetwork instance;
        public static Action<CharacterBody> grantAchievement;
        private GameObject skeletonObject;

        public void OnEnable()
        {
            instance = this;
            
            skeletonObject = GameObject.Find("HOLDER: Hidden Altar Stuff/AltarCenter/AltarSkeletonBody");
            skeletonObject.GetComponent<GameObjectUnlockableFilter>().active = false;
            skeletonObject.SetActive(true);
            skeletonObject.GetComponent<CharacterBody>().AddModdedBodyFlag(BefriendLockedReaverController.achievementBefriendFlag);
            
            ChirrFriendOrb.FriendOrbLandServer += BefriendedBody;
        }

        private void BefriendedBody(ChirrFriendTracker tracker, CharacterBody body)
        {
            if (body.baseNameToken != RoR2Content.BodyPrefabs.AltarSkeletonBody.baseNameToken) return;
            RpcAddAltarController(tracker.gameObject);
        }
        
        [ClientRpc]
        public void RpcRecievedBefriendChirr(GameObject chirrBefriendedNew)
        {
            grantAchievement?.Invoke(chirrBefriendedNew.GetComponent<CharacterBody>());
        }

        [ClientRpc]
        private void RpcAddAltarController(GameObject body)
        {
            BefriendAltarController bac = skeletonObject.AddComponent<BefriendAltarController>();
            bac.chirrTracker = body.GetComponent<ChirrFriendTracker>();
            bac.Befriend();
        }

        public void OnDisable()
        {
            instance = null;
            ChirrFriendOrb.FriendOrbLandServer -= BefriendedBody;
        }
    }
}