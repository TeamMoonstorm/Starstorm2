using System.Collections.Generic;
using RoR2;
using RoR2.Achievements;
using MSU;

namespace SS2.Unlocks.Chirr
{
    public sealed class ChirrOrchidAchievement : BaseAchievement
    {
        public override void OnBodyRequirementMet()
        {
            base.OnBodyRequirementMet();
            base.SetServerTracked(true);
        }
        public override void OnBodyRequirementBroken()
        {
            base.OnBodyRequirementBroken();
            base.SetServerTracked(false);
        }
        
        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex("ChirrBody");
        }
        
        private class ChirrOrchidServerAchievement : BaseServerAchievement
        {
            private bool failed;
            private List<CharacterMaster> bossGroupMasters = new();
            
            public override void OnInstall()
            {
                base.OnInstall();
                BossGroup.onBossGroupStartServer += BossGroupOnBossGroupStartServer;
            }

            private void BossGroupOnBossGroupStartServer(BossGroup bossGroup)
            {
                failed = false;
                bossGroupMasters = new List<CharacterMaster>();
                foreach (var master in bossGroup.combatSquad.membersList)
                {
                    bossGroupMasters.Add(master);
                }

                bossGroup.combatSquad.onMemberDiscovered += master =>
                {
                    bossGroupMasters.Add(master);
                };
                bossGroup.combatSquad.onMemberDeathServer += CombatSquadOnonMemberDeathServer;
            }

            private void CombatSquadOnonMemberDeathServer(CharacterMaster master, DamageReport damageReport)
            {
                if (failed) return;
                if (damageReport.victimMaster.IsDeadAndOutOfLivesServer() == false) return;
                if (!damageReport.victimBody.HasBuff(SS2Content.Buffs.BuffInsecticide))
                    failed = true;
                else
                    AttemptGrant();
            }

            public override void OnUninstall()
            {
                BossGroup.onBossGroupStartServer -= BossGroupOnBossGroupStartServer;
                base.OnUninstall();
            }

            private void AttemptGrant()
            {
                foreach (var master in bossGroupMasters.ToArray())
                {
                    if (!master.AsValidOrNull())
                    {
                        bossGroupMasters.Remove(master);
                        continue;
                    }
                    
                    if (master.AsValidOrNull()?.IsDeadAndOutOfLivesServer() == false)
                        return;
                }
                
                if (!failed)
                    Grant();
            }
        }
    }   
}