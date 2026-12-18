using System.Linq;
using RoR2;
using SS2;
using SS2.Equipments;
using UnityEngine.Networking;

namespace Starstorm2.Components
{
    public class PrideFlagTypeStorer : NetworkBehaviour
    {
        [SyncVar]
        public int flagType;
        private CharacterMaster characterMaster;

        public void OnEnable()
        {
            if (!NetworkServer.active) return;

            flagType = Run.instance.runRNG.RangeInt(1, PrideHelper.flagMaterials.Count);

            characterMaster = gameObject.GetComponent<CharacterMaster>();
            
            string[] characterOverrides = WhiteFlag.survivorPrideFlagOverrides.Split(',').ToArray();

            int characterIndex = -1;
            string bodyName = characterMaster?.GetBody()?.name.Replace("(Clone)", "");
            for (int i = 0; i < characterOverrides.Length; i++)
            {
                if (characterOverrides[i] == bodyName && characterOverrides.Length != i + 1)
                {
                    characterIndex = i;
                }
            }
            if (characterIndex != -1)
            {
                int flagIndex = PrideHelper.GetFlagIndexFromName(characterOverrides[characterIndex + 1]);
                if (flagIndex != -1)
                {
                    flagType = flagIndex;
                }
            }
            
            if(NetworkServer.active)
                RpcSetSteamID();
            
            characterMaster.playerCharacterMasterController.onLinkedToNetworkUserServer += RpcSetSteamID;
        }

        [ClientRpc]
        public void RpcSetSteamID()
        {
            string steamid = (characterMaster?.playerCharacterMasterController?.networkUser?.id.value)?.ToString();
            if (steamid == null) return;
            
            string[] steamIds = WhiteFlag.steamidPrideFlagOverrides.Split(',').ToArray();
            int index = -1;
            for (int i = 0; i < steamIds.Length; i++)
            {
                //in my experience steam ids can be slightly different prior to the numbers .,,. just in case ! ,.
                SS2Log.Debug(steamIds[i]);
                if (steamIds[i] == steamid && steamIds.Length != i + 1)
                {
                    index = i;
                }
            }
            if (index != -1)
            {
                int flagIndex = PrideHelper.GetFlagIndexFromName(steamIds[index + 1]);
                if (flagIndex != -1)
                {
                    flagType = flagIndex;
                }
            }
        }
    }
}