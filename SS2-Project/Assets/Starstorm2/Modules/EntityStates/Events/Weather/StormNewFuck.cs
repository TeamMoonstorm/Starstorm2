//using SS2.Components;
//using RoR2;
//using UnityEngine;
//using MSU;
//using UnityEngine.Networking;
//using SS2;
//using RoR2.UI;
//using System.Collections.Generic;
//using UnityEngine.Events;
//using System.Linq;
//using System;

//namespace EntityStates.Events
//{
//    public abstract class BaseWeatherState : EntityStates.GameplayEvents.GameplayEventState
//    {
//        protected StormController stormController;
//        public override void OnEnter()
//        {
//            base.OnEnter();
//            this.stormController = base.GetComponent<StormController>();
//        }
//        public void SetBuffCountGlobal(int count)
//        {
//            var mask = TeamMask.GetEnemyTeams(TeamIndex.Player);
//            mask.RemoveTeam(TeamIndex.Neutral);
            
//            for (int i = 0; i < CharacterBody.readOnlyInstancesList.Count; i++)
//            {
//                var body = CharacterBody.readOnlyInstancesList[i];
//                if (body)
//                {
//                    var team = body.teamComponent.teamIndex;
//                    if (mask.HasTeam(team) && !body.bodyFlags.HasFlag(CharacterBody.BodyFlags.Masterless))
//                    {
//                        body.SetBuffCount(SS2Content.Buffs.BuffStorm.buffIndex, count);
//                    }
//                }
//            }
//        }
//    }
//    public class Calmfuck : BaseWeatherState
//    {
//        public float duration;

//        private static Color textColor = Color.gray;
//        private static float warningDuration = 8.5f;

//        private static float hudRevealDuration = 4f;

//        private bool hasWarned;
//        private bool hasRevealed;
//        public override void OnEnter()
//        {
//            base.OnEnter();

//            duration = stormController.stormStartTime - Run.FixedTimeStamp.now; // bro

//            stormController.SetStormLevel(0); // why is the entitystate doing this??
//            stormController.StartEffectIntensityLerp(0, 8f);
//            stormController.StartBarAnimation(0f, 0f); // TODO: figure out what to put in this stupdi method
//            stormController.SetBarActive(false); // probably want to hide it later since storm fx is still lerping away?

//            if (stormController.hasStarted)
//            {
//                if (TeleporterUpgradeController.instance)
//                {
//                    TeleporterUpgradeController.instance.UpgradeStorm(false);
//                }
//                GameplayEventTextController.EventTextRequest request = new GameplayEventTextController.EventTextRequest
//                {
//                    eventToken = stormController.GetEndToken(),
//                    eventColor = textColor,
//                    textDuration = 6,
//                };
//                GameplayEventTextController.instance.EnqueueNewTextRequest(request, false);
//            }

//            if (NetworkServer.active)
//            {
//                SetBuffCountGlobal(0);
//            }
//        }

//        public override void FixedUpdate()
//        {
//            base.FixedUpdate();

//            if (!ShouldCharge()) // ??
//            {
//                return;
//            }

//            stormController.progressInCurrentLevel = fixedAge / duration; // TODO: stupid fuck.

//            Run.FixedTimeStamp warnTime = stormController.stormStartTime - warningDuration;
//            if (warnTime.hasPassed && !hasWarned)
//            {
//                hasWarned = true;
//                EnqueueWarningText();
//            }

//            Run.FixedTimeStamp revealTime = stormController.stormStartTime - hudRevealDuration;
//            if (revealTime.hasPassed && !hasRevealed)
//            {
//                hasRevealed = true;
//                stormController.SetBarActive(true);
//            }

//            if (isAuthority)
//            {
//                if (stormController.stormStartTime.hasPassed)
//                {
//                    outer.SetNextState(new Storm1());
//                }
//            }
//        }

//        public void EnqueueWarningText()
//        {
//            hasWarned = true;
//            GameplayEventTextController.EventTextRequest request = new GameplayEventTextController.EventTextRequest
//            {
//                eventToken = stormController.GetStartToken(),
//                eventColor = textColor,
//                textDuration = 6,
//            };
//            GameplayEventTextController.instance.EnqueueNewTextRequest(request, true);
//        }

//        private bool ShouldCharge()
//        {
//            bool shouldCharge = !TeleporterInteraction.instance;
//            shouldCharge |= TeleporterInteraction.instance && TeleporterInteraction.instance.isIdle;
//            shouldCharge |= !stormController.hasStarted;
//            return shouldCharge;
//        }
//    }

//    public abstract class BaseStormState : BaseWeatherState
//    {
//        protected float durationVariance;
//        protected float duration;
//        protected int stormLevel;
//        protected float lerpDuration;

//        public override void OnSerialize(NetworkWriter writer)
//        {
//            writer.Write(duration);
//        }
//        public override void OnDeserialize(NetworkReader reader)
//        {
//            duration = reader.ReadSingle();
//        }
//        public override void OnEnter()
//        {
//            base.OnEnter();

//            SetValuesDude(out duration, out durationVariance, out stormLevel, out lerpDuration);

//            stormController.SetStormLevel(stormLevel); // ???????????????????????????? dude
//            stormController.StartEffectIntensityLerp(stormLevel, lerpDuration);
//            stormController.StartBarAnimation(stormLevel, lerpDuration);
//            stormController.SetBarActive(true); // in case we skipped calm

//            if (NetworkServer.active)
//            {
//                float variance = duration * durationVariance;
//                this.duration = stormController.timeRng.RangeFloat(duration - variance, duration + variance);

//                SetHooks();
//            }
//        }
//        public override void OnExit()
//        {
//            base.OnExit();

//            if (NetworkServer.active)
//            {
//                UnsetHooks();
//            }
//        }

//        public virtual void SetHooks()
//        {
//            TeleporterInteraction.onTeleporterChargedGlobal += OnTeleporterChargedGlobal;
//            CharacterBody.onBodyStartGlobal += BuffEnemy;
//            SetBuffCountGlobal(stormLevel);
//        }
//        public virtual void UnsetHooks()
//        {
//            TeleporterInteraction.onTeleporterChargedGlobal -= OnTeleporterChargedGlobal;
//            CharacterBody.onBodyStartGlobal -= BuffEnemy;
//        }
//        private void OnTeleporterChargedGlobal(TeleporterInteraction _)
//        {
//            this.outer.SetNextState(new Calm());
//        }

//        public abstract void SetValuesDude(out float duration, out float durationVariance, out int stormLevel, out float lerpDuration);


//        public override void FixedUpdate()
//        {
//            base.FixedUpdate();

//            if (stormController)
//            {
//                stormController.progressInCurrentLevel = fixedAge / duration; ////////////// ??????????????????????????????????????????????????????????????????????
//            }

//            if (NetworkServer.active)
//            {
//                ServerFixedUpdate();
//            }
//        }

//        public virtual void ServerFixedUpdate()
//        {

//        }

//        protected void SpawnBall(Transform target, float minDistance, float maxDistance)
//        {
//            if (!NetworkServer.active)
//            {
//                return;
//            }
//            Transform spawnTarget = target;
//            DirectorPlacementRule.PlacementMode placementMode = DirectorPlacementRule.PlacementMode.Random;

//            if (!target)
//            {
//                // pick random player, then spawn randomly in a radius around it
//                List<GameObject> playerBodyObjects = new List<GameObject>();
//                foreach (PlayerCharacterMasterController player in PlayerCharacterMasterController._instances)
//                {
//                    if (player.master.hasBody)
//                    {
//                        playerBodyObjects.Add(player.master.GetBodyObject());
//                    }
//                }
//                var playerBodyObject = stormController.ballRng.NextElementUniform(playerBodyObjects);
//                if (playerBodyObject)
//                {
//                    spawnTarget = playerBodyObject.transform;
//                    placementMode = DirectorPlacementRule.PlacementMode.Approximate;
//                }
//            }

//            var ballSpawnCard = SS2Assets.LoadAsset<InteractableSpawnCard>("iscBallLightningPickup", SS2Bundle.Equipments);
//            DirectorCore.instance.TrySpawnObject(new DirectorSpawnRequest(ballSpawnCard, new DirectorPlacementRule
//            {
//                minDistance = minDistance,
//                maxDistance = maxDistance,
//                placementMode = placementMode,
//                spawnOnTarget = spawnTarget,
//            }, stormController.ballRng));
//        }

//        protected void BuffEnemy(CharacterBody body)
//        {
//            if (!NetworkServer.active)
//            {
//                return;
//            }
//            var team = body.teamComponent.teamIndex;
//            var mask = TeamMask.GetEnemyTeams(TeamIndex.Player);
//            mask.RemoveTeam(TeamIndex.Neutral);
//            if (mask.HasTeam(team) && !body.bodyFlags.HasFlag(CharacterBody.BodyFlags.Masterless))
//            {
//                body.SetBuffCount(SS2Content.Buffs.BuffStorm.buffIndex, stormLevel);
//            }
//        }
//        protected void CreateStormElite(GameObject masterObject, int decayTime = -1)
//        {
//            CharacterMaster master = masterObject.GetComponent<CharacterMaster>();
//            if (master.inventory.currentEquipmentIndex == SS2Content.Equipments.AffixEmpyrean.equipmentIndex) return;
//            master.inventory.GiveItemPermanent(SS2Content.Items.AffixStorm);
//            if (decayTime > 0)
//            {
//                master.inventory.GiveItemPermanent(RoR2Content.Items.HealthDecay, decayTime);
//            }
//            GameObject bodyObject = master.GetBodyObject();
//            if (bodyObject)
//            {
//                EntityStateMachine bodyMachine = EntityStateMachine.FindByCustomName(bodyObject, "Body");
//                bodyMachine.initialStateType = new SerializableEntityStateType(typeof(AffixStorm.SpawnState));
//            }
//        }
//    }

//    // rain
//    // just buffs
//    public class Storm1 : BaseStormState
//    {
//        private static float _baseDuration = 80f;
//        private static float _durationVariance = 0.4f;

//        private static int _stormLevel = 1;
//        private static float _lerpDuration = 15f;

//        public override void SetValuesDude(out float duration, out float durationVariance, out int stormLevel, out float lerpDuration)
//        {
//            duration = _baseDuration;
//            durationVariance = _durationVariance;
//            stormLevel = _stormLevel;
//            lerpDuration = _lerpDuration;
//        }

//        public override void ServerFixedUpdate()
//        {
//            base.ServerFixedUpdate();

//            if (fixedAge > duration && ShouldCharge())
//            {
//                outer.SetNextState(new Storm2());
//                return;
//            }
//        }
//        private bool ShouldCharge()
//        {
//            bool shouldCharge = !TeleporterInteraction.instance;
//            shouldCharge |= TeleporterInteraction.instance && TeleporterInteraction.instance.isIdle;
//            return shouldCharge;
//        }
//    }

//    // Storm
//    // buffs, elites, balls
//    public class Storm2 : BaseStormState
//    {
//        private static float _baseDuration = 80f;
//        private static float _durationVariance = 0.4f;
//        private static float _lerpDuration = 8f;
//        private static int _stormLevel = 2;

//        // Storm elite spawning values
//        private static int eliteDecayDuration = 50;
//        private static float eliteChancePerSecond = 2.5f;
//        private static float baseEliteChance = 0f;
//        private static float maxEliteChanceInterval = 24f;
//        private static float minEliteChanceInterval = 4f;
//        private float currentEliteChance;
//        private float eliteChanceStopwatch;
//        private float eliteChanceInterval;

//        // Ball lightning spawning values
//        private static float ballSpawnAttemptInterval = 3f;
//        private static float ballChancePerSecond = 0.2f;
//        private static float ballMinSpawnDistance = 10f;
//        private static float ballMaxSpawnDistance = 120f;

//        private float ballSpawnStopwatch;

//        public override void SetValuesDude(out float duration, out float durationVariance, out int stormLevel, out float lerpDuration)
//        {
//            duration = _baseDuration;
//            durationVariance = _durationVariance;
//            stormLevel = _stormLevel;
//            lerpDuration = _lerpDuration;
//        }
//        public override void OnEnter()
//        {
//            base.OnEnter();

//            eliteChanceInterval = UnityEngine.Random.Range(minEliteChanceInterval, maxEliteChanceInterval);
//        }

//        public override void ServerFixedUpdate()
//        {
//            base.ServerFixedUpdate();

//            // Update elite chance
//            eliteChanceStopwatch -= Time.fixedDeltaTime;
//            if (eliteChanceStopwatch <= 0)
//            {
//                // add elite chance according to current interval
//                currentEliteChance += eliteChancePerSecond * eliteChanceInterval;
//                if (currentEliteChance > 100) currentEliteChance = 100;

//                // start new interval
//                eliteChanceInterval = UnityEngine.Random.Range(minEliteChanceInterval, maxEliteChanceInterval);
//                eliteChanceStopwatch += eliteChanceInterval;
//            }

//            ballSpawnStopwatch -= Time.fixedDeltaTime;
//            if (ballSpawnStopwatch <= 0)
//            {
//                ballSpawnStopwatch += ballSpawnAttemptInterval;

//                float percentChance = ballChancePerSecond * ballSpawnAttemptInterval * 0.01f;
//                if (stormController.ballRng.nextNormalizedFloat <= percentChance)
//                {
//                    SpawnBall(null, ballMinSpawnDistance, ballMaxSpawnDistance);
//                }
//            }

//            if (fixedAge > duration && ShouldCharge())
//            {
//                outer.SetNextState(new Storm3 { currentEliteChance = currentEliteChance });
//                return;
//            }
//        }
//        private bool ShouldCharge()
//        {
//            bool shouldCharge = !TeleporterInteraction.instance;
//            shouldCharge |= TeleporterInteraction.instance && TeleporterInteraction.instance.isIdle;
//            return shouldCharge;
//        }

//        public override void SetHooks()
//        {
//            base.SetHooks();

//            CombatDirector bossDirector = TeleporterInteraction.instance?.bossDirector;
//            foreach (CombatDirector combatDirector in CombatDirector.instancesList)
//            {
//                if (combatDirector != bossDirector)
//                    combatDirector.onSpawnedServer.AddListener(ModifySpawnedMasters);
//            }
//        }

//        public override void UnsetHooks()
//        {
//            base.UnsetHooks();

//            CombatDirector bossDirector = TeleporterInteraction.instance?.bossDirector;
//            foreach (CombatDirector combatDirector in CombatDirector.instancesList)
//            {
//                if (combatDirector != bossDirector)
//                    combatDirector.onSpawnedServer.RemoveListener(ModifySpawnedMasters);
//            }
//        }

//        private void ModifySpawnedMasters(GameObject masterObject)
//        {
//            float chance = baseEliteChance + currentEliteChance;
//            if (Util.CheckRoll(chance))
//            {
//                currentEliteChance /= 2f;
//                CreateStormElite(masterObject, eliteDecayDuration);
//            }
//        }
//    }

//    // heavy storm
//    // everything + monster waves + upgrade tp + spawn tp balls
//    public class Storm3 : BaseStormState
//    {
//        private static float _baseDuration = 80f;
//        private static float _durationVariance = 0.4f;
//        private static float _lerpDuration = 8f;
//        private static int _stormLevel = 4;

//        // Storm elite spawning values
//        private static int eliteDecayDuration = 50;
//        private static float eliteChancePerSecond = 4.5f;
//        private static float baseEliteChance = 0f;
//        private static float maxEliteChanceInterval = 24f;
//        private static float minEliteChanceInterval = 4f;
//        public float currentEliteChance;
//        private float eliteChanceStopwatch;
//        private float eliteChanceInterval;

//        // Ball lightning spawning values
//        private static float ballSpawnAttemptInterval = 3f;
//        private static float ballChancePerSecond = 0.2f;
//        private static float ballMinSpawnDistance = 10f;
//        private static float ballMaxSpawnDistance = 120f;

//        private static float teleporterBallInitialSpawnTime = 40f;
//        private static float teleporterBallSpawnInterval = 15f;
//        private static float teleporterBallSpawnMaxDistance = 55f;

//        private float ballSpawnStopwatch;

//        // Monster wave values

        
//        private bool isPermanent;
//        public override void SetValuesDude(out float duration, out float durationVariance, out int stormLevel, out float lerpDuration)
//        {
//            duration = _baseDuration;
//            durationVariance = _durationVariance;
//            stormLevel = _stormLevel;
//            lerpDuration = _lerpDuration;
//        }
//        public override void OnEnter()
//        {
//            base.OnEnter();

//            isPermanent = stormController.IsPermanent;

//            eliteChanceInterval = UnityEngine.Random.Range(minEliteChanceInterval, maxEliteChanceInterval);

//        }

//        public override void ServerFixedUpdate()
//        {
//            base.ServerFixedUpdate();

//            // Update elite chance
//            eliteChanceStopwatch -= Time.fixedDeltaTime;
//            if (eliteChanceStopwatch <= 0)
//            {
//                // add elite chance according to current interval
//                currentEliteChance += eliteChancePerSecond * eliteChanceInterval;
//                if (currentEliteChance > 100) currentEliteChance = 100;

//                // start new interval
//                eliteChanceInterval = UnityEngine.Random.Range(minEliteChanceInterval, maxEliteChanceInterval);
//                eliteChanceStopwatch += eliteChanceInterval;
//            }

//            // Update ball chance
//            // guaranteed ball lightning spawns during upgraded tp event
//            if (TeleporterUpgradeController.instance && TeleporterUpgradeController.instance.isStorm
//                && TeleporterInteraction.instance && TeleporterInteraction.instance.isCharging
//                && TeleporterInteraction.instance.bossGroup.combatSquad.defeatedServer == false)
//            {
//                ballSpawnStopwatch += Time.fixedDeltaTime;
//                if (ballSpawnStopwatch >= teleporterBallInitialSpawnTime)
//                {
//                    ballSpawnStopwatch -= teleporterBallSpawnInterval;
//                    SpawnBall(TeleporterInteraction.instance.transform, 0f, teleporterBallSpawnMaxDistance);
//                }
//            }
//            else
//            {
//                ballSpawnStopwatch -= Time.fixedDeltaTime;
//                if (ballSpawnStopwatch <= 0)
//                {
//                    ballSpawnStopwatch += ballSpawnAttemptInterval;

//                    float percentChance = ballChancePerSecond * ballSpawnAttemptInterval * 0.01f;
//                    if (stormController.ballRng.nextNormalizedFloat <= percentChance)
//                    {
//                        SpawnBall(null, ballMinSpawnDistance, ballMaxSpawnDistance);
//                    }
//                }
//            }


//            if (!isPermanent && fixedAge > duration && ShouldCharge())
//            {
//                outer.SetNextState(new Calm());
//                return;
//            }
//        }
//        private bool ShouldCharge()
//        {
//            bool shouldCharge = !TeleporterInteraction.instance;
//            shouldCharge |= TeleporterInteraction.instance && TeleporterInteraction.instance.isIdle;
//            return shouldCharge;
//        }


//        // hooks go in the uggo corner
//        #region Event Hooks

//        public override void SetHooks()
//        {
//            base.SetHooks();


//            CombatDirector bossDirector = TeleporterInteraction.instance?.bossDirector;
//            if (bossDirector)
//            {
//                if (TeleporterUpgradeController.instance) TeleporterUpgradeController.instance.UpgradeStorm(true);
//                bossDirector.onSpawnedServer.AddListener(ModifySpawnedBoss);
//            }

//            foreach (CombatDirector combatDirector in CombatDirector.instancesList)
//            {
//                if (combatDirector != bossDirector)
//                    combatDirector.onSpawnedServer.AddListener(ModifySpawnedMasters);
//            }
            
//        }

//        public override void UnsetHooks()
//        {
//            base.UnsetHooks();
//            if (NetworkServer.active)
//            {
//                CombatDirector bossDirector = TeleporterInteraction.instance?.bossDirector;
//                if (bossDirector)
//                {
//                    bossDirector.onSpawnedServer.RemoveListener(ModifySpawnedBoss);
//                }
//                foreach (CombatDirector combatDirector in CombatDirector.instancesList)
//                {
//                    if (combatDirector != bossDirector)
//                        combatDirector.onSpawnedServer.RemoveListener(ModifySpawnedMasters);
//                }
                
//            }
//        }
       

//        private void ModifySpawnedMasters(GameObject masterObject)
//        {
//            float chance = baseEliteChance + currentEliteChance;
//            if (Util.CheckRoll(chance))
//            {
//                currentEliteChance /= 2f;
//                CreateStormElite(masterObject, eliteDecayDuration);
//            }
//        }
//        private void ModifySpawnedBoss(GameObject masterObject)
//        {
//            CreateStormElite(masterObject);
//            GameObject bodyObject = masterObject.GetComponent<CharacterMaster>().GetBodyObject();
//            if (bodyObject)
//            {
//                bodyObject.AddComponent<OnBossKilled>();
//            }
//        }

//        // am i just stupid? where the fuck is the event
//        private class OnBossKilled : MonoBehaviour, IOnKilledServerReceiver
//        {
//            public void OnKilledServer(DamageReport damageReport)
//            {
//                PickupIndex pickupIndex = StormController.dropTable.GenerateDrop(StormController.instance.treasureRng);
//                if (pickupIndex != PickupIndex.none)
//                {
//                    PickupDropletController.CreatePickupDroplet(pickupIndex, damageReport.victimBody.corePosition, Vector3.up * 20f);
//                }
//            }
//        }
//        #endregion
//    }
//}


