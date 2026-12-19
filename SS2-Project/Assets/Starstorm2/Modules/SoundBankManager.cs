using RoR2;
using UnityEngine;
using Path = System.IO.Path;
using MonoMod.RuntimeDetour;
using System;
using R2API.Utils;
namespace SS2
{
    public static class SoundBankManager
    {
        public static string soundBankDirectory
        {
            get
            {
                return Path.Combine(Path.GetDirectoryName(SS2Main.Instance.Info.Location), "soundbanks");
            }
        }

        public static void Init()
        {
            var hook = new Hook(
            typeof(AkSoundEngineInitialization).GetMethodCached(nameof(AkSoundEngineInitialization.InitializeSoundEngine)),
            typeof(SoundBankManager).GetMethodCached(nameof(AddBanks)));

            
        }

        private static bool AddBanks(Func<AkSoundEngineInitialization, bool> orig, AkSoundEngineInitialization self)
        {
            var res = orig(self);

            LoadBanks();

            return res;
        }

        [ConCommand(commandName = "ss2_reload_banks", helpText = "Hot reloads SS2 soundbanks.")]
        private static void CCReloadBanks(ConCommandArgs args)
        {
            string bankName = args.TryGetArgString(0);
            if (string.IsNullOrEmpty(bankName))
            {
                SS2Log.Debug($"Reloading all SS2 banks");
                ReloadBank("SS2Init");
                ReloadBank("Starstorm2");
                ReloadBank("SS2Music");
            }
            else
            {
                SS2Log.Debug($"Reloading {bankName}");
                ReloadBank(bankName);
            }
        }
        private static void ReloadBank(string bankName)
        {
            var initResult = AkSoundEngine.UnloadBank(bankName, IntPtr.Zero, new AkCallbackManager.BankCallback(OnBankUnloaded), null);
            if (initResult == AKRESULT.AK_Success)
            {
                SS2Log.Debug($"Unloaded SoundBank {bankName}");
            }
            else
            {
                SS2Log.Debug($"Failed to unload SoundBank {bankName} || AKRESULT: {Enum.GetName(typeof(AKRESULT), initResult)}");
            }

            void OnBankUnloaded(uint in_bankID, IntPtr in_InMemoryBankPtr, AKRESULT in_eLoadResult, object in_Cookie)
            {
                // reload the bank
                var result = AkSoundEngine.LoadBank(bankName, out var bankID);
                if (result == AKRESULT.AK_Success)
                {
                    SS2Log.Debug($"Reloaded SoundBank ID: {bankID}");
                }
                else
                {
                    SS2Log.Debug($"Failed to reload SoundBank ID: {bankID} || AKRESULT: {Enum.GetName(typeof(AKRESULT), result)}");
                }
            }
        }

        private static void LoadBanks()
        {
            //LogCore.LogE(AkSoundEngine.ClearBanks().ToString());
            AkSoundEngine.AddBasePath(soundBankDirectory);
            AkSoundEngine.LoadFilePackage("Starstorm2.pck", out var packageID/*, -1*/);
            AkSoundEngine.LoadBank("Starstorm2", /*-1,*/ out var bank);
            AkSoundEngine.LoadBank("SS2Init", /*-1,*/ out var bitch);
        }

        [SystemInitializer(dependencies: typeof(MusicTrackCatalog))]
        public static void MusicInit()
        {
            AkSoundEngine.LoadBank("SS2Music", /*-1,*/ out var bank);
            GameObject.Instantiate(SS2Assets.LoadAsset<GameObject>("SS2MusicInitializer", SS2Bundle.Base));
        }
    }
}
