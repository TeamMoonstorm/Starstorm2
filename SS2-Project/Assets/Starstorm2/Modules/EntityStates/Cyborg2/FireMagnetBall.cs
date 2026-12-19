using System;
using RoR2;
using UnityEngine;
using RoR2.Projectile;
namespace EntityStates.Cyborg2
{
    public class FireMagnetBall : BaseSkillState
    {
        public static GameObject projectilePrefab;
        public static string soundString = "Play_captain_m2_tazer_shoot";
        public static GameObject muzzleEffectPrefab;

        public static float bloom = 0.5f;
        public static float recoilAmplitude = 3f;
        public static float baseDuration = 1.5f;
        public static float earlyExitTime = 0.5f;
        private static float damageCoefficient = 7f;
        public static float force = 500f;
        private static float chargeTime = 0.2f;

        private static float selfKnockbackForce = 6000f;

        private float duration;
        private bool hasFired;
        public override void OnEnter()
        {
            base.OnEnter();
            this.duration = baseDuration / attackSpeedStat;
            StartAimMode();
            base.PlayAnimation("Gesture, Override", "FireTeleporter", "Utility.playbackRate", this.duration);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if(base.fixedAge >= this.duration * chargeTime && !this.hasFired)
            {
                this.Fire();
            }
            if (base.fixedAge >= this.duration && base.isAuthority)
            {
                outer.SetNextStateToMain();
            }
        }


        private void Fire()
        {
            this.hasFired = true;
            Util.PlaySound(soundString, base.gameObject);
            if (muzzleEffectPrefab)
            {
                EffectManager.SimpleMuzzleFlash(muzzleEffectPrefab, base.gameObject, "CannonR", true);
            }
            AddRecoil(-1f * recoilAmplitude, -1.5f * recoilAmplitude, -0.25f * recoilAmplitude, 0.25f * recoilAmplitude);
            base.characterBody.AddSpreadBloom(bloom);
            Ray aimRay = GetAimRay();


            if (base.isAuthority)
            {
                if (base.characterMotor && !isGrounded)
                {
                    base.characterMotor.ApplyForce((aimRay.direction * -1f) * selfKnockbackForce);
                }

                FireProjectileInfo fireProjectileInfo = default(FireProjectileInfo);
                fireProjectileInfo.projectilePrefab = projectilePrefab;
                fireProjectileInfo.position = aimRay.origin;
                fireProjectileInfo.rotation = Util.QuaternionSafeLookRotation(aimRay.direction);
                fireProjectileInfo.owner = base.gameObject;
                fireProjectileInfo.damage = damageStat * damageCoefficient;
                fireProjectileInfo.force = force;
                fireProjectileInfo.crit = RollCrit();
                DamageTypeCombo damageType = DamageType.Generic;
                damageType.damageSource = DamageSource.Special;
                fireProjectileInfo.damageTypeOverride = damageType;
                ProjectileManager.instance.FireProjectile(fireProjectileInfo);
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return (base.fixedAge >= this.duration * earlyExitTime) ? InterruptPriority.Any : InterruptPriority.Pain;
        }
    }
}
