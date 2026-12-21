using System;
using UnityEngine;
using RoR2;
using RoR2.Projectile;
using SS2;
using SS2.Modules;

namespace EntityStates.Chirr
{
    public class SpitBomb : BaseSkillState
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
		public string muzzleName;
		public static float bloom = 1f;
		public static float recoilAmplitude = 1f;
		public static float fireTime = 0.5f;
		public static float baseDuration = 0.5f;
		public static float damageCoefficient = 2f;
		public static float force = 100f;

		public static float selfAwayForce = 11f;
		public static float selfUpForce = 11f;
		private bool hasFired;
		public float duration;

		[NonSerialized]
		private static bool additivetest = true;
		[NonSerialized]
		private static bool fullbodytest = true;
		public override void OnEnter()
		{
			base.OnEnter();
			this.duration = baseDuration / attackSpeedStat;
			StartAimMode();
			string layerName = fullbodytest ? "FullBody, " : "Gesture, ";
			layerName += additivetest ? "Additive" : "Override";
			base.PlayAnimation(layerName, "FireSecondary", "Secondary.playbackRate", this.duration);
		}

		public override void FixedUpdate()
		{
			base.FixedUpdate();
			if (!this.hasFired && base.fixedAge >= this.duration * fireTime)
			{
				this.hasFired = true;

				this.Fire();
			}

			if (base.fixedAge >= this.duration && base.isAuthority)
			{
				outer.SetNextStateToMain();
			}
		}

		private void Fire()
		{
			Util.PlaySound("ChirrFireSpitBomb", base.gameObject);
			EffectManager.SimpleMuzzleFlash(muzzleEffectPrefab, base.gameObject, this.muzzleName, false);
			AddRecoil(-1f * recoilAmplitude, -1.5f * recoilAmplitude, -0.25f * recoilAmplitude, 0.25f * recoilAmplitude);
			base.characterBody.AddSpreadBloom(bloom);

			Ray aimRay = GetAimRay();
			Vector3 direction = aimRay.direction;
			if (base.isAuthority)
			{
				Vector3 awayForce = -1f * direction * selfAwayForce;
				awayForce += Vector3.up * selfUpForce;
				if(base.characterMotor && !base.isGrounded)
                {
					// the skilldef has cancel sprint=false, this apparently is stopping sprint anyways
					float upVelocity = Mathf.Max(base.characterMotor.velocity.y, awayForce.y);
					base.characterMotor.velocity = new Vector3(characterMotor.velocity.x + awayForce.x, upVelocity, characterMotor.velocity.z + awayForce.z);
					if(EntityStateMachine.FindByCustomName(base.gameObject, "Wings")?.state.GetType() != typeof(Idle)) // jank to keep sprinting while hovering
                    {
						base.characterBody.isSprinting = true;
                    }
				}
					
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

				FireProjectileInfo fireProjectileInfo = default(FireProjectileInfo);
				fireProjectileInfo.projectilePrefab = projectilePrefabSkinned;
				fireProjectileInfo.position = aimRay.origin;
				fireProjectileInfo.rotation = Util.QuaternionSafeLookRotation(direction);
				fireProjectileInfo.owner = base.gameObject;
				fireProjectileInfo.damage = damageStat * damageCoefficient;
				fireProjectileInfo.force = force;
				fireProjectileInfo.crit = RollCrit();
				DamageTypeCombo damageType = DamageType.SlowOnHit;
				damageType.damageSource = DamageSource.Secondary;
				fireProjectileInfo.damageTypeOverride = damageType;
				ProjectileManager.instance.FireProjectile(fireProjectileInfo);
			}
		}

		public override InterruptPriority GetMinimumInterruptPriority()
		{
			return InterruptPriority.PrioritySkill;
		}
	}
}
