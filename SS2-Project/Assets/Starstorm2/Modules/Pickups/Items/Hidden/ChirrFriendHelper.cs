using System;
using R2API;
using RoR2;
using RoR2.Items;
using RoR2.CharacterAI;
using EntityStates.AI.Walker;
using UnityEngine;
using UnityEngine.Networking;

using MSU;
using System.Collections.Generic;
using RoR2.ContentManagement;
using SS2.Modules;

namespace SS2.Items
{
    public sealed class ChirrFriendHelper : SS2Item
    {
        public override SS2AssetRequest AssetRequest => SS2Assets.LoadAssetAsync<ItemAssetCollection>("acChirrFriendHelper", SS2Bundle.Chirr);

        public static float attackSpeedToCooldownConversion = 1f;
        public static float aimSpeedCoefficient = 3f;

        public static float maxEnemyTargetDistance = 80f;
        public static float leashDistance = 160f;
        public static float leashTeleportOffset = 10f;

        private static GameObject _jitterEffect;
        private static Material DemonMatReplacement;
        
        public override void Initialize()
        {
            _jitterEffect = AssetCollection.FindAsset<GameObject>("FriendJitterEffect");
            DemonMatReplacement = AssetCollection.FindAsset<Material>("matFriendOverlayDemonReplacement");
        }

        public override bool IsAvailable(ContentPack contentPack)
        {
            return contentPack.survivorDefs.Find("Chirr");
        }

        public sealed class BodyBehavior : BaseItemBodyBehavior, IBodyStatArgModifier
        {
            [ItemDefAssociation]
            private static ItemDef GetItemDef() => SS2Content.Items.ChirrFriendHelper;
            private float leashTimer = 2f;
            private GameObject jitterBonesEffect;
            private BuffDef friendBuff;
            public static Dictionary<string, BuffDef> skinBuffReplacements = new();
            
            private void Start()
            {
                if (NetworkServer.active)
                {
                    CharacterBody ownerBody = body.AsValidOrNull()?.master.AsValidOrNull()?.minionOwnership.AsValidOrNull()?.ownerMaster.AsValidOrNull()?.GetBody();
                    friendBuff = SS2Content.Buffs.BuffChirrFriend;
                    if (!ownerBody)
                        body.master.minionOwnership.ownerMaster.onBodyStart += characterBody => { OwnerMasterOnonBodyStart(characterBody); };
                    else
                        OwnerMasterOnonBodyStart(ownerBody);
                    
                    body.AddBuff(friendBuff);
                }

                CharacterModel model = body.modelLocator.modelTransform.GetComponent<CharacterModel>();
                if (!model) return;
                SkinnedMeshRenderer renderer = model.mainSkinnedMeshRenderer;
                this.jitterBonesEffect = UnityEngine.Object.Instantiate<GameObject>(_jitterEffect, model.transform);
                if (renderer)
                {
                    JitterBones[] components = this.jitterBonesEffect.GetComponents<JitterBones>();
                    for (int i = 0; i < components.Length; i++)
                    {
                        components[i].skinnedMeshRenderer = renderer;
                    }
                }
            }

            private void OwnerMasterOnonBodyStart(CharacterBody skinnedBody, bool addSkinListner = true)
            {
                if (addSkinListner)
                {
                    skinnedBody.modelLocator.modelTransform.GetComponent<ModelSkinController>().onSkinApplied += i => 
                    {
                        SS2Log.Debug("different skin applied ,.");
                        OwnerMasterOnonBodyStart(skinnedBody, false);
                    };
                }
                
                string nameToken = SkinCatalog.FindCurrentSkinDefForBodyInstance(skinnedBody.gameObject)?.nameToken;
                if (nameToken != null && skinBuffReplacements.TryGetValue(nameToken, out BuffDef buffDef))
                {
                    body.RemoveBuff(friendBuff);
                    friendBuff = buffDef;
                    body.AddBuff(friendBuff);
                }
            }

            private void OnDestroy()
            {
                if (this.jitterBonesEffect) Destroy(this.jitterBonesEffect);
                if (NetworkServer.active && base.body.enabled)
                {
                    SS2Log.Debug($"removing buff {friendBuff.name}");
                    body.SetBuffCount(friendBuff.buffIndex, 0);
                }
            }
            
            private void FixedUpdate()
            {
                // get owner
                GameObject ownerBodyObject = body.AsValidOrNull()?.master.AsValidOrNull()?.minionOwnership.AsValidOrNull()?.ownerMaster.AsValidOrNull()?.GetBodyObject();
                if (!ownerBodyObject.AsValidOrNull()) return;

                // if we are too far away from chirr, "respawn" next to her
                Vector3 ownerPosition = ownerBodyObject.transform.position;
                float distanceBetween = (ownerPosition - base.transform.position).magnitude;
                if (distanceBetween >= leashDistance)
                {
                    leashTimer -= Time.fixedDeltaTime;
                    if (leashTimer <= 0)
                    {
                        leashTimer += 2f;
                        Vector3 offset = UnityEngine.Random.insideUnitCircle * leashTeleportOffset;
                        Vector3 safePosition = TeleportHelper.FindSafeTeleportDestination(ownerPosition + offset, base.body, RoR2Application.rng) ?? ownerPosition + Vector3.up * 10;
                        TeleportHelper.TeleportBody(base.body, safePosition);
                        EntityStateMachine body = EntityStateMachine.FindByCustomName(base.gameObject, "Body");
                        if (body)
                        {
                            body.SetNextState(EntityStateCatalog.InstantiateState(body.initialStateType.stateType)); // doesnt work every time? idk why
                        }
                    }

                }
            }

            public void ModifyStatArguments(RecalculateStatsAPI.StatHookEventArgs args)
            {
                // 1 - 1/(1+cdr)          
                float cooldownReduction = Mathf.Max((body.attackSpeed - 1) * attackSpeedToCooldownConversion, 0);
                args.cooldownMultAdd -= Util.ConvertAmplificationPercentageIntoReductionPercentage(cooldownReduction * 100f) / 100f;
            }
        }

        // makes AI machine use FollowLeader to follow chirr around
        // makes AI more competent in general hopefully
        public sealed class MasterBehavior : BaseItemMasterBehaviour
        {
            [ItemDefAssociation]
            private static ItemDef GetItemDef() => SS2Content.Items.ChirrFriendHelper;

            private GameObject ownerBodyObject;
            private EntityStateMachine stateMachine;
            private BaseAI ai;
            private GameObject originalLeader;
            bool wasFullVision;

            private void OnEnable()
            {
                if (master.aiComponents.Length > 0)
                {
                    this.ai = master.aiComponents[0];
                    ai.aimVectorMaxSpeed *= aimSpeedCoefficient;
                    this.stateMachine = ai.stateMachine;
                    this.stateMachine.nextStateModifier += ModifyNextState;
                    ai.scanState = new EntityStates.SerializableEntityStateType(typeof(FollowLeader));
                    wasFullVision = ai.fullVision;
                    ai.fullVision = true;
                    originalLeader = ai.leader.gameObject;
                    ai.leader.gameObject = ownerBodyObject;
                    ai.currentEnemy.Reset();
                    ai.customTarget.Reset();
                    ai.buddy.Reset();
                    ai.ForceAcquireNearestEnemyIfNoCurrentEnemy();
                }
            }

            private void FixedUpdate()
            {
                //get chirr's and our own body objects
                CharacterMaster ownerMaster = master.minionOwnership.ownerMaster;
                this.ownerBodyObject = ownerMaster ? ownerMaster.GetBodyObject() : null;
                GameObject bodyObject = master.GetBodyObject();

                if (!ai || !bodyObject) return;

                this.ResetTargetIfDead();

                // if target is too far away, start following owner again
                Vector3 targetPosition = bodyObject.transform.position;
                ai.currentEnemy.GetBullseyePosition(out targetPosition);
                float distanceBetween = (targetPosition - bodyObject.transform.position).magnitude;
                if (distanceBetween > maxEnemyTargetDistance && this.stateMachine.state is Combat)
                {
                    this.stateMachine.SetNextState(new FollowLeader { leader = this.ownerBodyObject });
                }

            }
            private void ModifyNextState(EntityStateMachine machine, ref EntityStates.EntityState nextState)
            {
                if (nextState is LookBusy || nextState is Wander)
                {
                    nextState = new FollowLeader { leader = this.ownerBodyObject };
                }
            }
            private void ResetTargetIfDead()
            {
                BaseAI.Target target = ai.currentEnemy;
                if (!ai.body) return;
                if (!target.gameObject || (target.healthComponent && !target.healthComponent.alive))
                {
                    ai.currentEnemy.Reset();
                    ai.ForceAcquireNearestEnemyIfNoCurrentEnemy();
                }
            }
            private void OnDisable()
            {
                if (master.aiComponents.Length > 0 && master.aiComponents[0].enabled)
                {
                    BaseAI ai = master.aiComponents[0];
                    ai.aimVectorMaxSpeed /= aimSpeedCoefficient;
                    ai.stateMachine.nextStateModifier -= ModifyNextState;
                    ai.scanState = new EntityStates.SerializableEntityStateType(typeof(Wander)); // this should be fine. all ai uses wander.
                    ai.fullVision = wasFullVision;
                    ai.leader.gameObject = originalLeader;
                    ai.currentEnemy.Reset();
                    ai.customTarget.Reset();
                    ai.buddy.Reset();
                    ai.enemyAttention = 0f;
                    ai.ForceAcquireNearestEnemyIfNoCurrentEnemy();
                }
            }
        }

        public sealed class BuffBehavior : BaseBuffBehaviour
        {
            [BuffDefAssociation]
            private static BuffDef GetBuffDef() => SS2Content.Buffs.BuffChirrFriendDemon;
            
            private List<Material> baseMats = new();
            private CharacterModel model;

            public void OnEnable()
            {
                SS2Log.Debug("ran buff behavior");
                ModelLocator modelLoc = characterBody.modelLocator;
                if (modelLoc)
                {
                    Transform modelTransform = modelLoc.modelTransform;
                    if (modelTransform)
                    {
                        model = modelTransform.gameObject.GetComponent<CharacterModel>();
                    }
                }

                ApplyGhostMat(0);
            }
            
            private void ApplyGhostMat(int obj)
            {
                SS2Log.Debug("asdasdads");
                if (!model) return;
                SS2Log.Debug("3234");
                
                for (int i = 0; i < model.baseRendererInfos.Length; i++)
                {
                    SS2Log.Debug("efefwefwef");
                    var mat = model.baseRendererInfos[i].defaultMaterial;
                   
                    SS2Log.Debug("swapping shader real " + mat.shader.name + " | " + DemonMatReplacement);
                    mat = DemonMatReplacement;
                    
                    baseMats.Add(model.baseRendererInfos[i].defaultMaterial);
                    if (model.baseRendererInfos[i].defaultMaterial.shader.name.StartsWith("Hopoo Games/Deferred"))
                    {
                        model.baseRendererInfos[i].defaultMaterial = mat;
                        model.baseRendererInfos[i].renderer.materials[0] = mat;
                    }
                }
            }

            public void OnDisable()
            {
                if (model)
                {
                    for (int i = 0; i < baseMats.Count; i++)
                    {
                        if (model.baseRendererInfos[i].defaultMaterial == DemonMatReplacement)
                        {
                            model.baseRendererInfos[i].defaultMaterial = baseMats[i];
                            model.baseRendererInfos[i].renderer.materials[0] = baseMats[i];
                        }
                    }
                }
            }
        }
    }
}
