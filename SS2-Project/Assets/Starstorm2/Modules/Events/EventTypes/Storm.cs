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
            ContentUtil.AddContentFromAssetCollection(SS2Content.SS2ContentPack, SS2Assets.LoadAsset<ExtendedAssetCollection>("acStorm", SS2Bundle.Events));
            yield break;
        }

        // replace base shield material with new storm shield
        private static void CharacterModel_UpdateOverlays(On.RoR2.CharacterModel.orig_UpdateOverlays orig, CharacterModel self)
        {
            void AddOverlay(Material overlayMaterial, bool condition)
            {
                if (self.activeOverlayCount < CharacterModel.maxOverlays && condition)
                {
                    self.currentOverlays[self.activeOverlayCount++] = overlayMaterial;
                }
            }

            float realActualRealShield = 0f;
            if (self.body)
            {
                realActualRealShield = self.body.healthComponent.shield;

                if (self.body.HasBuff(SS2Content.Buffs.BuffStorm)) 
                {
                    AddOverlay(shieldOverlayMaterial, self.body.healthComponent.shield > 0f);
                    self.body.healthComponent.shield = 0f;// jank as fuck but this makes the method skip the base shield overlay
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
                    float shieldFraction = 0.01f * 5f + 2.5f * (stack - 1);
                    args.baseShieldAdd += sender.maxHealth * shieldFraction;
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