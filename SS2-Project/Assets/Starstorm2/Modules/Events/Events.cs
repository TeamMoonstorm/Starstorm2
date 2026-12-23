using SS2.ScriptableObjects;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using RiskOfOptions.OptionConfigs;
using Object = UnityEngine.Object;
using MSU.Config;
using MSU;
using System.Collections;
using System.Collections.Generic;
using RoR2;
using RoR2.ContentManagement;
using System.Linq;
using RoR2.UI.MainMenu;

namespace SS2
{
    public sealed class Events : IContentPieceProvider<GameObject>
    {
        public static ConfiguredBool EnableEvents = SS2Config.ConfigFactory.MakeConfiguredBool(true, b =>
        {
            b.section = "Storms";
            b.key = "Enable Storms";
            b.description = "Enables Starstorm 2's storms. Set to false to disable storms.";
            b.configFile = SS2Config.ConfigEvent;
            b.checkBoxConfig = new CheckBoxConfig
            {
                restartRequired = true
            };
        }).DoConfigure();
        
        public static ConfiguredBool EnableMoon2Storms = SS2Config.ConfigFactory.MakeConfiguredBool(false, b =>
        {
            b.section = "Storms";
            b.key = "Enable storms on Commencement";
            b.description = "Enables storms on Commencement.";
            b.configFile = SS2Config.ConfigEvent;
        }).DoConfigure();
        
        public static ConfiguredBool EnableMoon2EliteEvents = SS2Config.ConfigFactory.MakeConfiguredBool(false, b =>
        {
            b.section = "Storms";
            b.key = "Enable elite events on Commencement";
            b.description = "Enables elite events on Commencement.";
            b.configFile = SS2Config.ConfigEvent;
        }).DoConfigure();

        
        public static ConfiguredBool EnableSimulacrumStorms = SS2Config.ConfigFactory.MakeConfiguredBool(false, b =>
        {
            b.section = "Storms";
            b.key = "Enable storms in Simulacrum";
            b.description = "Enables storms during Simulacrum runs.";
            b.configFile = SS2Config.ConfigEvent;
        }).DoConfigure();
        
        // due to simulacrum not having a run timer you cant really have the event time that events use pass ,.,..
        // public static ConfiguredBool EnableSimulacrumEliteEvents = SS2Config.ConfigFactory.MakeConfiguredBool(false, b =>
        // {
        //     b.section = "Storms";
        //     b.key = "Enable elite events in Simulacrum";
        //     b.description = "Enables elite events during Simulacrum runs.";
        //     b.configFile = SS2Config.ConfigEvent;
        // }).DoConfigure();

        public ContentPack contentPack => _contentPack;
        private ContentPack _contentPack;

        private IEnumerable<IContentPiece<GameObject>> _unfilteredCharacters;

        public IContentPiece<GameObject>[] GetContents()
        {
            return _unfilteredCharacters.Where(PassesFilter).ToArray();
        }

        IContentPiece[] IContentPieceProvider.GetContents()
        {
            return _unfilteredCharacters.Where(PassesFilter).ToArray();
        }

        private bool PassesFilter(IContentPiece<GameObject> _contentPiece)
        {
            if (!(_contentPiece is IGameObjectContentPiece<GameplayEvent> item))
            {
                return false;
            }

            if (!item.IsAvailable(contentPack))
                return false;

            return true;
        }

        public static IEnumerator Init()
        {
            SS2Config.ConfigFactory.MakeConfiguredBool(true, b =>
            {
                b.section = "Visuals";
                b.key = "Custom Main Menu";
                b.description = "Setting this to false returns the main menu to the original, bright one.";
                b.configFile = SS2Config.ConfigMisc;
                b.onConfigChanged += b1 =>
                {
                    if (b1)
                    {
                        MainMenuController.OnMainMenuInitialised -= StormOnMenu;
                        MainMenuController.OnMainMenuInitialised += StormOnMenu;
                    }
                    else
                    {
                        MainMenuController.OnMainMenuInitialised -= StormOnMenu;
                    }
                };
            }).DoConfigure();

            yield return null;
        }

        public static Vector3 chirristmasPos = new Vector3(-6.8455f, -7.0516f, 57.0163f);
        public static Vector3 chirristmasRot = new Vector3(0, 178.3926f, 0);
        private static void StormOnMenu()
        {
            if (SS2Main.ChristmasTime)
            {
                Object.Instantiate(SS2Assets.LoadAsset<GameObject>("ChristmasMenuEffect", SS2Bundle.Events), Vector3.zero, Quaternion.identity);
                Debug.Log("Merry Chirrmas from TeamMoonstorm!! :)");
                
                // HiChirrHiiiiii
                GameObject chirristmas = Object.Instantiate(SS2Assets.LoadAsset<GameObject>("ChirrDisplay", SS2Bundle.Chirr), chirristmasPos, Quaternion.Euler(chirristmasRot));
                chirristmas.transform.localScale = Vector3.one * 2.4f;

                //without this chirr's mdl was having some weird behavior where her mesh would be set to disabled but only on first load ?.,,. 
                // my best guess is the game was partially loading when spawned and thought the model shouldnt be visible ,.,.
                GameObject chirrMdl = chirristmas.transform.Find("mdlChirr")?.gameObject;
                if (chirrMdl)
                    chirrMdl.GetComponent<CharacterModel>().enabled = false;
            }
            else
            {
                Object.Instantiate(SS2Assets.LoadAsset<GameObject>("StormMainMenuEffect", SS2Bundle.Events), Vector3.zero, Quaternion.identity);
            }
        }   
    }
}
