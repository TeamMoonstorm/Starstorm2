using System.Collections.Generic;
using UnityEngine;
using RoR2;
using HG;
using MSU;
using SS2.Interactables;
using Starstorm2.Components;
using UnityEngine.Networking;
namespace EntityStates.CloneDrone
{
    public class CloneDroneSearch : BaseSkillState
    {
        private static float duration = 0.2f;
        private static float radius = 28f;
        private static float itemSearchRadius = 6f;
        public static string muzzleString = "Muzzle";
        public static GameObject blastEffect;
        private ChildLocator childLocator;
        private SphereSearch sphereSearch;
        private GenericPickupController gpc;
        private CloneDroneClonedPickups clonedPickupChecker;

        public override void OnEnter()
        {
            base.OnEnter();
            //Animator = GetModelAnimator(); does this thing even need an animator?
            childLocator = GetModelChildLocator();
            clonedPickupChecker = gameObject.GetComponent<CloneDroneClonedPickups>();

            if (NetworkServer.active)
            {
                sphereSearch = new SphereSearch();
                sphereSearch.origin = transform.position;
                sphereSearch.mask = LayerIndex.pickups.mask;
                sphereSearch.queryTriggerInteraction = QueryTriggerInteraction.Collide;
                sphereSearch.radius = itemSearchRadius;
                Search();
            }
            
            //this doesn't work - intent is to prevent player from cloning the new clone.
            //unsure how to implement.
            //suffering.

            //looking back on this months later ... wtf was bro on about.
            //shit.
        }

        private List<CharacterBody> GetAlliesInRadius(Vector3 position, float radius)
        {
            List<CharacterBody> alliesInRadius = new List<CharacterBody>();
            List<CharacterBody> playersInRadius = new List<CharacterBody>();
            bool anyAllyPlayerControlled = false;
            foreach (var teamMember in TeamComponent.GetTeamMembers(teamComponent.teamIndex))
            {
                if (teamMember)
                {
                    if (teamMember.body.isPlayerControlled)
                    {
                        anyAllyPlayerControlled = true;
                    }
                    Vector3 between = teamMember.transform.position - position;
                    if (between.sqrMagnitude <= radius * radius)
                    {
                        alliesInRadius.Add(teamMember.body);
                        if (teamMember.body.isPlayerControlled)
                        {
                            playersInRadius.Add(teamMember.body);
                        }
                    }
                }
            }
            if (anyAllyPlayerControlled)
            {
                return playersInRadius;
            }
            else
            {
                return alliesInRadius;
            }
        }
        public int OrderByDistance(CharacterBody a, CharacterBody b)
        {
            Vector3 between1 = a.transform.position - transform.position;
            Vector3 between2 = b.transform.position - transform.position;
            return between1.sqrMagnitude.CompareTo(between2.sqrMagnitude);
        }

        private void Search()
        {
            var alliesToCheck = GetAlliesInRadius(transform.position, radius);
            alliesToCheck.Sort(new System.Comparison<CharacterBody>(OrderByDistance));
            GameObject closestObject = null;
            for (int i = 0; i < alliesToCheck.Count; i++)
            {
                CharacterBody ally = alliesToCheck[i];
                if (!ally)
                {
                    continue;
                }
                List<Collider> list = CollectionPool<Collider, List<Collider>>.RentCollection();
                sphereSearch.mask = LayerIndex.CommonMasks.interactable;
                sphereSearch.origin = ally.transform.position;
                sphereSearch.radius = ally.radius + itemSearchRadius;
                sphereSearch.ClearCandidates();
                sphereSearch.RefreshCandidates();
                sphereSearch.FilterCandidatesByColliderEntities();
                sphereSearch.OrderCandidatesByDistance();
                sphereSearch.FilterCandidatesByDistinctColliderEntities();
                sphereSearch.GetColliders(list);
                var objectList = new List<GameObject>();

                foreach (Collider c in list)
                {
                    GameObject obj = c.transform.root.gameObject;
                    objectList.Add(obj);
                }

                foreach (GameObject obj in objectList)
                {
                    //bypass non-items
                    var tempGPC = obj.GetComponent<GenericPickupController>();
                    if (tempGPC && !tempGPC.Duplicated && !tempGPC._pickupState.isRental && !tempGPC._pickupState.isTempItem && (IsWhitelistTier(tempGPC._pickupState.pickupIndex.pickupDef) || tempGPC._pickupState.pickupIndex.pickupDef.equipmentIndex != EquipmentIndex.None) && clonedPickupChecker.CanBeCloned(tempGPC.gameObject))
                    {
                        float distance = Vector3.Distance(transform.position, obj.transform.position);
                        //if no closest object or obj is closer than old closest object
                        if (!closestObject || distance < Vector3.Distance(transform.position, closestObject.transform.position))
                        {
                            closestObject = obj;
                        }
                    }
                }
            }
            

            if (closestObject)
            {
                gpc = closestObject.GetComponent<GenericPickupController>();
                Clone();
            }
            else
                outer.SetNextStateToMain();
        }

        private bool IsWhitelistTier(PickupDef pickupDef)
        {
            if (pickupDef == null)
                return false;

            return pickupDef.itemTier == ItemTier.Tier1 || 
                   pickupDef.itemTier == ItemTier.Tier2 || 
                   pickupDef.itemTier == ItemTier.Tier3 || 
                   pickupDef.itemTier == ItemTier.Boss || 
                   pickupDef.itemTier == ItemTier.VoidTier1 || 
                   pickupDef.itemTier == ItemTier.VoidTier2 || 
                   pickupDef.itemTier == ItemTier.VoidTier3 || 
                   pickupDef.itemTier == ItemTier.VoidBoss || 
                   pickupDef.itemTier == ItemTier.Cursed || 
                   pickupDef.itemTier == ItemTier.Hex || 
                   pickupDef.itemTier == ItemTier.FoodTier;
        }

        public override void OnExit()
        {
            base.OnExit();
        }

        private void Clone()
        {
            CloneDroneCook nextState = new CloneDroneCook();
            nextState.target = gpc.gameObject;
            outer.SetNextState(nextState); 
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (isAuthority && fixedAge >= duration)
                outer.SetNextStateToMain();
        }
        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Frozen;
        }
    }
}
