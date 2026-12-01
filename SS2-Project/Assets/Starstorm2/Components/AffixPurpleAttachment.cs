using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using AK.Wwise;
using KinematicCharacterController;
using RoR2.Projectile;
using UnityEngine;
using UnityEngine.Networking;
using RoR2;

namespace SS2
{
    // copied AffixBeadAttachment since it got some extra logic to avoid clipping
    public class AffixPurpleAttachment : MonoBehaviour, INetworkedBodyAttachmentListener
    {
        [Header("Affix Properties")]
        private static float cooldownAfterFiring = 15f;
        private static float offsetAboveCharacterBody = 2f;
        private static float initialCooldown = 5f;

        [Header("Projectile Parameters")]
        public GameObject projectilePrefab;
        private static float damageCoefficient = 0.5f;
        private static float force = 0f;
        private static float chargeDuration = 2.5f;
        private static float speedOverride = 12f;
        private static float targetSearchDistance = 32f;
        private static float targetSearchInterval = 0.25f;
        private static float maxTargetRotation = 180f;

        [Header("VFX")]
        public GameObject modelPrefab;
        public GameObject projectileLaunchVFX;

        private GameObject modelObject;
        private Vector3 modelLocalPosition;
        private Transform modelParent;
        private NetworkedBodyAttachment networkedBodyAttachment;
        private SphereSearch sphereSearch;
        private HurtBox target;
        private int prelaunchChildIndex = -1;
        private float cooldownTimer;
        private float initialCooldownTimer;
        private float fireDelayTimer;
        private float searchStopwatch;
        private bool shouldFireProjectile;

        private void Start()
        {
            sphereSearch = new SphereSearch();
        }
        private void OnEnable()
        {
            fireDelayTimer = chargeDuration;
        }
        private void FixedUpdate()
        {
            if (networkedBodyAttachment == null)
            {
                return;
            }
            if (initialCooldownTimer > 0f)
            {
                initialCooldownTimer -= Time.fixedDeltaTime;
                if (initialCooldownTimer <= 0f)
                {
                    Initialize();
                }
                return;
            }
            cooldownTimer -= Time.fixedDeltaTime;
            if (cooldownTimer < 0f && !modelObject.activeSelf)
            {
                SetModelActive(true);
                fireDelayTimer = chargeDuration;
            }

            if (cooldownTimer <= 0f)
            {
                searchStopwatch -= Time.fixedDeltaTime;
                if (searchStopwatch <= 0f && !target)
                {
                    searchStopwatch += targetSearchInterval;

                    target = SearchForTarget();
                    if (target != null)
                    {
                        shouldFireProjectile = true;
                    }
                }

                if (shouldFireProjectile)
                {
                    fireDelayTimer -= Time.fixedDeltaTime;
                    if (fireDelayTimer <= 0f)
                    {
                        SetModelActive(false);
                        FireProjectile();
                        shouldFireProjectile = false;
                        cooldownTimer = cooldownAfterFiring;
                        fireDelayTimer = chargeDuration;
                    }
                }
            }
        }

        private void Update()
        {
            if (modelObject)
            {
                modelObject.transform.localPosition = this.modelParent.transform.position + modelLocalPosition;
            }
        }

        private void OnDestroy()
        {
            if (modelObject != null)
            {
                UnityEngine.Object.Destroy(modelObject);
            }
        }
        private void Initialize()
        {
            if (initialCooldownTimer > 0f)
            {
                return;
            }
            if (modelObject == null)
            {
                modelObject = UnityEngine.Object.Instantiate<GameObject>(modelPrefab);
                string attachedBodyChildName = "Root";
                ChildLocator childLocator = null;
                ModelLocator modelLocator;
                Transform transform;
                if (networkedBodyAttachment.attachedBody.TryGetComponent<ModelLocator>(out modelLocator) && modelLocator.modelTransform && modelLocator.modelTransform.TryGetComponent<ChildLocator>(out childLocator) && childLocator.TryFindChild("BeadProjectileRoot", out transform))
                {
                    attachedBodyChildName = "BeadProjectileRoot";
                }
                ParentObjectToBody(modelObject, attachedBodyChildName);
            }
        }

        private void ParentObjectToBody(GameObject modelObject, string attachedBodyChildName)
        {
            if (networkedBodyAttachment == null || networkedBodyAttachment.attachedBody == null)
            {
                return;
            }
            CharacterBody attachedBody = networkedBodyAttachment.attachedBody;
            Transform modelParent = attachedBody.transform;
            ModelLocator modelLocator = attachedBody.GetComponent<ModelLocator>();
            if (modelLocator == null || modelLocator.modelTransform == null)
            {
                return;
            }
            modelParent = modelLocator.transform;
            ChildLocator childLocator = (modelLocator.modelTransform != null) ? modelLocator.modelTransform.GetComponent<ChildLocator>() : null;
            if (childLocator == null)
            {
                return;
            }
            Transform attachedBodyChild = childLocator.FindChild(attachedBodyChildName);
            Transform healthBarOrigin = childLocator.FindChild("HealthBarOrigin");
            Vector3 localPosition = new Vector3(0f, offsetAboveCharacterBody, 0f);
            if (attachedBodyChild != null)
            {
                modelParent = attachedBodyChild;
                prelaunchChildIndex = childLocator.FindChildIndex(attachedBodyChild);
            }
            if (healthBarOrigin != null && attachedBodyChildName == "Root")
            {
                modelParent = healthBarOrigin;
                prelaunchChildIndex = childLocator.FindChildIndex(healthBarOrigin);
            }
            else
            {
                Transform head = childLocator.FindChild("Head");
                if (head != null)
                {
                    Vector3 vector = head.position - modelParent.position;
                    float num = 3f;
                    if (vector.x * vector.x <= num && vector.z * vector.z <= num)
                    {
                        KinematicCharacterMotor kinematicCharacterMotor;
                        if (attachedBody.TryGetComponent<KinematicCharacterMotor>(out kinematicCharacterMotor))
                        {
                            localPosition.y += kinematicCharacterMotor.Capsule.radius;
                        }
                        else
                        {
                            localPosition.y += vector.y;
                        }
                    }
                }
            }

            this.modelParent = modelParent;
            this.modelLocalPosition = localPosition;
            modelObject.transform.localPosition = modelParent.transform.position + localPosition;
        }

        private HurtBox SearchForTarget()
        {
            HurtBox target = null;

            CharacterBody attachedBody = networkedBodyAttachment.attachedBody;
            sphereSearch.radius = targetSearchDistance;
            sphereSearch.origin = attachedBody.corePosition;
            sphereSearch.mask = LayerIndex.entityPrecise.mask;
            sphereSearch.RefreshCandidates();
            TeamMask mask = TeamMask.allButNeutral;
            mask.RemoveTeam(attachedBody.teamComponent.teamIndex);
            sphereSearch.FilterCandidatesByHurtBoxTeam(mask);
            sphereSearch.FilterCandidatesByDistinctHurtBoxEntities();
            HurtBox[] hurtBoxes = sphereSearch.GetHurtBoxes();
            if (hurtBoxes.Length > 0)
            {
                int targetIndex = UnityEngine.Random.Range(0, hurtBoxes.Length - 1);
                HurtBox hurtBox = hurtBoxes[targetIndex];
                if (hurtBox)
                {
                    target = hurtBox;
                }
            }
            return target;
        }
        private void FireProjectile()
        {
            if (!NetworkServer.active)
            {
                return;
            }
            CharacterBody attachedBody = networkedBodyAttachment.attachedBody;
            Vector3 forward = attachedBody.characterDirection ? attachedBody.characterDirection.forward : attachedBody.transform.forward;
            
            if (target)
            {
                Vector3 between = target.transform.position - modelObject.transform.position;
                forward = Vector3.RotateTowards(forward, between, Mathf.Deg2Rad * maxTargetRotation, 0f);
            }

            if (projectileLaunchVFX)
            {
                EffectData effectData = new EffectData
                {
                    origin = modelObject.transform.position
                };
                EffectManager.SpawnEffect(projectileLaunchVFX, effectData, true);
            }
            float damage = networkedBodyAttachment.attachedBody.damage * damageCoefficient;

            FireProjectileInfo info = new FireProjectileInfo
            {
                projectilePrefab = projectilePrefab,
                position = modelObject.transform.position,
                rotation = Util.QuaternionSafeLookRotation(forward),
                owner = attachedBody.gameObject,
                damage = damage,
                force = force,
                crit = attachedBody.RollCrit(),
                damageColorIndex = DamageColorIndex.Default,
                target = target ? target.healthComponent.gameObject : null,
                speedOverride = speedOverride,
            };
            ProjectileManager.instance.FireProjectile(info);

            target = null;
        }

        private void SetModelActive(bool isActive)
        {
            modelObject.SetActive(isActive);
        }

        public void OnAttachedBodyDiscovered(NetworkedBodyAttachment networkedBodyAttachment, CharacterBody attachedBody)
        {
            this.networkedBodyAttachment = networkedBodyAttachment;
            initialCooldownTimer = initialCooldown;
        }
        
    }
}
