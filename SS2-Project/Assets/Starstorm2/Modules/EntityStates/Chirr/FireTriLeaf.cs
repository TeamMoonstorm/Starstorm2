using UnityEngine;
using System;
using RoR2;
using RoR2.Projectile;
using SS2;
using SS2.Modules;

namespace EntityStates.Chirr
{

    public class FireTriLeaf : BaseSkillState
    {
        public static GameObject projectilePrefab;
        public static GameObject projectilePrefabIsopod;
        public static GameObject projectilePrefabAngel;
        public static GameObject projectilePrefabDemon;
        public static GameObject projectilePrefabBee;
        public static GameObject projectilePrefabBot;
        public static GameObject projectilePrefabDrowned;
        public static GameObject projectilePrefabOrchid;
        
        public string soundString;
        public GameObject muzzleEffectPrefab = null;

        public static float baseDuration = 0.8f;
        public static float fireTime = 0.3f;
        public static int numShots = 3;
        public static float bloom = 1f;
        public static float recoilAmplitude = 0.1f;

        public static float damageCoefficient;
        public static float procCoefficient;
        public static float force;

        public static float pitchCoefficient = 0.5f;
        public static float minSpreadCoefficient = 0.5f;
        public static float minSpread = 0f;
        public static float maxSpread = 5.5f;

        private float duration;
        private int shotsFired;
        private float fireInterval;
        private float fireStopwatch;

        private bool isCrit;

        [NonSerialized]
        private static bool additivetest = true;
        [NonSerialized]
        private static bool fullbodytest = false;
        public override void OnEnter()
        {
            base.OnEnter();
            base.StartAimMode();
            this.duration = baseDuration / this.attackSpeedStat;
            this.fireInterval = duration * fireTime / numShots;

            this.isCrit = base.RollCrit();
            Util.PlaySound("ChirrFirePrimary", base.gameObject);
            string layerName = fullbodytest ? "FullBody, " : "Gesture, ";
            layerName += additivetest ? "Additive" : "Override";
            base.PlayAnimation(layerName, "FirePrimary", "Primary.playbackRate", this.duration);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();

            this.fireStopwatch -= Time.fixedDeltaTime;

            if(this.fireStopwatch <= 0 && this.shotsFired < numShots)
            {
                this.fireStopwatch += this.fireInterval;
                this.Fire();
            }

            if(base.fixedAge >= this.duration)
            {
                this.outer.SetNextStateToMain();
                return;
            }
        }

        public override void OnExit()
        {
            base.OnExit();
        }

        private void Fire()
        {
            this.shotsFired++;
            Util.PlaySound("ChirrFirePrimarySingle", base.gameObject);
            //Animation??
            //EffectManager.SimpleMuzzleFlash(muzzleEffectPrefab, base.gameObject, this.muzzleName, true);
            AddRecoil(-1f * recoilAmplitude, -1.5f * recoilAmplitude, -0.25f * recoilAmplitude, 0.25f * recoilAmplitude);
            base.characterBody.AddSpreadBloom(bloom);

            if (base.isAuthority)
            {
                float minSpreadLerped = Mathf.Lerp(FireTriLeaf.minSpread, FireTriLeaf.maxSpread * minSpreadCoefficient, (float)shotsFired / (float)numShots);
                float maxSpreadLerped = Mathf.Lerp(FireTriLeaf.minSpread, FireTriLeaf.maxSpread, (float)shotsFired / (float)numShots);
                Ray aimRay = base.GetAimRay();
                aimRay.direction = Util.ApplySpread(aimRay.direction, minSpreadLerped, maxSpreadLerped, 1f, pitchCoefficient);
                GameObject projectilePrefabSkinned = SkinSpecificOverrides.GetSkinName(characterBody) switch
                {
                    "SS2_SKIN_CHIRR_ISOPOD" => projectilePrefabIsopod,
                    "SS2_SKIN_CHIRR_ANGEL" => projectilePrefabAngel,
                    "SS2_SKIN_CHIRR_DEMON" => projectilePrefabDemon,
                    "SS2_SKIN_CHIRR_BEE" => projectilePrefabBee,
                    "SS2_SKIN_CHIRR_GRANDMASTERY" => projectilePrefabBot,
                    "SS2_SKIN_CHIRR_DROWNED" => projectilePrefabDrowned,
                    "SS2_SKIN_CHIRR_ORCHID" => projectilePrefabOrchid,
                    _ => projectilePrefab
                };
                
                ProjectileManager.instance.FireProjectile(projectilePrefabSkinned, aimRay.origin, 
                    Util.QuaternionSafeLookRotation(aimRay.direction), base.gameObject, 
                    this.damageStat * damageCoefficient, force, this.isCrit, damageType: new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Primary));
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Skill;
        }
    }
}
