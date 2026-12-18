using System.Collections.Generic;
using R2API;
using RoR2;
using SS2;
using SS2.Components;
using UnityEngine;
using UnityEngine.Networking;

namespace Starstorm2.Components.Chirr
{
    public class BefriendLockedReaverController : MonoBehaviour
    {
        public static List<BefriendLockedReaverController> instances = new List<BefriendLockedReaverController>();
        public static CharacterBodyAPI.ModdedBodyFlag achievementBefriendFlag = CharacterBodyAPI.ReserveBodyFlag();
        public GameObject capsuleObject;
        public string pathTarget;
        public HurtBox hurtBox;
        public CharacterBody dummyBody;

        public ChirrFriendTracker chirrFriendTracker;
        public bool freedom;
        public GameObject frozenReaver;
        private float timer;
        private GameObject explosionPrefab;

        public void Start()
        {
            instances.Add(this);
            
            dummyBody = GetComponent<CharacterBody>();
            dummyBody.modelLocator.modelTransform.gameObject.SetActive(false);
            frozenReaver = GameObject.Find(pathTarget);
            dummyBody.transform.position = new Vector3(frozenReaver.transform.position.x, frozenReaver.transform.position.y + 5f, frozenReaver.transform.position.z);
            
            dummyBody.mainHurtBox = hurtBox;
            dummyBody.hurtBoxGroup.mainHurtBox = hurtBox;
            hurtBox.healthComponent = dummyBody.healthComponent;
            HG.ArrayUtils.ArrayAppend(ref dummyBody.hurtBoxGroup.hurtBoxes, hurtBox);
            hurtBox.teamIndex = TeamIndex.Monster;
            hurtBox.enabled = false;
            hurtBox.enabled = true; // rerun onenabled .,. ,doesnt work otherwise <3 ,,.

            explosionPrefab = SS2Assets.LoadAsset<GameObject>("ShopkeeperKickFromShopExplosion", SS2Bundle.Chirr);
    
            ChirrFriendOrb.FriendOrbLandServer += BefriendedBody;
        }
        
        private void BefriendedBody(ChirrFriendTracker tracker, CharacterBody body)
        {
            if (body.baseNameToken != RoR2Content.BodyPrefabs.NullifierBody.baseNameToken) return;
            BefriendLockedReaverNetwork.instance.RpcReaverUnlocked(tracker.gameObject);
        }

        public void FixedUpdate()
        {
            if (!freedom) return;
            
            timer += Time.fixedDeltaTime;
            if (timer < 3f) return;
            
            frozenReaver.transform.parent.gameObject.SetActive(false);
            gameObject.SetActive(false);
            
            EffectManager.SpawnEffect(EffectCatalog.FindEffectIndex("NullifierDeathBombExplosion"), new EffectData()
            {
                origin = gameObject.transform.position,
            }, false);
            EffectManager.SimpleEffect(explosionPrefab, 
                base.transform.position, 
                Util.QuaternionSafeLookRotation(Vector3.up),
                transmit: false);
            if(pathTarget == "HOLDER: Starting Cave/HOLDER: Arena Entrance/LockedNullifier/mdlNullifier")
                Util.PlaySound("Stop_nullifier_death_vortex_loop", gameObject);
            
            if (!chirrFriendTracker.characterBody.master.TryGetComponent(out BefriendLockedReaverMission missionController))
                missionController = chirrFriendTracker.characterBody.master.gameObject.AddComponent<BefriendLockedReaverMission>();
            CharacterMaster master = missionController.FreedomSpawn(gameObject.transform.position, "RoR2/Base/Nullifier/cscNullifierAlly.asset");
            
            if (NetworkServer.active)
                BefriendLockedReaverNetwork.instance.RpcReaverDontDestroyOnLoad(master.gameObject);
        }

        public void OnDestroy()
        {
            instances.Remove(this);
            ChirrFriendOrb.FriendOrbLandServer -= BefriendedBody;
        }
    }
}