using System;
using RoR2;
using UnityEngine;
using UnityEngine.Networking;
using System.Collections.Generic;
using Grumpy;
using SS2.Items;
namespace SS2.Components
{
    public class StickyOverloaderController : NetworkBehaviour
    {
        public static void TrySpawnBomb(CharacterBody victimBody, CharacterBody attackerBody)
        {
            // The victim can die while the vine orb is in flight; nothing left to stick to
            if (!victimBody) return;

            var goop = GameObject.Instantiate(SS2Assets.LoadAsset<GameObject>("StickyOverloaderBomb", SS2Bundle.Items), victimBody.corePosition, Quaternion.identity);
            StickyOverloaderController bomba = goop.GetComponent<StickyOverloaderController>();
            bomba.TrySticking(victimBody, attackerBody);
            NetworkServer.Spawn(goop);  
        }

        public Transform indicator;
        public Animator animator;
        public GameObject explosionEffectPrefab;
        public GameObject impactEffectPrefab;
        public Rigidbody rigidbody;
        private int buffCount;

        private bool hasExploded;
        private float blastRadius;
        private float oldRadius;
        private AnimationCurve sizeCurve;
        private float scaleStopwatch;
        private float scaleDuration = 1f;
        private float detonationTimer = 1f;

        [SyncVar]
        private GameObject victim;
        [SyncVar]
        private Quaternion localRotation;
        [SyncVar]
        private Vector3 localPosition;
        [SyncVar]
        private sbyte stuckHurtboxIndex = -1;
        private Transform stuckTransform;
        [SyncVar]
        private int itemStacks;
        private CharacterBody stuckBody
        {
            get
            {
                if(!_stuckBody && victim)
                {
                    _stuckBody = victim.GetComponent<CharacterBody>();
                   
                }
                return _stuckBody;
            }
            set => _stuckBody = value;
        }
        private CharacterBody _stuckBody;
        public GameObject owner { get; private set; }
        private TeamIndex teamIndex;
        private float baseDamage;
        private bool crit;

        private Renderer indicatorRenderer;
        private MaterialPropertyBlock _propBlock;
        private Material[] materials;
        public void TrySticking(CharacterBody victimBody, CharacterBody attackerBody)
        {
            if (!NetworkServer.active) return;

            // origin of raycast is a hemisphere above body coreposition
            // raycast to body coreposition
            this.owner = attackerBody.gameObject;
            this.teamIndex = attackerBody.teamComponent.teamIndex;
            this.baseDamage = attackerBody.damage;
            this.crit = attackerBody.RollCrit();
            this.itemStacks = attackerBody.inventory ? attackerBody.inventory.GetItemCount(SS2Content.Items.StickyOverloader) : 1; 
            Vector3 origin = UnityEngine.Random.onUnitSphere * victimBody.radius * 2f;
            origin.y = Mathf.Abs(origin.y);
            origin += victimBody.corePosition;
            var hits = Physics.RaycastAll(origin, victimBody.corePosition - origin, Mathf.Infinity, LayerIndex.entityPrecise.mask);
            for(int i = 0; i < hits.Length; i++)
            {
                HurtBox hurtbox = hits[i].collider.GetComponent<HurtBox>();
                if(hurtbox && hurtbox.healthComponent.body == victimBody)
                {
                    stuckHurtboxIndex = (sbyte)hurtbox.indexInGroup;
                    localRotation = Quaternion.LookRotation(hurtbox.transform.position - hits[i].point);
                    localPosition = hurtbox.transform.InverseTransformPoint(hits[i].point);
                    victim = victimBody.gameObject;
                    stuckBody = victimBody;
                    return;
                }
            }
            SS2Log.Info("StickyOverloaderController.TrySticking: Raycast failed");
            stuckHurtboxIndex = 0;
            localRotation = Quaternion.LookRotation(origin - victimBody.corePosition);
            localPosition = Vector3.zero;
            victim = victimBody.gameObject;
            stuckBody = victimBody;
        }
        private void Start()
        {
            sizeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
            buffCount = stuckBody.GetBuffCount(SS2Content.Buffs.BuffStickyOverloader);
            rigidbody = base.GetComponent<Rigidbody>();        
            //victimsToInstances.Add(stuckBody, this); // im so fuckig stupdi man
            indicator.transform.SetParent(null); // :/
            indicatorRenderer = indicator.GetComponentInChildren<Renderer>();
            this.materials = indicatorRenderer.materials;
            SetBuffCount(buffCount);
        }

        private void OnEnable()
        {
            InstanceTracker.Add(this);
        }
        private void OnDisable()
        {
            InstanceTracker.Remove(this);
        }
        private void OnDestroy()
        {
            // indicator gets unparented in Start and isn't networked, so everyone has to clean up their own
            if (indicator) Destroy(indicator.gameObject);
        }
        private void FixedUpdate()
        {
            if(stuckBody)
            {
                int count = stuckBody.GetBuffCount(SS2Content.Buffs.BuffStickyOverloader);
                if (buffCount != count)
                {
                    SetBuffCount(count);
                }
            }     
            detonationTimer -= Time.fixedDeltaTime;
            if(detonationTimer <= 0f)
            {
                FireBlast();
            }
        }

        private void Update()
        {
            scaleStopwatch += Time.deltaTime;
            
            if(!stuckTransform && stuckBody)
            {
                // Bodies whose model is gone have no HurtBoxGroup; with no hurtbox the bomb just falls
                HurtBox[] hurtBoxes = stuckBody.hurtBoxGroup ? stuckBody.hurtBoxGroup.hurtBoxes : null;
                HurtBox hurtBox = hurtBoxes != null && stuckHurtboxIndex >= 0 && stuckHurtboxIndex < hurtBoxes.Length ? hurtBoxes[stuckHurtboxIndex] : null;
                stuckTransform = hurtBox ? hurtBox.transform : null;
            }
            bool hasStuckTransform = stuckTransform;
            if(hasStuckTransform)
            {
                base.transform.SetPositionAndRotation(this.stuckTransform.TransformPoint(this.localPosition), this.stuckTransform.rotation * this.localRotation);               
            }
            if (this.rigidbody.isKinematic != hasStuckTransform)
            {
                if (hasStuckTransform)
                {
                    this.rigidbody.detectCollisions = false;
                    this.rigidbody.collisionDetectionMode = CollisionDetectionMode.Discrete;
                    this.rigidbody.isKinematic = true;
                }
                else
                {
                    this.rigidbody.detectCollisions = true;
                    this.rigidbody.isKinematic = false;
                    this.rigidbody.collisionDetectionMode = CollisionDetectionMode.Continuous;
                }
            }

            if (indicator)
            {
                float t = Mathf.Clamp01(scaleStopwatch / scaleDuration);
                float scale = (sizeCurve.Evaluate(t) * (blastRadius - oldRadius)) + oldRadius;
                indicator.localScale = Vector3.one * scale;
                indicator.position = base.transform.position;
            }
        }
        private void SetBuffCount(int count)
        {
            if(count > buffCount)
            {
                detonationTimer = 1f;
            }
            buffCount = count;
            scaleStopwatch = 0;
            if(indicator)
            {
                oldRadius = blastRadius;
                blastRadius = count * StickyOverloader.blastRadius;// (StickyOverloader.blastRadius + StickyOverloader.blastRadiusPerStack * (itemStacks - 1));
            }
            if(animator)
            {
                animator.SetFloat("intensity", count / (float)(StickyOverloader.maxStacks + StickyOverloader.maxStacksPerStack * (itemStacks - 1)));
            }
            float a1 = Util.Remap(count, 0, 25, 0f, 1);
            float a2 = Util.Remap(count, 0, 25, .45f, 1);
            this._propBlock = new MaterialPropertyBlock();
            this.indicatorRenderer.GetPropertyBlock(this._propBlock, 0);
            this._propBlock.SetFloat("_ExternalAlpha", Mathf.Clamp01(a1));
            this.indicatorRenderer.SetPropertyBlock(this._propBlock, 0);
            this._propBlock = new MaterialPropertyBlock();
            this.indicatorRenderer.GetPropertyBlock(this._propBlock, 1);
            this._propBlock.SetFloat("_ExternalAlpha", Mathf.Clamp01(a2));
            this.indicatorRenderer.SetPropertyBlock(this._propBlock, 1); // iterating wasnt wokring idk
        }

        private void FireBlast()
        {
            if(NetworkServer.active && !hasExploded)
            {
                hasExploded = true;          
                EffectManager.SpawnEffect(explosionEffectPrefab, new EffectData
                {
                    origin = base.transform.position,
                    rotation = base.transform.rotation,
                    scale = blastRadius,
                }, true);
                new BlastAttack
                {
                    attacker = owner,
                    inflictor = base.gameObject,
                    attackerFiltering = AttackerFiltering.Default,
                    position = base.transform.position,
                    teamIndex = teamIndex,
                    radius = blastRadius,
                    baseDamage = baseDamage * (StickyOverloader.damageCoefficient + StickyOverloader.damageCoefficientPerStack * (itemStacks - 1)) * buffCount,
                    damageType = DamageType.Generic,
                    crit = crit,
                    procCoefficient = 1f,
                    procChainMask = default(ProcChainMask),
                    baseForce = 600f,
                    damageColorIndex = DamageColorIndex.Item,
                    falloffModel = BlastAttack.FalloffModel.Linear,
                    losType = BlastAttack.LoSType.NearestHit,
                    impactEffect = EffectCatalog.FindEffectIndexFromPrefab(impactEffectPrefab),
                }.Fire();
                if(stuckBody)
                    stuckBody.SetBuffCount(SS2Content.Buffs.BuffStickyOverloader.buffIndex, 0);
            }

            if (NetworkServer.active)
                NetworkServer.Destroy(gameObject);
        }
    }
}
