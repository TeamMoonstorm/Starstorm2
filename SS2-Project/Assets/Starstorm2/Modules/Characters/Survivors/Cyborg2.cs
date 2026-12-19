using RoR2;
using UnityEngine;
using System.Runtime.CompilerServices;
using UnityEngine.AddressableAssets;
using R2API;
using MSU;
using System.Collections;
using EntityStates.Cyborg2;
using System.Linq.Expressions;
using RoR2.ContentManagement;
using UnityEngine.Networking;
using System.Collections.Generic;
namespace SS2.Survivors
{
    public sealed class Cyborg2 : SS2Survivor, IContentPackModifier
    {
        public override SS2AssetRequest<SurvivorAssetCollection> AssetRequest => SS2Assets.LoadAssetAsync<SurvivorAssetCollection>("acCyborg2", SS2Bundle.Indev);

        //configgggggggg
        internal static int maxTeleporters = 1;
        internal static int maxBloonTraps = 1;
        internal static int maxShockMines = 3;

        internal static DeployableSlot teleporter;
        private GameObject teleporterPrefab;
        internal static DeployableSlot bloonTrap;
        private GameObject bloonTrapPrefab;
        internal static DeployableSlot shockMine;
        private GameObject shockMinePrefab;

        public static R2API.DamageAPI.ModdedDamageType applyCyborgPrime;

        public static float cooldownReduction = 0.5f;
        public static float percentHealthShieldPerSecond = 0.075f;

        public static GameObject primedEffectPrefab;
        public static GameObject primedExplosionPrefab;
        private struct ExplosionRequest
        {
            public HurtBox target;
            public Vector3 localPosition;
            public Quaternion localRotation;
            public Vector3 initialPosition;
            public GameObject attacker;
            public ProcChainMask procChainMask;
            public float damageTotal;
            public bool crit;
            public TeamIndex teamIndex;

        }
        private static readonly Queue<ExplosionRequest> explosionRequests = new Queue<ExplosionRequest>();
        private static float explosionTimer;
        private static float explosionRadius = 7f;
        private static float explosionEffectRadius = 5f;
        private static float explosionDamageCoefficient = 3f;
        private static float minExplosionInterval = 0.1f;

        private static R2API.ModdedProcType PrimeExplosion;
        public override void Initialize()
        {
            teleporter = DeployableAPI.RegisterDeployableSlot((self, deployableCountMultiplier) => { return maxTeleporters; });
            bloonTrap = DeployableAPI.RegisterDeployableSlot((self, deployableCountMultiplier) => { return maxBloonTraps; });
            shockMine = DeployableAPI.RegisterDeployableSlot((self, deployableCountMultiplier) => { return maxShockMines; });

            SS2Assets.LoadAsset<GameObject>("ShockMine", SS2Bundle.Indev).GetComponent<RoR2.Projectile.ProjectileDeployToOwner>().deployableSlot = shockMine;
            //SS2Assets.LoadAsset<GameObject>("CyborgBuffTeleporter", SS2Bundle.Indev).GetComponent<RoR2.Projectile.ProjectileDeployToOwner>().deployableSlot = teleporter;
            SS2Assets.LoadAsset<GameObject>("BloonTrap", SS2Bundle.Indev).GetComponent<RoR2.Projectile.ProjectileDeployToOwner>().deployableSlot = bloonTrap;

            applyCyborgPrime = DamageAPI.ReserveDamageType();
            SS2Assets.LoadAsset<GameObject>("MagnetShardProjectile", SS2Bundle.Indev).AddComponent<R2API.DamageAPI.ModdedDamageTypeHolderComponent>().Add(applyCyborgPrime);
            if (SS2Main.ScepterInstalled)
            {
                //ScepterCompat();
            }
            PrimeExplosion = ProcTypeAPI.ReserveProcType();

            ModifyPrefab();
            On.RoR2.HealthComponent.GetHealthBarValues += AddSuck;
            primedEffectPrefab = SS2Assets.LoadAsset<GameObject>("CyborgPrimeEffect", SS2Bundle.Indev);
            primedExplosionPrefab = SS2Assets.LoadAsset<GameObject>("CyborgPassiveExplosion", SS2Bundle.Indev);
            GlobalEventManager.onServerDamageDealt += OnServerDamageDealt;
            RoR2Application.onFixedUpdate += ProcessQueue;
            Stage.onStageStartGlobal += (_) => explosionRequests.Clear();
        }

        private HealthComponent.HealthBarValues AddSuck(On.RoR2.HealthComponent.orig_GetHealthBarValues orig, HealthComponent self)
        {
            HealthComponent.HealthBarValues result = orig(self);
            if (!self.body.bodyFlags.HasFlag(CharacterBody.BodyFlags.ImmuneToExecutes) && self.body.HasBuff(SS2Content.Buffs.BuffBloonTrap))
            {
                result.cullFraction = Mathf.Max(result.cullFraction, 0.1f);
            }
            return result;
        }

        private static bool explosionUseLocalPosition = true;
        private void ProcessQueue()
        {
            explosionTimer -= Time.fixedDeltaTime;
            if (explosionTimer <= 0 && explosionRequests.Count > 0)
            {
                explosionTimer = minExplosionInterval;
                ExplosionRequest bombRequest = explosionRequests.Dequeue();

                Vector3 position = bombRequest.initialPosition;
                if(bombRequest.target)
                {
                    position = explosionUseLocalPosition ? bombRequest.target.transform.TransformPoint(bombRequest.localPosition) : bombRequest.target.transform.position;
                }
                BlastAttack blastAttack = new BlastAttack();
                blastAttack.position = position;
                blastAttack.baseDamage = bombRequest.damageTotal;
                blastAttack.baseForce = 600f;
                blastAttack.bonusForce = Vector3.zero;
                blastAttack.radius = explosionRadius;
                blastAttack.attacker = bombRequest.attacker;
                blastAttack.inflictor = bombRequest.attacker;
                blastAttack.teamIndex = bombRequest.teamIndex;
                blastAttack.crit = bombRequest.crit;
                blastAttack.procChainMask = bombRequest.procChainMask;
                blastAttack.procChainMask.AddModdedProc(PrimeExplosion);
                blastAttack.procCoefficient = 1f;
                blastAttack.falloffModel = BlastAttack.FalloffModel.None;
                blastAttack.damageColorIndex = DamageColorIndex.Default;
                blastAttack.damageType = DamageType.Generic;
                blastAttack.attackerFiltering = AttackerFiltering.NeverHitSelf;
                blastAttack.Fire();

                EffectManager.SpawnEffect(primedExplosionPrefab, new EffectData
                {
                    origin = position,
                    scale = explosionEffectRadius,
                    rotation = Quaternion.identity
                }, true);
            }
        }


        public override bool IsAvailable(ContentPack contentPack)
        {
            return SS2Config.enableBeta && base.IsAvailable(contentPack);
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public void ScepterCompat()
        {
            //AncientScepter.AncientScepterItem.instance.RegisterScepterSkill(SS2Assets.LoadAsset<SkillDef>("NemmandoScepterSubmission"), "NemmandoBody", SkillSlot.Special, 0);
            //AncientScepter.AncientScepterItem.instance.RegisterScepterSkill(SS2Assets.LoadAsset<SkillDef>("NemmandoScepterBossAttack"), "NemmandoBody", SkillSlot.Special, 1);
        }

        public void ModifyPrefab()
        {
            var cb = CharacterPrefab.GetComponent<CharacterBody>();
            cb._defaultCrosshairPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/UI/StandardCrosshair.prefab").WaitForCompletion();
            cb.GetComponent<ModelLocator>().modelTransform.GetComponent<FootstepHandler>().footstepDustPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Common/VFX/GenericFootstepDust.prefab").WaitForCompletion();
        }

        // temporaryvisualeffects are hard coded :(
        // literally just holds the instance
        public sealed class PrimedBehavior : BaseBuffBehaviour
        {
            [BuffDefAssociation()]
            private static BuffDef GetBuffDef() => SS2Content.Buffs.BuffCyborgPrimed;

            private TemporaryVisualEffect instance;
            private void FixedUpdate()
            {
                characterBody.UpdateSingleTemporaryVisualEffect(ref instance, primedEffectPrefab, characterBody.radius, characterBody.HasBuff(SS2Content.Buffs.BuffCyborgPrimed));
            }
            private void OnEnable()
            {
                characterBody.UpdateSingleTemporaryVisualEffect(ref instance, primedEffectPrefab, characterBody.radius, characterBody.HasBuff(SS2Content.Buffs.BuffCyborgPrimed));
            }
            private void OnDisable()
            {
                characterBody.UpdateSingleTemporaryVisualEffect(ref instance, primedEffectPrefab, characterBody.radius, characterBody.HasBuff(SS2Content.Buffs.BuffCyborgPrimed));
            }
        }

        private static bool shouldLog = false;
        private void OnServerDamageDealt(DamageReport damageReport)
        {
            DamageInfo damageInfo = damageReport.damageInfo;
            CharacterBody victimBody = damageReport.victimBody;
            CharacterBody attackerBody = damageReport.attackerBody;

            // if its a new source of damage and has the ApplyCyborgPrime damage type, apply the prime buff
            if (damageInfo.HasModdedDamageType(applyCyborgPrime))
            {
                DamageSource damageSource = damageInfo.damageType.damageSource;
                PrimeTracker primeTracker = GetPrimeTracker(victimBody);
                if (shouldLog) SS2Log.Debug("current primes " + primeTracker.primeSources);
                if ((damageSource & primeTracker.primeSources) == DamageSource.NoneSpecified)
                {
                    primeTracker.primeSources |= damageSource;
                    victimBody.AddBuff(SS2Content.Buffs.BuffCyborgPrimed);

                    if (shouldLog) SS2Log.Debug($"applying prime {damageSource}\nnew primes: {primeTracker.primeSources}");
                }
            }


            bool canProcExplosion = damageInfo.damage > 0 && damageInfo.procCoefficient > 0 
                && victimBody && attackerBody 
                && victimBody.HasBuff(SS2Content.Buffs.BuffCyborgPrimed)
                && !damageInfo.damageType.HasModdedDamageType(applyCyborgPrime);
            if (!canProcExplosion)
            {
                return;
            }

            GetPrimeTracker(victimBody).primeSources = DamageSource.NoneSpecified; // reset all primes and proc an explosion for each
            int buffCount = victimBody.GetBuffCount(SS2Content.Buffs.BuffCyborgPrimed);
            for (int i = 0; i < buffCount; i++)
            {
                victimBody.RemoveBuff(SS2Content.Buffs.BuffCyborgPrimed);
                Vector3 localPosition = victimBody.corePosition;
                if (victimBody.mainHurtBox)
                {
                    localPosition = victimBody.mainHurtBox.transform.InverseTransformPoint(damageInfo.position);
                }
                explosionRequests.Enqueue(new ExplosionRequest
                {
                    target = victimBody.mainHurtBox,
                    localPosition = localPosition,
                    initialPosition = victimBody.corePosition,
                    attacker = attackerBody.gameObject,
                    procChainMask = damageInfo.procChainMask,
                    damageTotal = explosionDamageCoefficient * attackerBody.damage,
                    crit = damageInfo.crit,
                    teamIndex = attackerBody.teamComponent.teamIndex,
                });
            }
            
        }
        private class PrimeTracker : MonoBehaviour
        {
            public DamageSource primeSources;
        }
        private static PrimeTracker GetPrimeTracker(CharacterBody body)
        {
            var tracker = body.GetComponent<PrimeTracker>();
            if (!tracker)
            {
                tracker = body.gameObject.AddComponent<PrimeTracker>();
            }
            return tracker;
        }
               
    }
}