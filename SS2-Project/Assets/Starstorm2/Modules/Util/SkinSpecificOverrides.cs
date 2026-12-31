using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using MonoMod.RuntimeDetour;
using MSU;
using R2API.AddressReferencedAssets;
using UnityEngine;
using RoR2;
using UnityEngine.AddressableAssets;
using RoR2.Projectile;
using RuneFoxMods.DynamicSkins;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace SS2.Modules
{
    // note for future starstormers .,., a lot of these effects can be done through r2api skinvfx but they appear to be broken atm so uhhh .,,.,. :soybrokenheart: ,.,
    public static class SkinSpecificOverrides
    {
        public static Dictionary<SkinDef, SkinAssetCollection> skinReplacements = new();

        public static void AddSkinReplacement(SkinAssetCollection skin)
        {
            SS2Log.Debug($"adding {skin.skinDef} tp dict`");
            skinReplacements.TryAdd(skin.skinDef, skin);
        }

        public static GameObject GetSkinnedObject(GameObject bodyObject, GameObject baseObject)
        {
            SkinDef skinDef = SkinCatalog.FindCurrentSkinDefForBodyInstance(bodyObject);
            SS2Log.Debug($"attempting to get skinned object for {baseObject} on {bodyObject} with skindef {skinDef.nameToken}");

            if (!skinDef || !skinReplacements.TryGetValue(skinDef, out SkinAssetCollection skin))
                return baseObject;
            
            SS2Log.Debug($"got skinasset collection {skin.colorName}");

            foreach (var asset in skin.skinReplacements)
            {
                SS2Log.Debug($"base {asset.baseObject.Asset} replace {asset.skinObject.Asset}");
            }

            if (skin.objectReplacementsDict.TryGetValue(baseObject, out var skinnedObject))
                return skinnedObject.Asset ? 
                    skinnedObject.Asset : 
                    skinnedObject.AsyncOperationHandle.WaitForCompletion();

            return baseObject;
        }
        
        public static GameObject GetSkinnedObject(GameObject bodyObject, string guid)
        {
            SkinDef skinDef = SkinCatalog.FindCurrentSkinDefForBodyInstance(bodyObject);

            if (!skinDef || !skinReplacements.TryGetValue(skinDef, out SkinAssetCollection skin))
                return Addressables.LoadAssetAsync<GameObject>(guid).WaitForCompletion();

            if (skin.vanillaReplacementsDict.TryGetValue(guid, out var skinnedObject))
                return skinnedObject.Asset ? 
                    skinnedObject.Asset : 
                    skinnedObject.AsyncOperationHandle.WaitForCompletion();

            return Addressables.LoadAssetAsync<GameObject>(guid).WaitForCompletion();
        }
        
        //nemmando. ,.
        private static GameObject FMJRampingGhostRed;
        private static GameObject omniExplosionVFXFMJRed;
        private static GameObject tracerNemCommandoShotgunRed; 
        private static GameObject muzzleflashNemCommandoRed; 
        private static GameObject hitsparkNemCommandoRed; 
        
        //specialistt. ,.
        private static GameObject FMJRampingGhostSpecialist;
        private static GameObject omniExplosionVFXFMJSpecialist;
        private static GameObject tracerCommandoShotgunSpecialist; 
        private static GameObject muzzleflashCommandoSpecialist; 
        private static GameObject hitsparkCommandoSpecialist; 

        //mult .,,.
        private static GameObject toolbotLunarSpear;
        private static GameObject lunarWispMinigunTracer;
        private static Material matLunarGolem;
        
        //chirr,.,.
        private static int isopodLocalSkinIndex = -1;
        
        private static DynamicSkinManager _DynamicSkinManager = new();
        
        private static Modification BeeChirrSkinAntennaRootModification;
        private static Modification BeeChirrSkinParticleBodyModification;
        private static Modification OrcidChirrAntennaRootOrchidModification;
        private static Modification ChirrDemonParticleTorsoLowerModification;
        private static Modification ChirrDemonParticleTorsoUpperModification;
        private static Modification ChirrDemonParticleWingLModification;
        private static Modification ChirrDemonParticleWingRModification;
        private static Modification ChirrAngelParticleHeadAngelModification;
        
        [SystemInitializer]
        public static void Initialize()
        {
            //Generic Hooks
            CharacterBody.onBodyStartGlobal += BodyStartGlobal;
            
            //commando ,.
            On.EntityStates.Commando.CommandoWeapon.FireShotgunBlast.OnEnter += FireShotgunBlastOnModifyBulletAttack;
            On.EntityStates.Commando.CommandoWeapon.FireFMJ.ModifyProjectileInfo += FireFMJOnEnter;

            //MUL-T specific
            On.EntityStates.Toolbot.BaseNailgunState.FireBullet += BaseNailgunState_FireBullet;
            On.EntityStates.Toolbot.FireSpear.FireBullet += FireSpear_FireBullet;
            On.EntityStates.Toolbot.ToolbotDualWield.OnEnter += ToolbotDualWield_OnEnter;
            On.EntityStates.Toolbot.ToolbotDash.OnEnter += ToolbotDash_OnEnter;
            //On.EntityStates.Toolbot.ToolbotDash.OnExit += ToolbotDash_OnExit;

            On.RoR2.SkinDef.ApplyAsync += _DynamicSkinManager.SkinDefApply;
            InitializeModifications();
        }
        
        private static void InitializeModifications()
        {
            AssetBundle chirrBundle = SS2Assets.GetAssetBundle(SS2Bundle.Chirr);
            
            BeeChirrSkinAntennaRootModification = new Modification("AntennaRootBee.prefab", "Head", "ChirrBody", "SS2_SKIN_CHIRR_BEE", 10, true, chirrBundle);
            OrcidChirrAntennaRootOrchidModification = new Modification("AntennaRootOrchid.prefab", "Head", "ChirrBody", "SS2_SKIN_CHIRR_ORCHID", 10, true, chirrBundle);
			BeeChirrSkinParticleBodyModification = new Modification("ParticleBody.prefab", "Head", "ChirrBody", "SS2_SKIN_CHIRR_BEE", -1, false, chirrBundle);
			ChirrDemonParticleTorsoLowerModification = new Modification("ParticleTorsoLower.prefab", "Torso.1", "ChirrBody", "SS2_SKIN_CHIRR_DEMON", -1, false, chirrBundle);
			ChirrDemonParticleTorsoUpperModification = new Modification("ParticleTorsoUpper.prefab", "Torso.2", "ChirrBody", "SS2_SKIN_CHIRR_DEMON", -2, false, chirrBundle);
			ChirrDemonParticleWingLModification = new Modification("ParticleWingL.prefab", "Wing.1.l", "ChirrBody", "SS2_SKIN_CHIRR_DEMON", -3, false, chirrBundle);
			ChirrDemonParticleWingRModification = new Modification("ParticleWingR.prefab", "Wing.1.r", "ChirrBody", "SS2_SKIN_CHIRR_DEMON", -4, false, chirrBundle);
			ChirrAngelParticleHeadAngelModification = new Modification("ParticleHeadAngel.prefab", "Head", "ChirrBody", "SS2_SKIN_CHIRR_ANGEL", -1, false, chirrBundle);
           
            //InitializeDynamicBones
            BeeChirrSkinAntennaRootModification.dynamicBoneData = new DynamicBoneData("AntennaRootBee", 0.1f, null, 0.02f, null, 0.35f, null, 0f, null, 0f, null, 0f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new List<DynamicBoneColliderData>(), new List<string>(), DynamicBone.FreezeAxis.None);
			BeeChirrSkinParticleBodyModification.dynamicBoneData = new DynamicBoneData("ParticleRoot", 0.1f, null, 0.1f, null, 0.1f, null, 0f, null, 0f, null, 0f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new List<DynamicBoneColliderData>(), new List<string>(), DynamicBone.FreezeAxis.None);
			OrcidChirrAntennaRootOrchidModification.dynamicBoneData = new DynamicBoneData("AntennaRootOrchid", 0.569f, null, 0.4f, null, 0.1f, null, 0f, null, 0f, null, 0f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new List<DynamicBoneColliderData>(), new List<string>(), DynamicBone.FreezeAxis.None);
			ChirrDemonParticleTorsoLowerModification.dynamicBoneData = new DynamicBoneData("ParticleRootAAAA", 0f, null, 0f, null, 1f, null, 0f, null, 0f, null, 0f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new List<DynamicBoneColliderData>(), new List<string>(), DynamicBone.FreezeAxis.None);
			ChirrDemonParticleTorsoUpperModification.dynamicBoneData = new DynamicBoneData("ParticleRootAAA", 0f, null, 0f, null, 1f, null, 0f, null, 0f, null, 0f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new List<DynamicBoneColliderData>(), new List<string>(), DynamicBone.FreezeAxis.None);
			ChirrDemonParticleWingLModification.dynamicBoneData = new DynamicBoneData("ParticleRootA", 0f, null, 0f, null, 1f, null, 0f, null, 0f, null, 0f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new List<DynamicBoneColliderData>(), new List<string>(), DynamicBone.FreezeAxis.None);
			ChirrDemonParticleWingRModification.dynamicBoneData = new DynamicBoneData("ParticleRootAA", 0f, null, 0f, null, 1f, null, 0f, null, 0f, null, 0f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new List<DynamicBoneColliderData>(), new List<string>(), DynamicBone.FreezeAxis.None);
			ChirrAngelParticleHeadAngelModification.dynamicBoneData = new DynamicBoneData("ParticleAngelRoot", 0f, null, 0f, null, 1f, null, 0f, null, 0f, null, 0f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new List<DynamicBoneColliderData>(), new List<string>(), DynamicBone.FreezeAxis.None);
            
            //AddModificationsToList
            _DynamicSkinManager.AddModification("SS2_SKIN_CHIRR_BEE", 10, BeeChirrSkinAntennaRootModification);
            _DynamicSkinManager.AddModification("SS2_SKIN_CHIRR_BEE", -1, BeeChirrSkinParticleBodyModification);
            _DynamicSkinManager.AddModification("SS2_SKIN_CHIRR_ORCHID", 10, OrcidChirrAntennaRootOrchidModification);
            _DynamicSkinManager.AddModification("SS2_SKIN_CHIRR_DEMON", -1, ChirrDemonParticleTorsoLowerModification);
            _DynamicSkinManager.AddModification("SS2_SKIN_CHIRR_DEMON", -2, ChirrDemonParticleTorsoUpperModification);
            _DynamicSkinManager.AddModification("SS2_SKIN_CHIRR_DEMON", -3, ChirrDemonParticleWingLModification);
            _DynamicSkinManager.AddModification("SS2_SKIN_CHIRR_DEMON", -4, ChirrDemonParticleWingRModification);
            _DynamicSkinManager.AddModification("SS2_SKIN_CHIRR_ANGEL", -1, ChirrAngelParticleHeadAngelModification);
        }

        [SystemInitializer(typeof(SurvivorCatalog), typeof(SkinCatalog))]
        public static void LoadBasePrefabs()
        {
            //mult gm
            Addressables.LoadAssetAsync<Material>("RoR2/Base/LunarGolem/matLunarGolem.mat").Completed += handle =>
            {
                matLunarGolem = handle.Result;
            };
            Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Huntress/TracerHuntressSnipe.prefab").Completed += handle =>
            {
                toolbotLunarSpear = handle.Result;
            };
            Addressables.LoadAssetAsync<GameObject>("RoR2/Base/LunarWisp/TracerLunarWispMinigun.prefab").Completed += handle =>
            {
                lunarWispMinigunTracer = handle.Result;
            };
            
            //nem commando skin .,,
            FMJRampingGhostRed = SS2Assets.LoadAsset<GameObject>("FMJRampingGhostRed", SS2Bundle.Vanilla);
            omniExplosionVFXFMJRed = SS2Assets.LoadAsset<GameObject>("OmniExplosionVFXFMJRed", SS2Bundle.Vanilla);
            tracerNemCommandoShotgunRed = SS2Assets.LoadAsset<GameObject>("TracerNemCommandoShotgunRed", SS2Bundle.NemCommando);
            muzzleflashNemCommandoRed = SS2Assets.LoadAsset<GameObject>("MuzzleflashNemCommandoRed", SS2Bundle.NemCommando);
            hitsparkNemCommandoRed = SS2Assets.LoadAsset<GameObject>("HitsparkNemCommandoRed", SS2Bundle.NemCommando);
            
            //specialist .,,.
            FMJRampingGhostSpecialist = SS2Assets.LoadAsset<GameObject>("FMJRampingGhostSpecialist", SS2Bundle.Vanilla);
            omniExplosionVFXFMJSpecialist = SS2Assets.LoadAsset<GameObject>("OmniExplosionVFXFMJSpecialist", SS2Bundle.Vanilla);
            tracerCommandoShotgunSpecialist = SS2Assets.LoadAsset<GameObject>("TracerCommandoShotgunSpecialist", SS2Bundle.Vanilla);
            muzzleflashCommandoSpecialist = SS2Assets.LoadAsset<GameObject>("MuzzleflashCommandoSpecialist", SS2Bundle.Vanilla);
            hitsparkCommandoSpecialist = SS2Assets.LoadAsset<GameObject>("HitsparkCommandoShotgunSpecialist", SS2Bundle.Vanilla);
            
            _DynamicSkinManager.AddSkinDef(SS2Assets.LoadAsset<SkinDef>("skinChirrBee", SS2Bundle.Chirr));
            _DynamicSkinManager.AddSkinDef(SS2Assets.LoadAsset<SkinDef>("skinChirrAngel", SS2Bundle.Chirr));
            _DynamicSkinManager.AddSkinDef(SS2Assets.LoadAsset<SkinDef>("skinChirrDemon", SS2Bundle.Chirr));
            _DynamicSkinManager.AddSkinDef(SS2Assets.LoadAsset<SkinDef>("skinChirrOrchid", SS2Bundle.Chirr));
        }
        
        public static string GetSkinName(CharacterBody body)
        {
            return body.AsValidOrNull()?.modelLocator.AsValidOrNull()?.modelTransform.AsValidOrNull()?.GetComponent<ModelSkinController>().AsValidOrNull()?.skins[body.skinIndex].nameToken;
        }

        private static void BodyStartGlobal(CharacterBody body)
        {
            if (!NetworkServer.active) return;

            if (body.baseNameToken == "TOOLBOT_BODY_NAME")
            {
                if (GetSkinName(body) == "SS2_SKIN_TOOLBOT_GRANDMASTERY")
                {
                    LoopSoundWhileCharacterMoving lswcm = body.GetComponent<LoopSoundWhileCharacterMoving>();

                    if (lswcm != null)
                    {
                        lswcm.startSoundName = "Play_lunar_golem_idle_loop";
                        lswcm.stopSoundName = "Stop_lunar_golem_idle_loop";
                        lswcm.minSpeed = 0;
                        //it's just like an idle sound except i couldn't get it to actually work as an idle sound for some reason..
                    }
                }
            }
        }
        
         private static void FireShotgunBlastOnModifyBulletAttack(On.EntityStates.Commando.CommandoWeapon.FireShotgunBlast.orig_OnEnter orig, EntityStates.Commando.CommandoWeapon.FireShotgunBlast self)
        {
            string skinName = GetSkinName(self.characterBody);
            if (skinName == "SS2_SKIN_COMMANDO_VESTIGE")
            {
                self.tracerEffectPrefab = tracerNemCommandoShotgunRed;
                self.muzzleFlashPrefab = muzzleflashNemCommandoRed;
                self.hitEffectPrefab = hitsparkNemCommandoRed;
            }
            else if (skinName == "SS2_SKIN_COMMANDO_SPECIALIST")
            {
                self.tracerEffectPrefab = tracerCommandoShotgunSpecialist;
                self.muzzleFlashPrefab = muzzleflashCommandoSpecialist;
                self.hitEffectPrefab = hitsparkCommandoSpecialist;
            }
            
            orig(self);
        }

        private static void FireFMJOnEnter(On.EntityStates.Commando.CommandoWeapon.FireFMJ.orig_ModifyProjectileInfo orig, EntityStates.Commando.CommandoWeapon.FireFMJ self, ref FireProjectileInfo fireProjectileInfo)
        {
            string skinName = GetSkinName(self.characterBody);
            if (skinName == "SS2_SKIN_COMMANDO_VESTIGE")
            {
                GameObject projectileInstance = self.projectilePrefab;
                ProjectileController pc = projectileInstance.GetComponent<ProjectileController>();
                ProjectileOverlapAttack poa = projectileInstance.GetComponent<ProjectileOverlapAttack>();
                        
                pc.ghostPrefab = FMJRampingGhostRed;
                poa.impactEffect = omniExplosionVFXFMJRed;
                self.effectPrefab = muzzleflashNemCommandoRed;
            }
            else if (skinName == "SS2_SKIN_COMMANDO_SPECIALIST")
            {
                GameObject projectileInstance = self.projectilePrefab;
                ProjectileController pc = projectileInstance.GetComponent<ProjectileController>();
                ProjectileOverlapAttack poa = projectileInstance.GetComponent<ProjectileOverlapAttack>();
                        
                pc.ghostPrefab = FMJRampingGhostSpecialist;
                poa.impactEffect = omniExplosionVFXFMJSpecialist;
                self.effectPrefab = muzzleflashCommandoSpecialist;
            }
            
            orig(self, ref fireProjectileInfo);
        }

        //unsure what this one does and the code looks a little scary and overcomplicated to 
        /*public static void ToolbotDash_OnExit(On.EntityStates.Toolbot.ToolbotDash.orig_OnExit orig, EntityStates.Toolbot.ToolbotDash self)
        {
            string skinNameToken = self.GetModelTransform().GetComponentInChildren<ModelSkinController>().skins[self.characterBody.skinIndex].nameToken;

            if (skinNameToken == "SS2_SKIN_TOOLBOT_GRANDMASTERY")
            {
                SkateSparks ss = self.characterBody.modelLocator.modelTransform.GetComponent<SkateSparks>();
                GameObject toolbot = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Toolbot/ToolbotBody.prefab").WaitForCompletion();
                Transform toolbotModelTransform = null;
                if (toolbot != null)
                    toolbotModelTransform = toolbot.transform.GetComponent<ModelLocator>().modelBaseTransform;
                SkateSparks defaultSS = null;
                if (toolbotModelTransform != null)
                    defaultSS = toolbotModelTransform.GetComponent<SkateSparks>();
                if (defaultSS != null)
                {
                    ss.leftParticleSystem = defaultSS.leftParticleSystem;
                    ss.rightParticleSystem = defaultSS.rightParticleSystem;
                }
            }

            orig(self);
        }*/

        public static void ToolbotDash_OnEnter(On.EntityStates.Toolbot.ToolbotDash.orig_OnEnter orig, EntityStates.Toolbot.ToolbotDash self)
        {
            string oldEnterSound = EntityStates.Toolbot.ToolbotDash.startSoundString;
            string oldExitSound = EntityStates.Toolbot.ToolbotDash.endSoundString;

            if (GetSkinName(self.characterBody) == "SS2_SKIN_TOOLBOT_GRANDMASTERY")
            {
                EntityStates.Toolbot.ToolbotDash.startSoundString = EntityStates.LunarGolem.ChargeTwinShot.chargeSoundString;
                EntityStates.Toolbot.ToolbotDash.endSoundString = "Play_lunar_golem_death";

                /*SkateSparks ss = self.characterBody.modelLocator.modelTransform.GetComponent<SkateSparks>();
                GameObject lunarChimaera = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/LunarGolem/LunarGolemBody.prefab").WaitForCompletion();
                Transform chimaeraModelTransform = null;
                if (lunarChimaera != null)
                    chimaeraModelTransform = lunarChimaera.transform.GetComponent<ModelLocator>().modelBaseTransform;
                SprintEffectController sec = null;
                if (chimaeraModelTransform != null)
                    sec = chimaeraModelTransform.GetComponent<SprintEffectController>();
                ParticleSystem lcDebris = null;
                if (sec != null)
                    lcDebris = sec.loopSystems[1];

                ss.leftParticleSystem = lcDebris;
                ss.rightParticleSystem = lcDebris;*/
            }

            orig(self);

            if (EntityStates.Toolbot.ToolbotDash.startSoundString != oldEnterSound)
            {
                EntityStates.Toolbot.ToolbotDash.startSoundString = oldEnterSound;
                EntityStates.Toolbot.ToolbotDash.endSoundString = oldExitSound;
            }    
        }

        private static void ToolbotDualWield_OnEnter(On.EntityStates.Toolbot.ToolbotDualWield.orig_OnEnter orig, EntityStates.Toolbot.ToolbotDualWield self)
        {
            string oldSound = EntityStates.Toolbot.ToolbotDualWieldStart.enterSfx;

            if (GetSkinName(self.characterBody) == "SS2_SKIN_TOOLBOT_GRANDMASTERY")
            {
                //if using the lunar skin, set to lunar & update sound
                EntityStates.Toolbot.ToolbotDualWieldStart.enterSfx = EntityStates.LunarGolem.ChargeTwinShot.chargeSoundString;
            }

            //call self
            orig(self);

            if (EntityStates.Toolbot.ToolbotDualWieldStart.enterSfx != oldSound)
            {
                //change mats of dual wield guns to lunar
                self.coverLeftInstance.GetComponentInChildren<SkinnedMeshRenderer>().material = matLunarGolem;
                self.coverRightInstance.GetComponentInChildren<SkinnedMeshRenderer>().material = matLunarGolem;

                //change sound back after skill is played to ensure non-lunar toolbots still function correctly
                EntityStates.Toolbot.ToolbotDualWieldStart.enterSfx = oldSound;
            }
        }

        public static void FireSpear_FireBullet(On.EntityStates.Toolbot.FireSpear.orig_FireBullet orig, EntityStates.Toolbot.FireSpear self, Ray aimRay)
        {
            //check skin; update tracer if in use
            if (GetSkinName(self.characterBody) == "SS2_SKIN_TOOLBOT_GRANDMASTERY")
            {
                self.tracerEffectPrefab = toolbotLunarSpear;
            }

            //call self
            orig(self, aimRay);
        }

        private static void BaseNailgunState_FireBullet(On.EntityStates.Toolbot.BaseNailgunState.orig_FireBullet orig, EntityStates.Toolbot.BaseNailgunState self, Ray aimRay, int bulletCount, float spreadPitchScale, float spreadYawScale)
        {
            GameObject oldTracer = EntityStates.Toolbot.BaseNailgunState.tracerEffectPrefab;
            string oldSound = EntityStates.Toolbot.BaseNailgunState.fireSoundString;

            if (GetSkinName(self.characterBody) == "SS2_SKIN_TOOLBOT_GRANDMASTERY")
            {
                EntityStates.Toolbot.BaseNailgunState.tracerEffectPrefab = lunarWispMinigunTracer; // and also this
                EntityStates.Toolbot.BaseNailgunState.fireSoundString = EntityStates.LunarWisp.FireLunarGuns.fireSound;
            }

            orig(self, aimRay, bulletCount, spreadPitchScale, spreadYawScale);

            if (EntityStates.Toolbot.BaseNailgunState.tracerEffectPrefab != oldTracer)
            {
                EntityStates.Toolbot.BaseNailgunState.tracerEffectPrefab = oldTracer;
                EntityStates.Toolbot.BaseNailgunState.fireSoundString = oldSound;
            }
        }

        private static void ModifiyLighting(On.RoR2.SkinDef.orig_Apply orig, SkinDef self, GameObject modelObject)
        {
            orig(self, modelObject);
            if (modelObject.name.StartsWith("mdlMerc"))
            {
                SS2Log.Info("self.name: " + self.name);
                if (self.name.Equals("SkinMercenaryVestige"))
                {
                    if (modelObject)
                    {
                        CharacterModel tempmodel = modelObject.GetComponent<CharacterModel>();
                        tempmodel.baseLightInfos[0].defaultColor = new Color(1, 0.302f, 0, 1);
                        tempmodel.baseLightInfos[1].defaultColor = new Color(0.682f, 0.220f, 0.059f, 1);


                        ChildLocator childLocator = modelObject.GetComponent<ChildLocator>();
                        if (childLocator)
                        {
                            Transform PreDashEffect = childLocator.FindChild("PreDashEffect");
                            //PreDashEffect.GetChild(0).GetComponent<ParticleSystem>().startColor = new Color(1f, 0.5613f, 0.6875f, 1); //0.5613 0.6875 1 1 
                            PreDashEffect.GetChild(1).GetComponent<Light>().color = new Color(1f, 0.2f, 0.2f, 1); //0.2028 0.6199 1 1
                            PreDashEffect.GetChild(2).GetComponent<ParticleSystem>().startColor = new Color(1f, 0.5613f, 0.6875f, 1);  //0.5613 0.6875 1 1
                            //PreDashEffect.GetChild(2).GetComponent<ParticleSystemRenderer>().material = RedMercSkin.matMercIgnitionRed; //matMercIgnition (Instance)
                            PreDashEffect.GetChild(3).GetComponent<ParticleSystem>().startColor = new Color(1f, 0.5613f, 0.6875f, 1);  //0.5613 0.6875 1 1 
                            //PreDashEffect.GetChild(3).GetComponent<ParticleSystemRenderer>().material = RedMercSkin.matMercIgnitionRed; //matMercIgnition (Instance)
                        }

                    }
                }
            }
        }
    }
}