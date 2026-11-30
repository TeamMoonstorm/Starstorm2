using MSU;
using RoR2;
using RoR2.ContentManagement;
using R2API;
using System.Collections;
using MSU.Config;
using RiskOfOptions;
using Stage = R2API.DirectorAPI.Stage;
using System.Collections.Generic;
using UnityEngine;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using System;

namespace SS2
{
    public class Storm// : SS2Event
    {
        public static ConfiguredBool ReworkedStorm = SS2Config.ConfigFactory.MakeConfiguredBool(false, b =>
        {
            b.section = "0.7";
            b.key = "Enable Storm Rework";
            b.description = "Enables Starstorm 2's unfinished Storm rework, which will be shipped fully with version 0.7.0.";
            b.configFile = SS2Config.ConfigBeta;
        }).DoConfigure();

        public static ConfiguredFloat EffectIntensity = SS2Config.ConfigFactory.MakeConfiguredFloat(100, b =>
        {
            b.section = "Storms";
            b.key = "Storm Effect Intensity";
            b.description = "Changes the visual intensity of storms, from 0-100.";
            b.configFile = SS2Config.ConfigEvent;
        }).DoConfigure();

        public static List<Stage> brightStages = new List<Stage> { Stage.RallypointDelta, Stage.SiphonedForest }; // should probs just check for blizzard
        private static Material shieldOverlayMaterial;
        public static IEnumerator Init()
        {
            R2API.RecalculateStatsAPI.GetStatCoefficients += AddStormBuff;
            On.RoR2.CharacterModel.UpdateOverlays += CharacterModel_UpdateOverlays;

            shieldOverlayMaterial = SS2Assets.LoadAsset<Material>("matEnergyShieldStorm", SS2Bundle.Events);
            BuffOverlays.AddBuffOverlay(SS2Assets.LoadAsset<BuffDef>("BuffStorm", SS2Bundle.Events), shieldOverlayMaterial);
            ContentUtil.AddContentFromAssetCollection(SS2Content.SS2ContentPack, SS2Assets.LoadAsset<ExtendedAssetCollection>("acStorm", SS2Bundle.Events));
            yield break;
        }

        // skip adding the standard shield overlay if the body has BuffStorm
        private static void CharacterModel_UpdateOverlays(On.RoR2.CharacterModel.orig_UpdateOverlays orig, CharacterModel self)
        {
            float realActualRealShield = 0f;
            if (self.body)
            {
                realActualRealShield = self.body.healthComponent.shield;

                if (self.body.HasBuff(SS2Content.Buffs.BuffStorm)) 
                {
                    self.body.healthComponent.shield = 0f;// jank as fuck but this makes the method skip the base shield overlay. 
                    // cant add the overlay here because overlays get reset at the start of UpdateOverlays
                }

            }
            orig(self);
            if (self.body)
            {
                self.body.healthComponent.shield = realActualRealShield;
            }
        }

        private static void AddStormBuff(CharacterBody sender, RecalculateStatsAPI.StatHookEventArgs args)
        {
            int stack = sender.GetBuffCount(SS2Content.Buffs.BuffStorm);
            if (stack > 0)
            {
                if (ReworkedStorm.value)
                {
                    float shieldPercent = 8f + 3f * (stack - 1);
                    args.baseShieldAdd += sender.maxHealth * shieldPercent * 0.01f; // maybe shields are interesting but theres too much happening during storms
                    //args.damageMultAdd += 0.1f * stack; // i dont like damage
                    args.attackSpeedMultAdd += 0.08f * (stack - 1);
                    args.moveSpeedMultAdd += 0.1f * stack;
                    args.cooldownMultAdd += 0.1f * stack;
                }
                else
                {
                    args.armorAdd += 20f;
                    //args.critAdd += 20f;
                    args.damageMultAdd += 0.2f;
                    args.attackSpeedMultAdd += 0.5f;
                    args.moveSpeedMultAdd += 0.5f;
                    args.cooldownMultAdd += 0.2f;
                }
            }

        }
    }
}