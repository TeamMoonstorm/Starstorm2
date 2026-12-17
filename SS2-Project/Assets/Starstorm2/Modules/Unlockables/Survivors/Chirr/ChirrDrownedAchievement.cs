using System;
using System.Collections;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using RoR2;
using RoR2.Achievements;
using UnityEngine.SceneManagement;
using UnityEngine;
using MSU;
using R2API;
using RoR2.ContentManagement;
using RoR2.Projectile;
using SS2.Components;
using Starstorm2.Components.Chirr;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace SS2.Unlocks.Chirr
{
    public sealed class ChirrDrownedAchievement : BaseAchievement
    {
        public override void OnInstall()
        {
            base.OnInstall();
            BefriendLockedReaverMission.grant += Grant;
            Run.onClientGameOverGlobal += OnClientGameOverGlobal;
        }

        private void Grant(CharacterMaster master)
        {
            if(localUser.cachedMaster == master)
                Grant();
        }
        
        private void OnClientGameOverGlobal(Run run, RunReport runReport)
        {
            if ((bool)runReport.gameEnding && runReport.gameEnding.cachedName == "MainEnding")
            {
                if(localUser.cachedMaster?.GetComponent<BefriendLockedReaverMission>())
                    Grant();
            }
        }

        public override void OnUninstall()
        {
            base.OnUninstall();
            BefriendLockedReaverMission.grant -= Grant;
            Run.onClientGameOverGlobal -= OnClientGameOverGlobal;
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
        
        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex("ChirrBody");
        }
        
        private class ChirrDrownedServerAchievement : BaseServerAchievement
        {
            public override void OnInstall()
            {
                base.OnInstall();
                Stage.onServerStageBegin += StageOnServerStageBegin;
            }

            private void StageOnServerStageBegin(Stage stage)
            {
                if (stage.sceneDef.baseSceneName != "bazaar") return;
                if (BefriendLockedReaverNetwork.instance) return;
                
                GameObject networkReaver = Object.Instantiate(SS2Assets.LoadAsset<GameObject>("NetworkReaverUnlock", SS2Bundle.Chirr));
                NetworkServer.Spawn(networkReaver);
            }

            public override void OnUninstall()
            {
                base.OnUninstall();
                Stage.onServerStageBegin -= StageOnServerStageBegin;
            }
        }
        
        public static RuntimeAnimatorController reaverFreedom;
        public static PickupDropTable rewardDropTable;
        public static GameObject lockedReaverDummyPrefab;
        public static GameObject lockedReaverDummy2Prefab;
        public static GameObject shedDeathProjectilePrefab;

        [MSU.AsyncAssetLoad]
        public static IEnumerator Init()
        {
            SS2Log.Debug("running prefab setup on achiveemnt ,.");
            reaverFreedom = SS2Assets.LoadAsset<RuntimeAnimatorController>("ReaverFreedom", SS2Bundle.Chirr);

            Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Nullifier/NullifierDeathBombProjectile.prefab").Completed += handle =>
            {
                shedDeathProjectilePrefab = handle.Result.InstantiateClone("DeathBombExplosionSmall", true);
                shedDeathProjectilePrefab.transform.localScale *= 0.4f;
                shedDeathProjectilePrefab.GetComponent<ProjectileImpactExplosion>().blastRadius *= 0.4f;
                var controller = shedDeathProjectilePrefab.GetComponent<ProjectileController>();
                Addressables.LoadAssetAsync<GameObject>(controller.ghostPrefabAddress.AssetGUID).Completed += handleGhost =>
                    {
                        controller.ghostPrefab = handleGhost.Result.InstantiateClone("DeathBombExplosionGhostSmall", false);
                        controller.ghostPrefab.transform.localScale *= 0.4f;
                        controller.ghostPrefabAddress = new AssetReferenceGameObject(string.Empty);
                    };
                
                SS2Content.SS2ContentPack.projectilePrefabs.Add(new[] { shedDeathProjectilePrefab });
            };

            Addressables.LoadAssetAsync<PickupDropTable>("RoR2/DLC1/TreasureCacheVoid/dtVoidLockbox.asset").Completed += handle =>
            {
                rewardDropTable = handle.Result;
            };
            
            Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Nullifier/NullifierBody.prefab").Completed += handle =>
            {
                lockedReaverDummyPrefab = handle.Result.InstantiateClone("dummyReaver", true);
                CreateDummyAchievementHurtbox(lockedReaverDummyPrefab, "HOLDER: Starting Cave/HOLDER: Arena Entrance/LockedNullifier/mdlNullifier");
                
                lockedReaverDummy2Prefab = handle.Result.InstantiateClone("dummyReaver2", true);
                CreateDummyAchievementHurtbox(lockedReaverDummy2Prefab, "HOLDER: Starting Cave/HOLDER: Arena Entrance/LockedNullifier (3)/mdlNullifier");
                
                SS2Content.SS2ContentPack.networkedObjectPrefabs.Add(new[] { lockedReaverDummyPrefab, lockedReaverDummy2Prefab });
            };
            
            yield return null;
            
            void CreateDummyAchievementHurtbox(GameObject prefab, string path)
            {
                CharacterBody dummyBody = prefab.GetComponent<CharacterBody>();
                dummyBody.bodyFlags = CharacterBody.BodyFlags.Buddha;
                dummyBody.AddModdedBodyFlag(BefriendLockedReaverController.achievementBefriendFlag);
                
                Object.Destroy(prefab.GetComponent<CharacterDeathBehavior>());
                Object.Destroy(prefab.GetComponent<KinematicCharacterController.KinematicCharacterMotor>());
                Object.Destroy(prefab.GetComponent<CharacterMotor>());
                
                var controller = prefab.AddComponent<BefriendLockedReaverController>();
                controller.pathTarget = path;
            
                var capsuleCollider = prefab.AddComponent<CapsuleCollider>();
                capsuleCollider.radius = 2.72f;
                capsuleCollider.height = 2.72f;
            
                var hurtBox = prefab.AddComponent<HurtBox>();
                hurtBox.isBullseye = true;
                hurtBox.teamIndex = TeamIndex.Monster;
                
                controller.capsuleObject = prefab;
                controller.hurtBox = hurtBox;
            }
        }
    }   
}