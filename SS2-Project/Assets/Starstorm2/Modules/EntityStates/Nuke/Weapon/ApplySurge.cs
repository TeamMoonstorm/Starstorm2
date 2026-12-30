using RoR2;
using SS2;
using UnityEngine;
using UnityEngine.Networking;

namespace EntityStates.Nuke
{
    //Apply surge buff and damage nearby enemies.
    public class ApplySurge : GenericCharacterMain
    {
        public static float baseDuration;

        [SerializeField]
        public float impactRadius = 5f;
        [SerializeField]
        public float impactDamage = 3f;

        private float _duration;
        public override void OnEnter()
        {
            base.OnEnter();
            _duration = baseDuration / attackSpeedStat;
            PlayAnimation("UpperBody, Override", "ApplySurge", "applySurge.playbackRate", _duration);

            if (NetworkServer.active)
            {
                characterBody.AddTimedBuff(SS2Content.Buffs.bdNukeSpecial, 10f);
            }

            if (isAuthority)
            {
                new BlastAttack
                {
                    attacker = gameObject,
                    attackerFiltering = AttackerFiltering.NeverHitSelf,
                    baseDamage = damageStat * impactDamage,
                    bonusForce = Vector3.up,
                    crit = RollCrit(),
                    damageType = DamageTypeCombo.GenericSpecial,
                    falloffModel = BlastAttack.FalloffModel.None,
                    position = characterBody.footPosition,
                    procCoefficient = 0.1f,
                    radius = impactRadius,
                    teamIndex = teamComponent.teamIndex,
                }.Fire();
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if(fixedAge > _duration)
            {
                outer.SetNextStateToMain();
            }
        }
    }
}