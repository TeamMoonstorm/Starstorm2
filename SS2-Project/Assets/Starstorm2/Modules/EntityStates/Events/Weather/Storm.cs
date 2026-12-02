using SS2.Components;
using RoR2;
using UnityEngine;
using MSU;
using UnityEngine.Networking;
using SS2;
using RoR2.UI;
using System.Collections.Generic;
using UnityEngine.Events;
using System.Linq;
using System;

namespace EntityStates.Events
{
    public abstract class BaseWeatherState : EntityStates.GameplayEvents.GameplayEventState
    {
        protected StormController stormController;
        public override void OnEnter()
        {
            base.OnEnter();
            this.stormController = base.GetComponent<StormController>();
        }
        public void SetBuffCountGlobal(int count)
        {
            var mask = TeamMask.GetEnemyTeams(TeamIndex.Player);
            mask.RemoveTeam(TeamIndex.Neutral);

            for (int i = 0; i < CharacterBody.readOnlyInstancesList.Count; i++)
            {
                var body = CharacterBody.readOnlyInstancesList[i];
                if (body)
                {
                    var team = body.teamComponent.teamIndex;
                    if (mask.HasTeam(team) && !body.bodyFlags.HasFlag(CharacterBody.BodyFlags.Masterless))
                    {
                        body.SetBuffCount(SS2Content.Buffs.BuffStorm.buffIndex, count);
                    }
                }
            }
        }
    }
    public class Calm : BaseWeatherState
    {
        public float duration;

        private static Color textColor = Color.gray;
        private static float warningDuration = 8.5f;

        // an amount of time before a storm starts, where if we decide that it's a good time to start the storm early, we do so
        private static float stormSkipDuration = 30f;
        private static float hudRevealDuration = 4f;

        private bool hasWarned;
        private bool hasRevealed;

        private struct Player
        {
            public CharacterMaster master;
            public Run.FixedTimeStamp lastDamageTime;
        }
        private List<Player> players;
        private Run.FixedTimeStamp startTime;
        private bool hasSkipped = false;
        public override void OnEnter()
        {
            base.OnEnter();

            startTime = stormController.stormStartTime; //////////////////////////////////
            duration = startTime - Run.FixedTimeStamp.now; // bro

            stormController.SetStormLevel(0); // why is the entitystate doing this??
            stormController.StartEffectIntensityLerp(0, 8f);
            stormController.StartBarAnimation(stormLevel: 0);
            stormController.SetBarActive(false); // probably want to hide it later since storm fx is still lerping away?

            if (stormController.hasStarted)
            {
                if (TeleporterUpgradeController.instance)
                {
                    TeleporterUpgradeController.instance.UpgradeStorm(false);
                }
                GameplayEventTextController.EventTextRequest request = new GameplayEventTextController.EventTextRequest
                {
                    eventToken = stormController.GetEndToken(),
                    eventColor = textColor,
                    textDuration = 6,
                };
                GameplayEventTextController.instance.EnqueueNewTextRequest(request, false);
            }

            if (NetworkServer.active)
            {
                SetBuffCountGlobal(0);

                players = new List<Player>();
                foreach (PlayerCharacterMasterController player in PlayerCharacterMasterController._instances)
                {
                    if (player.master)
                    {
                        players.Add(new Player { master = player.master, lastDamageTime = Run.FixedTimeStamp.now });
                    }
                }
                GlobalEventManager.onServerDamageDealt += OnServerDamageDealt;
            }
        }
        public override void OnExit()
        {
            base.OnExit();

            stormController.SetSceneCombatDirectorsActive(true);
            GlobalEventManager.onServerDamageDealt -= OnServerDamageDealt;
        }
        

        public override void FixedUpdate()
        {
            base.FixedUpdate();

            if (!ShouldCharge()) // ??
            {
                return;
            }

            stormController.progressInCurrentLevel = fixedAge / duration; // TODO: stupid fuck.

            bool inSkipTime = fixedAge >= (duration - stormSkipDuration);
            bool shouldSkip = inSkipTime && ShouldSkip();
            if (!hasSkipped && shouldSkip)
            {
                hasSkipped = true;
                startTime = Run.FixedTimeStamp.now + warningDuration;
                if (StormController.shouldLog) SS2Log.Info("EntityStates.Events.Calm: Skipping to storm!!!");
            }

            Run.FixedTimeStamp warnTime = startTime - warningDuration;
            if (warnTime.hasPassed && !hasWarned)
            {
                hasWarned = true;
                stormController.SetSceneCombatDirectorsActive(false);
                EnqueueWarningText();
            }

            Run.FixedTimeStamp revealTime = startTime - hudRevealDuration;
            if (revealTime.hasPassed && !hasRevealed)
            {
                hasRevealed = true;
                stormController.SetBarActive(true);
            }

            if (isAuthority)
            {
                if (startTime.hasPassed)
                {
                    outer.SetNextState(new Storm { stormLevel = 1, lerpDuration = 15f });
                }
            }
        }

        private static float peacefulPlayerFraction = 0.32f;
        private static float peacefulTime = 12f;
        // if theres not much going on, start the storm a bit earlier
        // TODO: mess around with different conditions
        private bool ShouldSkip()
        {
            int peacefulPlayers = 0;
            foreach (var player in players)
            {
                if (player.lastDamageTime.timeSince >= peacefulTime)
                {
                    peacefulPlayers++;
                }
            }
            bool tooPeaceful = (float)peacefulPlayers / (float)players.Count >= peacefulPlayerFraction;

            return tooPeaceful;
        }
        private void OnServerDamageDealt(DamageReport damageReport)
        {
            for (int i = 0; i < players.Count; i++)
            {
                Player player = players[i];
                if (player.master)
                {
                    bool tookDamageFromEnemy = damageReport.victimMaster == player.master && damageReport.attacker && damageReport.attackerTeamIndex != damageReport.victimTeamIndex;
                    bool dealtDamageToEnemy = damageReport.attackerMaster == player.master && damageReport.victimTeamIndex != damageReport.attackerTeamIndex && damageReport.victimTeamIndex != TeamIndex.Neutral;
                    if (tookDamageFromEnemy || dealtDamageToEnemy)
                    {
                        player.lastDamageTime = Run.FixedTimeStamp.now;
                    }
                }
                players[i] = player;
            }
        }

        public void EnqueueWarningText()
        {
            hasWarned = true;
            GameplayEventTextController.EventTextRequest request = new GameplayEventTextController.EventTextRequest
            {
                eventToken = stormController.GetStartToken(),
                eventColor = textColor,
                textDuration = 6,
            };
            GameplayEventTextController.instance.EnqueueNewTextRequest(request, true);
        }

        private bool ShouldCharge()
        {
            bool shouldCharge = !TeleporterInteraction.instance;
            //shouldCharge |= TeleporterInteraction.instance && TeleporterInteraction.instance.isIdle; /////////////////////////////////////////////////////////////////////////////////////////////
            shouldCharge |= !stormController.hasStarted;
            return shouldCharge;
        }
    }

    // TODO: base storm state and inheritance and defined levels instead of this big stupid fuck storm state
    public class Storm : BaseWeatherState
    {
        private static float baseDuration = 80f;
        private static float durationVariance = 0.4f;

        // Storm elite spawning values
        private static int eliteDecayDuration = 45;
        private static int bossEliteLevel = 3;
        private static int eliteLevel = 2;
        private static float eliteChancePerExtraLevelCoefficient = 1.6f;
        private static float eliteChancePerSecond = 2f;
        private static float baseEliteChance = 0f;
        private static float maxEliteChanceInterval = 24f;
        private static float minEliteChanceInterval = 4f;
        private float currentEliteChance;
        private float eliteChanceStopwatch;
        private float eliteChanceInterval;

        // Ball lightning spawning values
        private static float ballSpawnAttemptInterval = 3f;
        private static float ballChancePerSecond = 0.2f;
        private static float ballMinSpawnDistance = 10f;
        private static float ballMaxSpawnDistance = 120f;

        private static float teleporterBallInitialSpawnTime = 45f;
        private static float teleporterBallSpawnInterval = 30f;
        private static float teleporterBallSpawnMaxDistance = 55f;

        private float ballSpawnStopwatch;

        // Monster wave values
        // refactor never..................
        private static float baseMonsterWaveDelay = 6f;
        private static float baseMonsterWaveCredits = 45f;
        private static float monsterWaveCreditsPerExtraLevel = 45f;
        private static float monsterWaveEliteChancePerExtraLevel = 33f;
        private static int maxMonsters = 6;
        private static float combatDirectorMonsterCreditSubtractionCoefficientNumberValue = 0.4f;
        private static float monsterGoldMultiplier = 0.5f;
        private static float monsterExpMultiplier = 0.2f;
        private float monsterWaveDelay;
        private bool hasSpawnedMonsterWave;

        // miniboss wave values
        private static float minibossWaveAnticipationTime = 8f;
        private static float minibossWaveInterval = 70f;
        private static float baseMinibossWaveCredits = 100f;
        private static int maxMinibossWaves = 4;
        private static int maxMinibossMonsters = 3;
        private static float minibossDirectorMonsterCreditSubtractionCoefficientNumberValue = 0.2f;
        private int minibossWavesSpawned;
        private float minibossWaveStopwatch;
        private static bool minibossDuringTeleporterEvent = true;

        public float lerpDuration;
        public int stormLevel;
        private bool isPermanent;

        private float duration;

        public override void OnSerialize(NetworkWriter writer)
        {
            writer.Write(this.stormLevel);
            writer.Write(this.lerpDuration);
            writer.Write(duration);
        }
        public override void OnDeserialize(NetworkReader reader)
        {
            this.stormLevel = reader.ReadInt32();
            this.lerpDuration = reader.ReadSingle();
            duration = reader.ReadSingle();
        }
        public override void OnEnter()
        {
            base.OnEnter();

            stormController.SetStormLevel(stormLevel); // ???????????????????????????? dude
            stormController.StartEffectIntensityLerp(stormLevel, lerpDuration);
            stormController.StartBarAnimation(stormLevel: stormLevel);
            stormController.SetBarActive(true); // in case we skipped calm

            

            isPermanent = stormController.IsPermanent && this.stormLevel >= stormController.MaxStormLevel;

            eliteChanceInterval = UnityEngine.Random.Range(minEliteChanceInterval, maxEliteChanceInterval);

            SetHooks();
            // jank but gotta disable directors after sethooks since we need CombatDirector.instancesList first
            stormController.SetSceneCombatDirectorsActive(false); // delay monster spawning until we spawn our wave. for dramatic effect.
            monsterWaveDelay = baseMonsterWaveDelay;
            if (stormLevel == 1) // im just stupid man
            {
                // storm1 wave spawns instantly since theres no weather bar animation
                monsterWaveDelay = 1;
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();

            if (stormController)
            {
                stormController.progressInCurrentLevel = fixedAge / duration;
            }

            if (NetworkServer.active)
            {
                ServerFixedUpdate();
            }
        }

        private void ServerFixedUpdate()
        {
            // spawn monster wave on a cinematic delay
            if (fixedAge >= monsterWaveDelay && !hasSpawnedMonsterWave)
            {
                hasSpawnedMonsterWave = true;
                stormController.SetSceneCombatDirectorsActive(true);
                float monsterCredit = baseMonsterWaveCredits + (monsterWaveCreditsPerExtraLevel * (stormLevel - 1));
                SpawnMonsterWave(monsterCredit);
            }

            // spawn miniboss waves, increasing in intensity over time, up to teleporter boss-ish level. only before tp (unles...)))
            bool canSpawnMiniboss = (minibossDuringTeleporterEvent || !TeleporterInteraction.instance || TeleporterInteraction.instance.isIdle);
            if (canSpawnMiniboss && stormLevel >= eliteLevel) /////////////////////////////////////////////////// split into separate states plz
            {
                minibossWaveStopwatch += Time.fixedDeltaTime;
                if (minibossWaveStopwatch >= minibossWaveInterval - minibossWaveAnticipationTime)
                {
                    stormController.SetSceneCombatDirectorsActive(false);
                }
                if (minibossWaveStopwatch >= minibossWaveInterval)
                {
                    minibossWaveStopwatch -= minibossWaveInterval;
                    minibossWavesSpawned++;

                    stormController.SetSceneCombatDirectorsActive(true);
                    //SpawnBall(null, ballMinSpawnDistance, ballMaxSpawnDistance); // too many balls

                    int i = Mathf.Min(minibossWavesSpawned, maxMinibossWaves);
                    float monsterCredit = i * baseMinibossWaveCredits * Mathf.Pow(Run.instance.compensatedDifficultyCoefficient, 0.5f);
                    SpawnMinibossWave(monsterCredit);
                }
            }


            // Update elite chance
            eliteChanceStopwatch -= Time.fixedDeltaTime;
            if (eliteChanceStopwatch <= 0)
            {
                // add elite chance according to current interval
                currentEliteChance += eliteChancePerSecond * eliteChanceInterval;
                if (currentEliteChance > 100) currentEliteChance = 100;

                // start new interval
                eliteChanceInterval = UnityEngine.Random.Range(minEliteChanceInterval, maxEliteChanceInterval);
                eliteChanceStopwatch += eliteChanceInterval;
            }

            // Update ball chance
            // guaranteed ball lightning spawns during upgraded tp event
            if (TeleporterUpgradeController.instance && TeleporterUpgradeController.instance.isStorm
                && TeleporterInteraction.instance && TeleporterInteraction.instance.isCharging
                && TeleporterInteraction.instance.bossGroup.combatSquad.defeatedServer == false)
            {
                ballSpawnStopwatch += Time.fixedDeltaTime;
                if (ballSpawnStopwatch >= teleporterBallInitialSpawnTime)
                {
                    ballSpawnStopwatch -= teleporterBallSpawnInterval;
                    SpawnBall(TeleporterInteraction.instance.transform, 0f, teleporterBallSpawnMaxDistance);
                }
            }
            else if (stormLevel >= eliteLevel) ///////////////////////////////////////////////////////////////////////////////////////////////////////////
            {
                ballSpawnStopwatch -= Time.fixedDeltaTime;
                if (ballSpawnStopwatch <= 0)
                {
                    ballSpawnStopwatch += ballSpawnAttemptInterval;

                    float percentChance = ballChancePerSecond * ballSpawnAttemptInterval * 0.01f;
                    if (stormController.ballRng.nextNormalizedFloat <= percentChance)
                    {
                        SpawnBall(null, ballMinSpawnDistance, ballMaxSpawnDistance);
                    }
                }
            }


            if (!isPermanent && fixedAge > duration && ShouldCharge())
            {
                if (stormLevel == stormController.MaxStormLevel && !stormController.IsPermanent)
                {
                    outer.SetNextState(new Calm());
                    return;
                }

                outer.SetNextState(new Storm { stormLevel = stormLevel + 1, lerpDuration = 8f });
                return;
            }
        }
        private bool ShouldCharge()
        {
            return true;

            bool shouldCharge = !TeleporterInteraction.instance;
            shouldCharge |= TeleporterInteraction.instance && TeleporterInteraction.instance.isIdle;
            return shouldCharge;
        }

        public override void ModifyNextState(EntityState nextState)
        {
            base.ModifyNextState(nextState);

            if (nextState is Storm stormState)
            {
                stormState.currentEliteChance = this.currentEliteChance;
                stormState.minibossWavesSpawned = minibossWavesSpawned;
            }
        }

        public override void OnExit()
        {
            stormController.SetSceneCombatDirectorsActive(true);
            UnsetHooks();

            base.OnExit();
        }

        // copy paste hell DONT CARE!! fuck you
        private void SpawnMinibossWave(float monsterCredit)
        {
            var monsterEncounterPrefab = SS2Assets.LoadAsset<GameObject>("StormMonsterEncounter", SS2Bundle.Events);
            if (monsterEncounterPrefab && NetworkServer.active)
            {
                if (monsterCredit > 0)
                {
                    GameObject monsterEncounter = GameObject.Instantiate(monsterEncounterPrefab, transform.position, Quaternion.identity);
                    NetworkServer.Spawn(monsterEncounter);
                    CombatDirector combatDirector = monsterEncounter.GetComponent<CombatDirector>();
                    if (combatDirector && Stage.instance)
                    {
                        DirectorCard monsterCard = SelectMonsterCard(monsterCredit, maxMinibossMonsters, 1, combatDirector.rng);
                        if (StormController.shouldLog) SS2Log.Info($"EntityStates.Events.Storm: Spawning {monsterCard.spawnCard.name} miniboss with {monsterCredit} credits");
                        ActivateMinibossDirector(combatDirector, monsterCredit, monsterCard);
                    }
                }
            }
        }
        private void ActivateMinibossDirector(CombatDirector director, float monsterCredit, DirectorCard directorCard)
        {
            director.goldRewardCoefficient = monsterGoldMultiplier;
            director.expRewardCoefficient = monsterExpMultiplier;

            director.enabled = true;
            director.monsterCredit += monsterCredit;
            director.maximumNumberOfSpawnsPerWaveOverride = maxMinibossMonsters;
            director.OverrideCurrentMonsterCard(directorCard);
            director.onSpawnedServer.AddListener(ModifyMinibossWave);
            director.monsterSpawnTimer = 0;

            if (DirectorCore.instance)
            {
                var coreDirectors = DirectorCore.instance.GetComponents<CombatDirector>();
                foreach (CombatDirector coreDirector in coreDirectors)
                {
                    coreDirector.monsterCredit -= monsterCredit * minibossDirectorMonsterCreditSubtractionCoefficientNumberValue;
                }
            }
        }
        private void ModifyMinibossWave(GameObject masterObject)
        {
            CreateStormElite(masterObject, eliteDecayDuration);
        }


        private void SpawnMonsterWave(float baseMonsterCredit)
        {
            var monsterEncounterPrefab = SS2Assets.LoadAsset<GameObject>("StormMonsterEncounter", SS2Bundle.Events);
            if (monsterEncounterPrefab && NetworkServer.active)
            {
                if (baseMonsterCredit > 0)
                {
                    GameObject monsterEncounter = GameObject.Instantiate(monsterEncounterPrefab, transform.position, Quaternion.identity);
                    NetworkServer.Spawn(monsterEncounter);
                    CombatDirector combatDirector = monsterEncounter.GetComponent<CombatDirector>();
                    if (combatDirector && Stage.instance)
                    {
                        float monsterCredit = baseMonsterCredit * Stage.instance.entryDifficultyCoefficient;
                        DirectorCard monsterCard = SelectMonsterCard(monsterCredit, maxMonsters, 1, combatDirector.rng);
                        if (StormController.shouldLog) SS2Log.Info($"EntityStates.Events.Storm: Spawning {monsterCard.spawnCard.name} wave with {monsterCredit} credits");
                        ActivateCombatDirector(combatDirector, monsterCredit, monsterCard);
                    }
                }
            }
        }
        private DirectorCard SelectMonsterCard(float monsterCredit, int maxMonsters, int minMonsters, Xoroshiro128Plus rng)
        {
            var args = new CombatShrineUtils.CreateReasonableDirectorCardSpawnListArgs
            {
                minimumToSpawn = minMonsters,
                maximumNumberToSpawnBeforeSkipping = maxMonsters,
                availableCredit = monsterCredit,
            };
            var weightedSelection = SS2Util.CreateReasonableDirectorCardSpawnList(args, stormController.monsterCards);
            if (weightedSelection.Count == 0)
            {
                return null;
            }
            return weightedSelection.Evaluate(rng.nextNormalizedFloat);
        }
        private void ActivateCombatDirector(CombatDirector director, float monsterCredit, DirectorCard directorCard)
        {
            //director.spawnEffectPrefab = SS2Assets.LoadAsset<GameObject>("StormMonsterEncounterSpawnEffect", SS2Bundle.Events);
            director.goldRewardCoefficient = monsterGoldMultiplier;
            director.expRewardCoefficient = monsterExpMultiplier;

            director.enabled = true;
            director.monsterCredit += monsterCredit;
            director.OverrideCurrentMonsterCard(directorCard);
            director.onSpawnedServer.AddListener(ModifyMonsterWave);
            director.monsterSpawnTimer = 0;

            if (DirectorCore.instance)
            {
                var coreDirectors = DirectorCore.instance.GetComponents<CombatDirector>();
                foreach (CombatDirector coreDirector in coreDirectors)
                {
                    coreDirector.monsterCredit -= monsterCredit * combatDirectorMonsterCreditSubtractionCoefficientNumberValue;
                }
            }
        }
        private void ModifyMonsterWave(GameObject masterObject)
        {
            int extraLevels = this.stormLevel - eliteLevel;
            float chance =  extraLevels * monsterWaveEliteChancePerExtraLevel;
            if (Util.CheckRoll(chance))
            {
                CreateStormElite(masterObject, eliteDecayDuration);
            }
        }


        private void SpawnBall(Transform target, float minDistance, float maxDistance)
        {
            if (!NetworkServer.active)
            {
                return;
            }
            Transform spawnTarget = target;
            DirectorPlacementRule.PlacementMode placementMode = spawnTarget ? DirectorPlacementRule.PlacementMode.Approximate : DirectorPlacementRule.PlacementMode.Random;

            if (!target)
            {
                // pick random player, then spawn randomly in a radius around it
                List<GameObject> playerBodyObjects = new List<GameObject>();
                foreach (PlayerCharacterMasterController player in PlayerCharacterMasterController._instances)
                {
                    if (player.master.hasBody)
                    {
                        playerBodyObjects.Add(player.master.GetBodyObject());
                    }
                }
                var playerBodyObject = stormController.ballRng.NextElementUniform(playerBodyObjects);
                if (playerBodyObject)
                {
                    spawnTarget = playerBodyObject.transform;
                    placementMode = DirectorPlacementRule.PlacementMode.Approximate;
                }
            }

            var ballSpawnCard = SS2Assets.LoadAsset<InteractableSpawnCard>("iscBallLightningPickup", SS2Bundle.Equipments);
            DirectorCore.instance.TrySpawnObject(new DirectorSpawnRequest(ballSpawnCard, new DirectorPlacementRule
            {
                minDistance = minDistance,
                maxDistance = maxDistance,
                placementMode = placementMode,
                spawnOnTarget = spawnTarget,
            }, stormController.ballRng));
        }


        // hooks go in the uggo corner
        #region Event Hooks

        private void SetHooks()
        {
            if (NetworkServer.active)
            {
                float variance = baseDuration * durationVariance;
                this.duration = stormController.timeRng.RangeFloat(baseDuration - variance, baseDuration + variance);

                // TODO: probably put these events into stormcontroller?
                CombatDirector bossDirector = TeleporterInteraction.instance?.bossDirector;
                if (bossDirector && stormLevel >= bossEliteLevel)
                {
                    if (TeleporterUpgradeController.instance && TeleporterInteraction.instance.isIdle) TeleporterUpgradeController.instance.UpgradeStorm(true);
                    bossDirector.onSpawnedServer.AddListener(ModifySpawnedBoss);
                }

                foreach (CombatDirector combatDirector in CombatDirector.instancesList)
                {
                    if (combatDirector != bossDirector)
                        combatDirector.onSpawnedServer.AddListener(ModifySpawnedMasters);
                }

                CharacterBody.onBodyStartGlobal += BuffEnemy;
                SetBuffCountGlobal(stormLevel);
            }

            TeleporterInteraction.onTeleporterChargedGlobal += OnTeleporterChargedGlobal;
        }

        private void UnsetHooks()
        {
            CharacterBody.onBodyStartGlobal -= BuffEnemy;
            TeleporterInteraction.onTeleporterChargedGlobal -= OnTeleporterChargedGlobal;
            if (NetworkServer.active)
            {
                stormController.SetSceneCombatDirectorsActive(true);

                // removelistener makes it so we cant add it back in the next state's onenter. (wtf?????)
                CombatDirector bossDirector = TeleporterInteraction.instance?.bossDirector;
                if (bossDirector && stormLevel >= bossEliteLevel)
                {
                    bossDirector.onSpawnedServer.RemoveListener(ModifySpawnedBoss);
                }
                if (!stormController.IsPermanent)
                {
                    foreach (CombatDirector combatDirector in CombatDirector.instancesList)
                    {
                        if (combatDirector != bossDirector)
                            combatDirector.onSpawnedServer.RemoveListener(ModifySpawnedMasters);
                    }
                }
            }
        }
        private void OnTeleporterChargedGlobal(TeleporterInteraction _)
        {
            this.outer.SetNextState(new Calm());
        }

        private void ModifySpawnedMasters(GameObject masterObject)
        {
            int extraLevels = this.stormLevel - eliteLevel;
            float chance = baseEliteChance + currentEliteChance * (1 + extraLevels * eliteChancePerExtraLevelCoefficient);
            if (Util.CheckRoll(chance))
            {
                currentEliteChance /= 2f;
                CreateStormElite(masterObject, eliteDecayDuration);
            }
        }
        private void ModifySpawnedBoss(GameObject masterObject)
        {
            CreateStormElite(masterObject);
            GameObject bodyObject = masterObject.GetComponent<CharacterMaster>().GetBodyObject();
            if (bodyObject)
            {
                bodyObject.AddComponent<OnBossKilled>();
            }
        }
        private void CreateStormElite(GameObject masterObject, int decayTime = -1)
        {
            CharacterMaster master = masterObject.GetComponent<CharacterMaster>();
            if (master.inventory.currentEquipmentIndex == SS2Content.Equipments.AffixEmpyrean.equipmentIndex) return;
            master.inventory.GiveItemPermanent(SS2Content.Items.AffixStorm);
            if (decayTime > 0)
            {
                master.inventory.GiveItemPermanent(RoR2Content.Items.HealthDecay, decayTime);
            }
            GameObject bodyObject = master.GetBodyObject();
            if (bodyObject)
            {
                EntityStateMachine bodyMachine = EntityStateMachine.FindByCustomName(bodyObject, "Body");
                bodyMachine.initialStateType = new SerializableEntityStateType(typeof(AffixStorm.SpawnState));
            }
        }

        private void BuffEnemy(CharacterBody body)
        {
            if (!NetworkServer.active)
                return;
            var team = body.teamComponent.teamIndex;
            var mask = TeamMask.GetEnemyTeams(TeamIndex.Player);
            mask.RemoveTeam(TeamIndex.Neutral);
            if (mask.HasTeam(team) && !body.bodyFlags.HasFlag(CharacterBody.BodyFlags.Masterless))
            {
                body.SetBuffCount(SS2Content.Buffs.BuffStorm.buffIndex, stormLevel);
            }
        }

        // am i just stupid? where the fuck is the event
        private class OnBossKilled : MonoBehaviour, IOnKilledServerReceiver
        {
            public void OnKilledServer(DamageReport damageReport)
            {
                PickupIndex pickupIndex = StormController.dropTable.GenerateDrop(StormController.instance.treasureRng);
                if (pickupIndex != PickupIndex.none)
                {
                    PickupDropletController.CreatePickupDroplet(pickupIndex, damageReport.victimBody.corePosition, Vector3.up * 20f);
                }
            }
        }
        #endregion
    }
}
