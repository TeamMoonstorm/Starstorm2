using System;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using RoR2;
using RoR2.Achievements;
using UnityEngine.SceneManagement;
using UnityEngine;
using MSU;
using SS2.Components;

namespace SS2.Unlocks.Chirr
{
    public sealed class ChirrIsopodAchievement : BaseAchievement
    {
        private static BodyIndex lemurianBruiserBodyIndex;
        private const float requirement = 9f;
        private GrabController chirrGrabController;
        private float timer;
        
        public override void OnBodyRequirementMet()
        {
            base.OnBodyRequirementMet();
            lemurianBruiserBodyIndex = BodyCatalog.FindBodyIndex("LemurianBruiserBody");
            
            chirrGrabController = localUser.cachedBody.GetComponent<GrabController>();
            chirrGrabController.onVictimGrabbedGlobal += ChirrGrabControllerOnonVictimGrabbed;
            chirrGrabController.onVictimReleasedGlobal += ChirrGrabControllerOnonVictimReleased;
        }

        public override void OnBodyRequirementBroken()
        {
            base.OnBodyRequirementBroken();
            RoR2Application.onFixedUpdate -= CheckGrounded;
        }

        private void ChirrGrabControllerOnonVictimReleased(GameObject bodyObj)
        {
            RoR2Application.onFixedUpdate -= CheckGrounded;
        }

        private void ChirrGrabControllerOnonVictimGrabbed(GameObject bodyObj)
        {
            CharacterBody grabbedBody = bodyObj?.AsValidOrNull()?.GetComponent<CharacterBody>();
            
            if (!grabbedBody.AsValidOrNull()) return;
            if (grabbedBody.bodyIndex != lemurianBruiserBodyIndex) return;

            timer = 0f;
            RoR2Application.onFixedUpdate += CheckGrounded;
        }

        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex("ChirrBody");
        }
        
        private void CheckGrounded()
        {
            timer += Time.fixedDeltaTime;
            if(timer >= requirement)
                Grant();
        }
    }   
}