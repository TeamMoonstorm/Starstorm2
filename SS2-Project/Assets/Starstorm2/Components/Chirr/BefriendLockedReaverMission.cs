using System;
using System.Collections.Generic;
using System.Linq;
using EntityStates;
using HG;
using IL.EntityStates.NullifierMonster;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using R2API;
using RoR2;
using RoR2.Projectile;
using RoR2.UI;
using SS2;
using SS2.Components;
using SS2.Unlocks.Chirr;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

namespace Starstorm2.Components.Chirr
{
    public class BefriendLockedReaverMission : MonoBehaviour
    {
        public static BefriendLockedReaverMission instance;
        public CharacterMaster chirrMaster;
        public ChirrFriendController chirrFriendController;
        public FriendManager chirrFriendManager;
        public List<CharacterMaster> friends = new();
        public Action<bool> winState;
        public bool stopTracking;
        public bool failed;
        public static Action<CharacterMaster> grant;
        private int batteryCount;
        
        public void OnEnable()
        {
            instance = this;
            chirrMaster = GetComponent<CharacterMaster>();
            chirrFriendController = GetComponent<ChirrFriendController>();
            
            FriendManager.Befriend += OnFriendAdded;
            Inventory.onServerItemGiven += ShareNewItem;
            ObjectivePanelController.collectObjectiveSources += OnCollectObjectiveSources;
            
            if(chirrFriendController.currentFriend.master.AsValidOrNull())
                chirrFriendController.RemoveFriend(chirrFriendController.currentFriend.master);
            
            // i know hooks mid run are bad stinky no good but its either apply them once ever for the player 
            // to get the achievement or apply them always even when the achievement is inactive ,..,
            On.EntityStates.DeepVoidPortalBattery.Charged.OnEnter += ChargedOnOnEnter;
            On.RoR2.HealthComponent.TakeDamageProcess += HealthComponentOnTakeDamageProcess;
            DeathState.OnEnter += DeathStateOnOnEnter;
            DeathState.FixedUpdate += DeathStateOnOnExit;
        }
        
        private void ChargedOnOnEnter(On.EntityStates.DeepVoidPortalBattery.Charged.orig_OnEnter orig, EntityStates.DeepVoidPortalBattery.Charged self)
        {
            orig(self);

            //VoidStageMissionController.instance is server side but i dont want to network ittt ,.,.,.
            batteryCount++;
            SS2Log.Debug($"activated {batteryCount} spawned {VoidStageMissionController.instance._numBatteriesSpawned}");
            if (batteryCount < VoidStageMissionController.instance._numBatteriesSpawned) return;
            
            instance.stopTracking = true;
            instance.winState?.Invoke(true);
            grant?.Invoke(instance.chirrMaster);
            ObjectivePanelController.collectObjectiveSources -= instance.OnCollectObjectiveSources;

            if (!NetworkServer.active) return;
            
            foreach (CharacterMaster friend in instance.friends.ToArray())
            {
                friend?.AsValidOrNull()?.TrueKill();
            }
        }

        public void OnDisable()
        {
            instance = null;
            FriendManager.Befriend -= OnFriendAdded;
            Inventory.onServerItemGiven -= ShareNewItem;
            ObjectivePanelController.collectObjectiveSources -= OnCollectObjectiveSources;
            
            On.EntityStates.DeepVoidPortalBattery.Charged.OnEnter -= ChargedOnOnEnter;
            On.RoR2.HealthComponent.TakeDamageProcess -= HealthComponentOnTakeDamageProcess;
            DeathState.OnEnter -= DeathStateOnOnEnter;
            DeathState.FixedUpdate -= DeathStateOnOnExit;
        }

        public void OnCollectObjectiveSources(CharacterMaster master, List<ObjectivePanelController.ObjectiveSourceDescriptor> objectiveSourcesList)
        {
            if(master != chirrMaster) return;
            
            var newObjective = new ObjectivePanelController.ObjectiveSourceDescriptor
            {
                master = master,
                objectiveType = typeof(ReaverObjectiveTracker),
                source = this
            };

            objectiveSourcesList.Add(newObjective);
        }

        private void OnFriendAdded(GameObject chirr, CharacterMaster friendMaster)
        {
            if (gameObject != chirr) return;
            FailedMission();
        }

        public CharacterMaster FreedomSpawn(Vector3 position, string masterName)
        {
            if (!NetworkServer.active) return null;

            var spawnCard = Addressables.LoadAssetAsync<CharacterSpawnCard>(masterName).WaitForCompletion();
            var spawnRequest = new DirectorSpawnRequest(
                spawnCard,
                new DirectorPlacementRule
                {
                    placementMode = DirectorPlacementRule.PlacementMode.Direct,
                    position = position
                },
                RoR2Application.rng
            );
            spawnRequest.summonerBodyObject = chirrMaster.GetBody().AsValidOrNull() ? chirrMaster.GetBody().gameObject : null;
            spawnRequest.teamIndexOverride = TeamIndex.Player;
            spawnRequest.ignoreTeamMemberLimit = true;

            GameObject masterObj = spawnCard.DoSpawn(position, Quaternion.identity, spawnRequest).spawnedInstance;
            CharacterMaster master = masterObj.GetComponent<CharacterMaster>();

            AddFakeFriend(master);

            master.onBodyStart += LookAtChirr;

            void LookAtChirr(CharacterBody body)
            {
                var bodyPos = chirrMaster.GetBody() ? chirrMaster.GetBody().transform.position : position;
                if (body.characterDirection)
                    body.characterDirection.yaw = Quaternion.LookRotation(bodyPos - position, Vector3.up).eulerAngles.y;
                body.transform.rotation = Quaternion.LookRotation(bodyPos - position, Vector3.up);
                body.aimOriginTransform.rotation = Quaternion.LookRotation(bodyPos - position, Vector3.up);
                master.onBodyStart -= LookAtChirr;
            }
            
            return master;
        }
        
        private void AddFakeFriend(CharacterMaster master)
        {
            friends.Add(master);
            master.minionOwnership.SetOwner(chirrMaster);			
            master.onBodyDeath.AddListener(FakeFriendDeath);
            master.inventory.AddItemsFrom(chirrMaster.inventory, chirrFriendController.ItemFilter);
            master.inventory.ResetItemPermanent(RoR2Content.Items.UseAmbientLevel);
            master.inventory.GiveItemPermanent(SS2Content.Items.ChirrFriendHelper);
            master.inventory.GiveItemPermanent(SS2Content.Items.FlowerTurret);
            master.onBodyStart += body =>
            {
                body.bodyFlags |= CharacterBody.BodyFlags.ImmuneToVoidDeath;
                body.bodyFlags |= CharacterBody.BodyFlags.Void;
                body.bodyFlags |= CharacterBody.BodyFlags.ImmuneToLava;
                body.bodyFlags |= CharacterBody.BodyFlags.Mechanical; // makes immune to infestors stealing them from you ,., hidden lore theyre actually robots ,..,
                body.SetBuffCount(RoR2Content.Buffs.PermanentCurse.buffIndex, 60);
            };
        }
        
        private void ShareNewItem(Inventory inventory, ItemIndex itemIndex, int count)
        {
            if (inventory != chirrMaster.inventory) return;
            if (!chirrFriendController.ItemFilter(itemIndex)) return;
            
            foreach (CharacterMaster friend in friends.ToArray())
            {
                if (!friend.AsValidOrNull() || !friend.GetBody()?.AsValidOrNull())
                {
                    friends.Remove(friend);
                    continue;
                }
                SS2Log.Debug(friend.name);
                
                friend.inventory.GiveItemPermanent(itemIndex, count); // somehow nre ?
            }
        }

        private void FakeFriendDeath()
        {
            foreach (CharacterMaster friend in friends)
            {
                if (!friend.AsValidOrNull())
                {
                    friends.Remove(friend);
                    continue;
                }
                
                if (friend?.AsValidOrNull()?.lostBodyToDeath == false || friend?.AsValidOrNull()?.IsDeadAndOutOfLivesServer() == false) continue;
                FailedMission();
                return;
            }
        }

        private void FailedMission()
        {
            if (stopTracking) return;
            winState?.Invoke(false);
            stopTracking = true;
            failed = true;
            enabled = false;
            instance = this; // keep instance so you arent able to redo the achievement twice in a run ,.,

            if (!NetworkServer.active) return;
            SS2Log.Warning("death totoally smdf lskmdf sd failed .,.,");
            foreach (CharacterMaster friend in friends.ToArray())
            {
                friend?.AsValidOrNull()?.TrueKill();
                friends.Remove(friend);
            }
        }
        
        private void DeathStateOnOnExit(ILContext il)
        {
            ILCursor c = new ILCursor(il);
            
            /* // DestroyModel();
               IL_0013: ldarg.0
               IL_0014: call instance void EntityStates.GenericCharacterDeath::DestroyModel()
             */

            if (c.TryGotoNext(MoveType.Before,
                    x => x.MatchCallOrCallvirt<GenericCharacterDeath>(nameof(GenericCharacterDeath.DestroyModel))))
            {
                c.Emit(OpCodes.Ldarg, 0);
                c.EmitDelegate<Action<EntityStates.NullifierMonster.DeathState>>(state =>
                {
                    if (NetworkServer.active && state.characterBody.HasModdedBodyFlag(BefriendLockedReaverController.achievementBefriendFlag))
                    {
                        var position = state.characterBody.corePosition;
                        var pickup = ChirrDrownedAchievement.rewardDropTable.GeneratePickup(Run.instance.treasureRng);
                        PickupDropletController.CreatePickupDroplet(new GenericPickupController.CreatePickupInfo
                        {
                            pickup = pickup,
                            rotation = Quaternion.identity,
                            position = position
                        }, position, Vector3.up * 40f);

                        //do something other than killing them ,.., maybe upgrade to a void devestator ?.,,. small voidling ?.,,. small voidling .,,. :nikodurr: ,.,.
                        CharacterMaster miniCrab = instance.FreedomSpawn(position, "RoR2/DLC1/VoidMegaCrab/cscVoidMegaCrabAlly.asset");
                        miniCrab.inventory.GiveItemPermanent(SS2Content.Items.BoostCharacterSize, 30);
                        miniCrab.GetBody().AddTimedBuff(RoR2Content.Buffs.HiddenInvincibility, 4f);
                        BefriendLockedReaverNetwork.instance.RpcReaverDontDestroyOnLoad(miniCrab.gameObject);
                        
                        state.characterBody.RemoveModdedBodyFlag(BefriendLockedReaverController.achievementBefriendFlag);
                    }
                });
            }
        }

        private void DeathStateOnOnEnter(ILContext il)
        {
            ILCursor c = new ILCursor(il);
            
            if (c.TryGotoNext(MoveType.Before,
                    x => x.MatchCallOrCallvirt<ProjectileManager>(nameof(ProjectileManager.FireProjectile))))
            {
                c.Emit(OpCodes.Ldarg, 0);
                c.EmitDelegate<Func<FireProjectileInfo, EntityStates.NullifierMonster.DeathState, FireProjectileInfo>>((info, state) => 
                {
                    if (instance.failed) return info;
                    if (!instance.friends.Contains(state.characterBody.master)) return info;
                    info.projectilePrefab = ChirrDrownedAchievement.shedDeathProjectilePrefab;
                    state.characterBody.AddModdedBodyFlag(BefriendLockedReaverController.achievementBefriendFlag); // reusing the flag here .,, . master is destroyed as its destroyed .,., 
                    instance.friends.Remove(state.characterBody.master);
                    
                    SS2Log.Debug("new prefav " + info.projectilePrefab.name);

                    return info;
                });
                
                SS2Log.Debug("il hooked he si  sf s");
            }
            else
            {
                SS2Log.Error("faile ilo kookgko ");
            }
        }

        private void HealthComponentOnTakeDamageProcess(On.RoR2.HealthComponent.orig_TakeDamageProcess orig, RoR2.HealthComponent self, DamageInfo damageinfo)
        {
            if (self.body?.AsValidOrNull()?.master?.AsValidOrNull() && instance?.friends?.Contains(self.body.master) == true)
            {
                if (damageinfo.damageType.damageTypeExtended == DamageTypeExtended.DamageField)
                {
                    damageinfo.rejected = true;
                }
            }
            
            orig(self, damageinfo);
        }
    }
    
    public class ReaverObjectiveTracker : ObjectivePanelController.ObjectiveTracker
    {
        public BefriendLockedReaverMission targetReaverMission;
        public bool? localWinState;
        
        public override string GenerateString()
        {
            if (localWinState != null) 
                return localWinState == true ? 
                    Language.GetString("SS2_ACHIEVEMENT_CHIRR_DROWNED_OBJECTIVE_COMPLETED") : 
                    Language.GetString("SS2_ACHIEVEMENT_CHIRR_DROWNED_OBJECTIVE_FAILED");
            
            targetReaverMission ??= owner?.currentMaster?.gameObject.GetComponent<BefriendLockedReaverMission>();
            if (targetReaverMission)
                targetReaverMission.winState += b =>
                {
                    localWinState = b;
                };

            return Language.GetString("SS2_ACHIEVEMENT_CHIRR_DROWNED_OBJECTIVE");
        }

        public override bool IsDirty()
        {
            return !targetReaverMission || localWinState != null;
        }
        
        public override void OnRetired()
        {
            base.OnRetired();

            if (!localWinState.HasValue)
            {
                SetState(ObjectiveState.Inactive);
            }
            else
            {
                SetState(localWinState.Value ? ObjectiveState.Completed : ObjectiveState.Failure);
            }
        }
    }
}