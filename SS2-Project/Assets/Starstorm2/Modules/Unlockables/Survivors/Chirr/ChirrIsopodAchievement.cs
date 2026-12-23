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
        private bool addedListener;
        
        public override void OnBodyRequirementMet()
        {
            base.OnBodyRequirementMet();
            lemurianBruiserBodyIndex = BodyCatalog.FindBodyIndex("LemurianBruiserBody");
            
            chirrGrabController = localUser.cachedBody.GetComponent<GrabController>();
            chirrGrabController.onVictimGrabbedGlobal += ChirrGrabControllerOnVictimGrabbed; // onVictimGrabbedGlobal runs twice on server ,.,. fix properly later, dont want to introduce unforseen consequences while trying to fix,..,
            chirrGrabController.onVictimReleasedGlobal += ChirrGrabControllerOnVictimReleased;
        }

        public override void OnBodyRequirementBroken()
        {
            base.OnBodyRequirementBroken();
            RoR2Application.onFixedUpdate -= CheckGrounded;
            addedListener = false;
        }

        private void ChirrGrabControllerOnVictimReleased(GameObject bodyObj)
        {
            RoR2Application.onFixedUpdate -= CheckGrounded;
            addedListener = false;
        }

        private void ChirrGrabControllerOnVictimGrabbed(GameObject bodyObj)
        {
            CharacterBody grabbedBody = bodyObj?.AsValidOrNull()?.GetComponent<CharacterBody>();
            
            if (!grabbedBody.AsValidOrNull()) return;
            if (grabbedBody.bodyIndex != lemurianBruiserBodyIndex) return;

            if (!addedListener)
            {
                RoR2Application.onFixedUpdate += CheckGrounded;
                addedListener = true;
                timer = 0f;
            }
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