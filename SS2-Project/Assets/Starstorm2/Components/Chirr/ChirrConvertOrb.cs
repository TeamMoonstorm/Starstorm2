using System;
using R2API;
using RoR2;
using RoR2.Orbs;
using SS2.Modules;
using Starstorm2.Components.Chirr;
using UnityEngine;
namespace SS2.Components
{
    public class ChirrFriendOrb : GenericDamageOrb
    {
        public static Action<ChirrFriendTracker, CharacterBody> FriendOrbLandServer; 
        public ChirrFriendTracker tracker;
        public float buffDuration = 8f;
        public float convertHealthFraction = 0.5f;

        public override GameObject GetOrbEffect()
        {
            return SkinSpecificOverrides.GetSkinName(tracker.characterBody) switch
            {
                "SS2_SKIN_CHIRR_ISOPOD" => SS2Assets.LoadAsset<GameObject>("BefriendOrbEffectIsopod", SS2Bundle.Chirr),
                "SS2_SKIN_CHIRR_ANGEL" => SS2Assets.LoadAsset<GameObject>("BefriendOrbEffectAngel", SS2Bundle.Chirr),
                "SS2_SKIN_CHIRR_DEMON" => SS2Assets.LoadAsset<GameObject>("BefriendOrbEffectDemon", SS2Bundle.Chirr),
                "SS2_SKIN_CHIRR_BEE" => SS2Assets.LoadAsset<GameObject>("BefriendOrbEffectBee", SS2Bundle.Chirr),
                "SS2_SKIN_CHIRR_GRANDMASTERY" => SS2Assets.LoadAsset<GameObject>("BefriendOrbEffectBot", SS2Bundle.Chirr),
                "SS2_SKIN_CHIRR_DROWNED" => SS2Assets.LoadAsset<GameObject>("BefriendOrbEffectDrowned", SS2Bundle.Chirr),
                "SS2_SKIN_CHIRR_ORCHID" => SS2Assets.LoadAsset<GameObject>("BefriendOrbEffectOrchid", SS2Bundle.Chirr),
                _ => UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Croco/CrocoDiseaseOrbEffect.prefab").WaitForCompletion()
            };
        }

        public override void OnArrival()
        {
            base.OnArrival();
            if (!this.target) return;

            if(this.tracker && this.tracker.friendOwnership)
            {
                FriendOrbLandServer?.Invoke(tracker, target.healthComponent.body);
                //achievement bodies usually only want the initial orb strike and do special logic .,., .,
                if (target.healthComponent.body.HasModdedBodyFlag(BefriendLockedReaverController.achievementBefriendFlag))
                    return;
                
                ConvertBehavior convertBehavior = this.target.healthComponent.gameObject.GetComponent<ConvertBehavior>();
                if(!convertBehavior) convertBehavior = this.target.healthComponent.gameObject.AddComponent<ConvertBehavior>();
                convertBehavior.lifetime = this.buffDuration;
                convertBehavior.convertHealthFraction = this.convertHealthFraction;

                convertBehavior.chirrFriendTracker = this.tracker;

                var inflictDotInfo = new InflictDotInfo
                {
                    victimObject = target.healthComponent.gameObject,
                    attackerObject = attacker,
                    dotIndex = Survivors.Chirr.ConvertDotIndex,
                    duration = buffDuration,
                    damageMultiplier = 1.0f,
                };
                DotController.InflictDot(ref inflictDotInfo);
            }
        }

        public class ConvertBehavior : MonoBehaviour, IOnTakeDamageServerReceiver
        {
            public ChirrFriendTracker chirrFriendTracker;
            public CharacterBody body;
            public float convertHealthFraction = 0.5f;
            public float lifetime;
            private float stopwatch;
            private void OnEnable()
            {
                HealthComponent h = base.GetComponent<HealthComponent>();
                this.body = h.body;
                h.AddOnTakeDamageServerReceiver(this);
            }
            private void OnDisable()
            {
                body.healthComponent.RemoveOnTakeDamageServerReceiver(this);
            }
            private void FixedUpdate()
            {
                this.stopwatch += Time.fixedDeltaTime;
                if (this.stopwatch >= lifetime || !body.HasBuff(SS2Content.Buffs.BuffChirrConvert)) Destroy(this);
            }
            public void OnTakeDamageServer(DamageReport damageReport)
            {
                // MIND CONTROLLING PLAYER WOULD BE FUNNY.... but alas...
                if(damageReport.victimBody != null && damageReport.victimBody.HasBuff(SS2Content.Buffs.BuffChirrConvert) && !damageReport.victimBody.isPlayerControlled && damageReport.victimBody.healthComponent.combinedHealthFraction < convertHealthFraction)
                {
                    if (chirrFriendTracker && chirrFriendTracker.friendOwnership)
                    {
                        chirrFriendTracker.friendOwnership.AddFriend(damageReport.victimMaster);
                        Destroy(this);
                    }
                }
            }
        }
    }
}
