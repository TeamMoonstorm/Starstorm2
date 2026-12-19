using R2API;
using RoR2;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MSU;
using System;
using System.Collections.Generic;
using UnityEngine;
using MSU.Config;

namespace SS2.Items
{
    public sealed class RelicOfTime : SS2Item
    {
        public override SS2AssetRequest AssetRequest => SS2Assets.LoadAssetAsync<ItemAssetCollection>("acRelicOfTime", SS2Bundle.Items);

        [RiskOfOptionsConfigureField(SS2Config.ID_ITEM, configDescOverride = "Damage over Time tick speed multiplier, per stack. (1 = 100%)")]
        [FormatToken("SS2_ITEM_RELICOFTIME_DESC", FormatTokenAttribute.OperationTypeEnum.MultiplyByN, 100, 0)]
        public static float tickRateBonus = 1f;

        [RiskOfOptionsConfigureField(SS2Config.ID_ITEM, configDescOverride = "Enemy movement speed boost, per stack.")]
        [FormatToken("SS2_ITEM_RELICOFTIME_DESC", FormatTokenAttribute.OperationTypeEnum.MultiplyByN, 100, 1)]
        public static float movementSpeedBonus = 0.3f;

        [RiskOfOptionsConfigureField(SS2Config.ID_ITEM, configDescOverride = "Enemy attack speed boost, per stack.")]
        public static float attackSpeedBonus = 0.3f;

        [RiskOfOptionsConfigureField(SS2Config.ID_ITEM, configDescOverride = "Enemy cooldown reduction, per stack.")]
        public static float cooldownBonus = 0.3f;

        private static GameObject buffEffect;
        public override void Initialize()
        {
            On.RoR2.DotController.AddDot_GameObject_float_HurtBox_DotIndex_float_ProcChainMask_Nullable1_Nullable1_Nullable1 += DotController_AddDot_GameObject_float_HurtBox_DotIndex_float_ProcChainMask_Nullable1_Nullable1_Nullable1; // O_O
            On.RoR2.DotController.OnDotStackRemovedServer += OnDotStackRemovedServer;
            On.RoR2.DotController.FixedUpdate += DotController_FixedUpdate;

            RecalculateStatsAPI.GetStatCoefficients += RecalculateStatsAPI_GetStatCoefficients;
            buffEffect = SS2Assets.LoadAsset<GameObject>("AcceleratedBuffEffect", SS2Bundle.Items);
        }

        private void RecalculateStatsAPI_GetStatCoefficients(CharacterBody sender, RecalculateStatsAPI.StatHookEventArgs args)
        {
            int buffCount = sender.GetBuffCount(SS2Content.Buffs.bdAcceleration);

            if (buffCount > 0)
            {
                args.moveSpeedMultAdd += movementSpeedBonus * buffCount;
                args.attackSpeedMultAdd += attackSpeedBonus * buffCount;
                args.allSkills.cooldownReductionMultAdd += cooldownBonus * buffCount;
            }
        }

        // OnDotStackAddedServer is too late to add the Acceleration buff. We need to change the DoT interval as soon as the DoT is applied, so the first tick is sped up correctly
        private void DotController_AddDot_GameObject_float_HurtBox_DotIndex_float_ProcChainMask_Nullable1_Nullable1_Nullable1(On.RoR2.DotController.orig_AddDot_GameObject_float_HurtBox_DotIndex_float_ProcChainMask_Nullable1_Nullable1_Nullable1 orig, DotController self, GameObject attackerObject, float duration, HurtBox hitHurtBox, DotController.DotIndex dotIndex, float damageMultiplier, ProcChainMask procChainMask, uint? maxStacksFromAttacker, float? totalDamage, DotController.DotIndex? preUpgradeDotIndex)
        {
            // add Acceleration buff if the attacker has item
            if (attackerObject && attackerObject.TryGetComponent(out CharacterBody attackerBody) && attackerBody.inventory)
            {
                int itemCount = attackerBody.inventory.GetItemCountEffective(SS2Content.Items.RelicOfTime);
                var stacksFromAttacker = self.victimObject.GetComponent<StacksFromAttacker>();
                if (!stacksFromAttacker) stacksFromAttacker = self.victimObject.AddComponent<StacksFromAttacker>();
                stacksFromAttacker.SetStacksFromAttacker(attackerObject, itemCount);
            }

            // modify dotdef interval so the first tick is faster
            float intervalMultiplier = 1f;
            if (self.victimObject && self.victimBody)
            {
                int buffCount = self.victimBody.GetBuffCount(SS2Content.Buffs.bdAcceleration);

                intervalMultiplier = 1f / (1 + (buffCount * tickRateBonus));
                DotController.GetDotDef(dotIndex).interval *= intervalMultiplier;
                
            }

            orig(self, attackerObject, duration, hitHurtBox, dotIndex, damageMultiplier, procChainMask, maxStacksFromAttacker, totalDamage, preUpgradeDotIndex);

            // undo interval modification
            if (intervalMultiplier != 1f)
            {
                DotController.GetDotDef(dotIndex).interval /= intervalMultiplier;
            }
        }


        // each stack of acceleration buff makes all dots from all attackers tick faster.
        // doing it per attacker and per dotIndex is mega mega obnoxious
        private void DotController_FixedUpdate(On.RoR2.DotController.orig_FixedUpdate orig, DotController self)
        {
            float intervalMultiplier = 1f;
            // modify dotDef interval. its used in several places in FixedUpdate so modifying it here and undoing it after is way easier than several ilhooks
            if (self.victimObject && self.victimBody)
            {
                int buffCount = self.victimBody.GetBuffCount(SS2Content.Buffs.bdAcceleration);
                intervalMultiplier = 1f / (1 + (buffCount * tickRateBonus));
                for (DotController.DotIndex dotIndex = 0; dotIndex < DotController.DotIndex.Count; dotIndex++)
                {
                    DotController.GetDotDef(dotIndex).interval *= intervalMultiplier;
                }
                
            }

            orig(self);

            // undo interval modification
            if (intervalMultiplier != 1f)
            {
                for (DotController.DotIndex dotIndex = 0; dotIndex < DotController.DotIndex.Count; dotIndex++)
                {
                    DotController.GetDotDef(dotIndex).interval /= intervalMultiplier;
                }
            }
        }

        private void OnDotStackRemovedServer(On.RoR2.DotController.orig_OnDotStackRemovedServer orig, DotController self, object dotStack)
        {
            orig(self, dotStack);

            if (!self.victimObject)
            {
                return;
            }

            // if there are no dots from the attacker left, remove all speed buffs from the victim
            DotController.DotStack stackToRemove = dotStack as DotController.DotStack;
            bool allDotsRemoved = true;
            if (stackToRemove != null && stackToRemove.attackerObject)
            {
                for (int i = 0; i < self.dotStackList.Count; i++)
                {
                    DotController.DotStack stack = self.dotStackList[i];
                    if (stack != stackToRemove && stack.attackerObject == stackToRemove.attackerObject)
                    {
                        allDotsRemoved = false;
                        break;
                    }
                }

                if (allDotsRemoved)
                {
                    var stacksFromAttacker = self.victimObject.GetComponent<StacksFromAttacker>();
                    if (stacksFromAttacker)
                    {
                        stacksFromAttacker.SetStacksFromAttacker(stackToRemove.attackerObject, 0);
                    }
                }
            }
        }

        public class StacksFromAttacker : MonoBehaviour
        {
            public Dictionary<GameObject, int> attackerToBuffStack;
            private CharacterBody body;

            public void SetStacksFromAttacker(GameObject attacker, int itemCount)
            {
                //apply acceleration buff
                int desiredBuffCountFromAttacker = itemCount;
                if (!attackerToBuffStack.TryGetValue(attacker, out int currentBuffCountFromAttacker))
                {
                    attackerToBuffStack.Add(attacker, itemCount);
                }

                int delta = desiredBuffCountFromAttacker - currentBuffCountFromAttacker;
                for (int i = 0; i < Mathf.Abs(delta); i++)
                {
                    if (delta > 0)
                    {
                        body.AddBuff(SS2Content.Buffs.bdAcceleration);
                    }
                    else
                    {
                        body.RemoveBuff(SS2Content.Buffs.bdAcceleration);
                    }
                }

                attackerToBuffStack[attacker] = itemCount;
            }
            private void Awake()
            {
                attackerToBuffStack = new Dictionary<GameObject, int>();
                body = GetComponent<CharacterBody>();
            }
        }

        public sealed class BuffBehavior : BaseBuffBehaviour
        {
            [BuffDefAssociation()]
            private static BuffDef GetBuffDef() => SS2Content.Buffs.bdAcceleration;

            private TemporaryVisualEffect instance;
            private void FixedUpdate()
            {
                characterBody.UpdateSingleTemporaryVisualEffect(ref instance, buffEffect, Mathf.Max(characterBody.radius, 1), characterBody.HasBuff(SS2Content.Buffs.bdAcceleration));
            }
            private void OnEnable()
            {
                characterBody.UpdateSingleTemporaryVisualEffect(ref instance, buffEffect, Mathf.Max(characterBody.radius, 1), characterBody.HasBuff(SS2Content.Buffs.bdAcceleration));
            }
            private void OnDisable()
            {
                characterBody.UpdateSingleTemporaryVisualEffect(ref instance, buffEffect, Mathf.Max(characterBody.radius, 1), characterBody.HasBuff(SS2Content.Buffs.bdAcceleration));
            }
        }
    }
}
