using MSU;
using R2API;
using RoR2;
using RoR2.ContentManagement;
using RoR2.Projectile;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using SS2.Components;
using System;
namespace SS2.Equipments
{
    public class AffixPurple : SS2EliteEquipment
    {
        public override SS2AssetRequest<EliteAssetCollection> AssetRequest => SS2Assets.LoadAssetAsync<EliteAssetCollection>("acAffixPurple", SS2Bundle.Equipments);
        public static DotController.DotIndex poisonDotIndex;
        public static DamageAPI.ModdedDamageType poison;
        private static GameObject poisonEffect;
        private static GameObject explosionEffect;
        private static GameObject attachmentPrefab;
        // TODO: Make configurable
        private static float onHitRadius = 1.8f;
        private static float onHitDamageCoefficient = 0.2f;
        private static float poisonDamageCoefficient = 0.15f;
        private static float poisonDuration = 3f;

        public override void Initialize()
        {
            attachmentPrefab = SS2Assets.LoadAsset<GameObject>("AffixPurpleAttachment", SS2Bundle.Equipments);
            explosionEffect = SS2Assets.LoadAsset<GameObject>("PoisonPurpleExplosionEffect", SS2Bundle.Equipments);
            poisonEffect = SS2Assets.LoadAsset<GameObject>("PoisonPurpleEffect", SS2Bundle.Equipments);
            var dot = SS2Assets.LoadAsset<GameObject>("PoisonBombDotZone", SS2Bundle.Equipments);
            
            // damage coefficient is 1 per second so we can multiply it when applying
            poisonDotIndex = DotAPI.RegisterDotDef(0.25f, 0.25f, DamageColorIndex.Void, AssetCollection.FindAsset<BuffDef>("bdPurplePoison"));
            poison = DamageAPI.ReserveDamageType();

            dot.GetComponent<ProjectileExpandingDotZone>().moddedDamageType = poison;
            IL.RoR2.DotController.EvaluateDotStacksForType += EvaluateDotStacksForType;
            On.RoR2.GlobalEventManager.OnHitAllProcess += OnHitAllProcess;
            GlobalEventManager.onServerDamageDealt += OnServerDamageDealt;
            On.RoR2.CharacterBody.AddOrRemoveEliteItemBehavior += CharacterBody_AddOrRemoveEliteItemBehavior;
        }

        private void CharacterBody_AddOrRemoveEliteItemBehavior(On.RoR2.CharacterBody.orig_AddOrRemoveEliteItemBehavior orig, CharacterBody self, BuffDef buffDef, bool add)
        {
            orig(self, buffDef, add);
            if (buffDef == SS2Content.Buffs.bdElitePurple)
            {
                self.AddItemBehavior<AffixPurpleBehavior>(add ? 1 : 0);
            }
        }

        public override bool IsAvailable(ContentPack contentPack) => SS2Config.enableBeta;
        public override bool Execute(EquipmentSlot slot)
        {
            return false;
        }
        public override void OnEquipmentLost(CharacterBody body)
        {
        }
        public override void OnEquipmentObtained(CharacterBody body)
        {
        }

        public class AffixPurpleBehavior : CharacterBody.ItemBehavior
        {
            private void Update()
            {
                if (!NetworkServer.active)
                {
                    return;
                }
                bool shouldAttach = stack > 0 && body && body.healthComponent && body.healthComponent.alive;
                if (attachmentInstance != shouldAttach)
                {
                    if (shouldAttach)
                    {
                        attachmentInstance = UnityEngine.Object.Instantiate<GameObject>(attachmentPrefab);
                        attachmentInstance.GetComponent<NetworkedBodyAttachment>().AttachToGameObjectAndSpawn(body.gameObject, null);
                        return;
                    }
                    UnityEngine.Object.Destroy(attachmentInstance);
                    attachmentInstance = null;
                }
            }

            private void OnDisable()
            {
                if (attachmentInstance)
                {
                    UnityEngine.Object.Destroy(attachmentInstance);
                }
            }

            private GameObject attachmentInstance;
        }

        #region Hooks
        // aoe on hit
        private void OnHitAllProcess(On.RoR2.GlobalEventManager.orig_OnHitAllProcess orig, GlobalEventManager self, DamageInfo damageInfo, GameObject hitObject)
        {
            orig(self, damageInfo, hitObject);
            if (damageInfo.procCoefficient > 0 && damageInfo.attacker && damageInfo.attacker.TryGetComponent(out CharacterBody body) && body.HasBuff(SS2Content.Buffs.bdElitePurple))
            {
                float radius = onHitRadius;// * damageInfo.procCoefficient;
                EffectManager.SpawnEffect(explosionEffect, new EffectData
                {
                    origin = damageInfo.position,
                    scale = radius,
                    rotation = Util.QuaternionSafeLookRotation(damageInfo.force)
                }, true);
                BlastAttack blastAttack = new BlastAttack();
                blastAttack.position = damageInfo.position;
                blastAttack.baseDamage = damageInfo.damage * onHitDamageCoefficient;
                blastAttack.baseForce = 0f;
                blastAttack.radius = radius;
                blastAttack.attacker = damageInfo.attacker;
                blastAttack.inflictor = null;
                blastAttack.teamIndex = TeamComponent.GetObjectTeam(blastAttack.attacker);
                blastAttack.crit = damageInfo.crit;
                blastAttack.procChainMask = damageInfo.procChainMask;
                blastAttack.procCoefficient = 0f;
                blastAttack.damageColorIndex = DamageColorIndex.Void;
                blastAttack.falloffModel = BlastAttack.FalloffModel.None;
                blastAttack.damageType = DamageType.Generic;
                blastAttack.AddModdedDamageType(poison);
                blastAttack.Fire();
            }
        }
        // apply poison from damageType
        private void OnServerDamageDealt(DamageReport report)
        {
            var victimBody = report.victimBody;
            var damageInfo = report.damageInfo;

            // Paranoid sanity checks
            if (victimBody == null) return;

            if (damageInfo.HasModdedDamageType(poison))// && damageInfo.attacker && damageInfo.attacker.TryGetComponent<CharacterBody>(out var body)) && body.HasBuff(SS2Content.Buffs.bdElitePurple))
            {
                InflictDotInfo inflictDotInfo = new InflictDotInfo
                {
                    attackerObject = damageInfo.attacker,
                    victimObject = victimBody.gameObject,
                    damageMultiplier = poisonDamageCoefficient,
                    duration = poisonDuration,
                    dotIndex = poisonDotIndex, // This line was reported as a problem child in Issue: # 921, but unsure why
                };
                DotController.InflictDot(ref inflictDotInfo);
                DotController dotController = DotController.FindDotController(victimBody.gameObject);
                if (!dotController) return;
                int j = 0;
                List<DotController.DotStack> dotStackList = dotController.dotStackList;
                while (j < dotStackList.Count)
                {
                    if (dotStackList[j].dotIndex == poisonDotIndex)
                    {
                        dotStackList[j].timer = Mathf.Max(dotStackList[j].timer, dotStackList[j].totalDuration);
                    }
                    j++;
                }
            }
        }
        // multiply poison dot damage by victim health fraction
        private void EvaluateDotStacksForType(MonoMod.Cil.ILContext il)
        {
            ILCursor c = new ILCursor(il);

            // Locate the following line and modify the damage
            // damageInfo.damage = list[i].totalDamage
            // We allow for gaps between the ldfld (totalDamage) and stfld (damageInfo)
            // in case someone has injected their own instructions. Exactly like we're doing!
            bool b = c.TryGotoNext(
                x => x.MatchLdfld<DotController.PendingDamage>(nameof(DotController.PendingDamage.totalDamage))
            ) && c.TryGotoNext(
                x => x.MatchStfld<DamageInfo>(nameof(DamageInfo.damage))
            );
            if (b)
            {
                c.Emit(OpCodes.Ldarg_0); // dotcontroller
                c.Emit(OpCodes.Ldarg_1); // dotindex
                c.EmitDelegate<Func<float, DotController, DotController.DotIndex, float>>((dmg, dc, dot) =>
                {
                    if (dot == poisonDotIndex)
                    {
                        float remap = Util.Remap(dc.victimHealthComponent.health / dc.victimHealthComponent.fullHealth, 0, 1, .05f, 1); // min 5% of og damage
                        dmg *= remap;
                        if (dmg < 1) dmg = 1;
                    }
                    return dmg;
                });
            }
            else
            {
                SS2Log.Fatal("AffixPurple.EvaluateDotStacksForType: ILHook failed.");
            }
        }
        #endregion

        // basically temporaryvisualeffect
        public class PurplePoisonDebuff : BaseBuffBehaviour
        {
            [BuffDefAssociation]
            private static BuffDef GetBuffDef() => SS2Content.Buffs.bdPurplePoison;

            private GameObject effectInstace;
            private ParticleSystem ps;
            private void OnEnable()
            {
                if (!effectInstace)
                    effectInstace = GameObject.Instantiate(poisonEffect);
                ps = effectInstace.GetComponent<ParticleSystem>();
                ps.Play(true);
            }

            private void OnDisable()
            {
                ps.Stop(true);
            }

            private void OnDestroy()
            {
                if (effectInstace) Destroy(effectInstace);
            }
        }
    }
}
