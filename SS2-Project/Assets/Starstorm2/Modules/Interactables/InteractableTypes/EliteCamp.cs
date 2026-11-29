using RoR2;
using RoR2.ContentManagement;
using R2API;
using System;
using UnityEngine;
using UnityEngine.Networking;
using RiskOfOptions.OptionConfigs;
using MSU.Config;
using MonoMod.Cil;
using Mono.Cecil.Cil;
using MSU;
using static MSU.BaseBuffBehaviour;
using System.Collections.Generic;

namespace SS2.Interactables
{
    public sealed class EliteCamp : SS2Interactable
    {
        public override SS2AssetRequest<InteractableAssetCollection> AssetRequest => SS2Assets.LoadAssetAsync<InteractableAssetCollection>("acEliteCamp", SS2Bundle.Interactables);

        public override bool IsAvailable(ContentPack contentPack)
        {
            return SS2Config.enableBeta;
        }

        public static Color fireColor = new Color(255f / 255f, 19f / 255f, 3f / 255f);
        public static Color iceColor = new Color(117f / 255f, 255f / 255f, 241f / 255f);
        public static Color lightningColor = new Color(72f / 255f, 72f / 255f, 255f / 255f);
        public static Color earthColor = new Color(50f / 255f, 255f / 255f, 50f / 255f);

        public static DamageColorIndex fireDamageColor;
        public static DamageColorIndex iceDamageColor;
        public static DamageColorIndex lightningDamageColor;
        public static DamageColorIndex earthDamageColor;

        public static GameObject firePowerupEffect;
        public static GameObject icePowerupEffect;
        public static GameObject lightningPowerupEffect;
        public static GameObject earthPowerupEffect;

        public static GameObject fireOrbEffect;
        public static GameObject iceOrbEffect;
        public static GameObject lightningOrbEffect;
        public static GameObject earthOrbEffect;

        private static R2API.ModdedProcType EliteOrb;
        public override void Initialize()
        {
            GlobalEventManager.onServerDamageDealt += OnServerDamageDealt;
            RecalculateStatsAPI.GetStatCoefficients += GetStatCoefficients;

            fireDamageColor = R2API.ColorsAPI.RegisterDamageColor(fireColor);
            iceDamageColor = R2API.ColorsAPI.RegisterDamageColor(iceColor);
            lightningDamageColor = R2API.ColorsAPI.RegisterDamageColor(lightningColor);
            earthDamageColor = R2API.ColorsAPI.RegisterDamageColor(earthColor);

            firePowerupEffect = SS2Assets.LoadAsset<GameObject>("FirePowerupEffect", SS2Bundle.Interactables);
            icePowerupEffect = SS2Assets.LoadAsset<GameObject>("IcePowerupEffect", SS2Bundle.Interactables);
            lightningPowerupEffect = SS2Assets.LoadAsset<GameObject>("LightningPowerupEffect", SS2Bundle.Interactables);
            earthPowerupEffect = SS2Assets.LoadAsset<GameObject>("EarthPowerupEffect", SS2Bundle.Interactables);

            fireOrbEffect = SS2Assets.LoadAsset<GameObject>("FireOrbEffect", SS2Bundle.Interactables);
            iceOrbEffect = SS2Assets.LoadAsset<GameObject>("IceOrbEffect", SS2Bundle.Interactables);
            lightningOrbEffect = SS2Assets.LoadAsset<GameObject>("LightningOrbEffect", SS2Bundle.Interactables);
            earthOrbEffect = SS2Assets.LoadAsset<GameObject>("EarthOrbEffect", SS2Bundle.Interactables);

            EliteOrb = ProcTypeAPI.ReserveProcType();
        }


        



        #region Powerup Buff

        private static float missileChance = 25f;
        private static float missileDamageCoefficient = 2.0f;
        private static float missileProcCoefficient = 0.0f;
        private static float powerupMovespeed = 0.3f;
        private void GetStatCoefficients(CharacterBody sender, RecalculateStatsAPI.StatHookEventArgs args)
        {
            bool hasPowerup = sender.HasBuff(SS2Content.Buffs.bdPowerupFire) ||
                            sender.HasBuff(SS2Content.Buffs.bdPowerupIce) ||
                            sender.HasBuff(SS2Content.Buffs.bdPowerupLightning) ||
                            sender.HasBuff(SS2Content.Buffs.bdPowerupEarth);
            if (hasPowerup)
            {
                args.moveSpeedMultAdd += powerupMovespeed;
            }
        }
        private void OnServerDamageDealt(DamageReport damageReport)
        {
            var damageInfo = damageReport.damageInfo;
            var attackerBody = damageReport.attackerBody;
            var victimBody = damageReport.victimBody;

            
            if (attackerBody && victimBody)
            {
                bool RollMissile(BuffDef buffDef)
                {
                    return attackerBody.HasBuff(buffDef) && !damageInfo.procChainMask.HasModdedProc(EliteOrb) && Util.CheckRoll(missileChance * damageInfo.procCoefficient, damageReport.attackerMaster);
                }
                void FireMissile(BuffDef buffDef, GameObject orbEffectPrefab, Vector3 origin, DamageColorIndex damageColorIndex)
                {
                    float damageValue = damageInfo.damage * missileDamageCoefficient;

                    ElitePowerupOrb orb = new ElitePowerupOrb();
                    orb.effectPrefab = orbEffectPrefab;
                    orb.damageColorIndex = damageColorIndex;
                    orb.origin = origin;

                    orb.damageValue = damageValue;
                    orb.isCrit = damageInfo.crit;
                    orb.teamIndex = damageReport.attackerTeamIndex;
                    orb.attacker = damageInfo.attacker;
                    orb.procChainMask = damageInfo.procChainMask;
                    orb.procChainMask.AddModdedProc(EliteOrb);
                    orb.procCoefficient = missileProcCoefficient;

                    var target = victimBody.mainHurtBox;
                    if (target)
                    {
                        orb.target = target;
                        RoR2.Orbs.OrbManager.instance.AddOrb(orb);

                        //attackerBody.RemoveBuff(buffDef);
                    }
                }

                if (RollMissile(SS2Content.Buffs.bdPowerupFire))
                {
                    Vector3 origin = attackerBody.GetComponent<FirePowerup>()?.ConsumeBall()?.position ?? attackerBody.aimOrigin; // using buff behaviors for this is lazy but whatever
                    FireMissile(SS2Content.Buffs.bdPowerupFire, fireOrbEffect, origin, fireDamageColor);
                }
                if (RollMissile(SS2Content.Buffs.bdPowerupIce))
                {
                    Vector3 origin = attackerBody.GetComponent<IcePowerup>()?.ConsumeBall()?.position ?? attackerBody.aimOrigin;
                    FireMissile(SS2Content.Buffs.bdPowerupIce, iceOrbEffect, origin, iceDamageColor);
                }
                if (RollMissile(SS2Content.Buffs.bdPowerupLightning))
                {
                    Vector3 origin = attackerBody.GetComponent<LightningPowerup>()?.ConsumeBall()?.position ?? attackerBody.aimOrigin;
                    FireMissile(SS2Content.Buffs.bdPowerupLightning, lightningOrbEffect, origin, lightningDamageColor);
                }
                if (RollMissile(SS2Content.Buffs.bdPowerupEarth))
                {
                    Vector3 origin = attackerBody.GetComponent<EarthPowerup>()?.ConsumeBall()?.position ?? attackerBody.aimOrigin;
                    FireMissile(SS2Content.Buffs.bdPowerupEarth, earthOrbEffect, origin, earthDamageColor);
                }
            }
        }

        public class ElitePowerupOrb : RoR2.Orbs.GenericDamageOrb
        {
            public GameObject effectPrefab;
            private static float _speed = 75f;
            public override void Begin()
            {
                speed = _speed;
                base.Begin();
            }
            public override GameObject GetOrbEffect()
            {
                return effectPrefab;
            }
        }

        #endregion

        #region Powerup VFX
        public class PowerupEffectBehavior : BaseBuffBehaviour
        {
            public virtual BuffDef buffDef => null;
            public virtual GameObject effectPrefab => null;

            private GameObject effectInstance;
            private List<Transform> balls = new List<Transform>();
            private GameObject ball;
            private int ballCount = 5;
            private void OnEnable()
            {
                if (effectPrefab)
                {
                    effectInstance = GameObject.Instantiate(effectPrefab, characterBody.coreTransform.position, Quaternion.identity);
                    ball = effectInstance.transform.Find("BallPrefab")?.gameObject;
                }
                
                effectInstance.transform.localScale = Vector3.one * Mathf.Max(1, characterBody.radius);

                SetNewBallCount(ballCount);
            }

            public Transform ConsumeBall()
            {
                if (balls.Count > 0)
                {
                    Transform ball = balls[UnityEngine.Random.Range(0, balls.Count - 1)];
                    return ball;
                }

                return null;
            }
            private void OnDisable()
            {
                Destroy(effectInstance);
                balls = new List<Transform>();
                ballCount = 0;
            }
            private void FixedUpdate()
            {
                if (!base.characterBody.healthComponent.alive)
                    Destroy(this.effectInstance);
            }

            private void Update()
            {
                if (effectInstance)
                {
                    Vector3 a = characterBody.corePosition;
                    effectInstance.transform.position = a;
                }
            }

            private void SetNewBallCount(int stack)
            {
                //float rotation = 360f / stack; // evenly spaced balls always
                float rotation = 360f / stack; // balls leave a gap when disappearing

                for (int i = balls.Count; i < stack; i++) // if stack > balls
                {
                    if (effectInstance)
                    {
                        balls.Add(GameObject.Instantiate(ball, effectInstance.transform).transform);
                    }
                }

                for (int i = balls.Count - 1; i > stack; i--) // if balls > stack
                {
                    if (balls[i] != null)
                    {
                        GameObject.Destroy(balls[i].gameObject);
                        balls.RemoveAt(i);
                    }
                }

                for (int i = 0; i < balls.Count; i++)
                {
                    if (balls[i] != null)
                    {
                        balls[i].rotation = Quaternion.Euler(0, rotation * i, 0);
                    }
                }
            }
        }

        public class FirePowerup : PowerupEffectBehavior
        {
            [BuffDefAssociation]
            private static BuffDef GetBuffDef() => SS2Content.Buffs.bdPowerupFire;
            public override GameObject effectPrefab => firePowerupEffect;
            public override BuffDef buffDef => SS2Content.Buffs.bdPowerupFire;
        }
        public class IcePowerup : PowerupEffectBehavior
        {
            [BuffDefAssociation]
            private static BuffDef GetBuffDef() => SS2Content.Buffs.bdPowerupIce;
            public override GameObject effectPrefab => icePowerupEffect;
            public override BuffDef buffDef => SS2Content.Buffs.bdPowerupIce;
        }
        public class LightningPowerup : PowerupEffectBehavior
        {
            [BuffDefAssociation]
            private static BuffDef GetBuffDef() => SS2Content.Buffs.bdPowerupLightning;
            public override GameObject effectPrefab => lightningPowerupEffect;
            public override BuffDef buffDef => SS2Content.Buffs.bdPowerupLightning;
        }
        public class EarthPowerup : PowerupEffectBehavior
        {
            [BuffDefAssociation]
            private static BuffDef GetBuffDef() => SS2Content.Buffs.bdPowerupEarth;
            public override GameObject effectPrefab => earthPowerupEffect;
            public override BuffDef buffDef => SS2Content.Buffs.bdPowerupEarth;
        }
        #endregion

        
    }
}
