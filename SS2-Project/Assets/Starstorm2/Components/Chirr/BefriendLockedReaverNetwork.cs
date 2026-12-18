using RoR2;
using SS2;
using SS2.Components;
using SS2.Unlocks.Chirr;
using UnityEngine;
using UnityEngine.Networking;

namespace Starstorm2.Components.Chirr
{
    public class BefriendLockedReaverNetwork : NetworkBehaviour
    {
        public static BefriendLockedReaverNetwork instance;
        private GameObject preExplosionPrefab;

        public void OnEnable()
        {
            instance = this;
            
            foreach (var pcmc in PlayerCharacterMasterController.instances)
            {
                if (pcmc.master.GetComponent<BefriendLockedReaverMission>() != null)
                    return;
            }
            
            //didd i think there were only two reavers when writing the achievement and didnt want to change it ?? whatttttt noooooo ..,.,
            GameObject lockedReaver3 = GameObject.Find("HOLDER: Starting Cave/HOLDER: Arena Entrance/LockedNullifier (2)");
            if(lockedReaver3)
                lockedReaver3.SetActive(false);
            GameObject lockedReaver4 = GameObject.Find("HOLDER: Starting Cave/HOLDER: Arena Entrance/LockedNullifier (4)");
            if(lockedReaver4)
                lockedReaver4.SetActive(false);
            
            DontDestroyOnLoad(gameObject);

            Run.onRunDestroyGlobal += DestroyOnRunEnd;

            preExplosionPrefab = SS2Assets.LoadAsset<GameObject>("ReaverFreedomPreExplosion", SS2Bundle.Chirr);

            if (!NetworkServer.active) return;
            
            NetworkServer.Spawn(Instantiate(ChirrDrownedAchievement.lockedReaverDummyPrefab));
            NetworkServer.Spawn(Instantiate(ChirrDrownedAchievement.lockedReaverDummy2Prefab));
        }

        private void DestroyOnRunEnd(Run obj)
        {
            Destroy(gameObject);
        }

        [ClientRpc]
        public void RpcReaverDontDestroyOnLoad(GameObject master)
        {
            BefriendLockedReaverMission.instance.friends.Add(master.GetComponent<CharacterMaster>());
            DontDestroyOnLoad(master);
        }

        [ClientRpc]
        public void RpcReaverUnlocked(GameObject body)
        {
            var tracker = body.GetComponent<ChirrFriendTracker>();
            foreach (var controller in BefriendLockedReaverController.instances)
            {
                controller.chirrFriendTracker = tracker;
                controller.hurtBox.enabled = false;
                
                Animator reaverAnimator = controller.frozenReaver.GetComponent<Animator>();
                reaverAnimator.runtimeAnimatorController = ChirrDrownedAchievement.reaverFreedom;
                
                if(controller.pathTarget == "HOLDER: Starting Cave/HOLDER: Arena Entrance/LockedNullifier/mdlNullifier")
                    Util.PlaySound("Play_nullifier_death_vortex_loop", controller.frozenReaver);
                EffectManager.SimpleEffect(preExplosionPrefab, 
                    controller.capsuleObject.transform.position, 
                    Util.QuaternionSafeLookRotation(Vector3.up), 
                    transmit: false);

                controller.freedom = true;
            }
        }
       
        private void OnDisable()
        {
            instance = null;
            Run.onRunDestroyGlobal -= DestroyOnRunEnd;
        }
    }
}