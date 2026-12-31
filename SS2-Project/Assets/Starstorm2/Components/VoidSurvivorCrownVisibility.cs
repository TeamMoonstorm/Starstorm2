using System;
using HG;
using RoR2;
using SS2;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Starstorm2.Components
{
    public class VoidSurvivorCrownVisibility : MonoBehaviour
    {
        private VoidSurvivorController voidSurvivorController;
        private CharacterModel characterModel;
        private SkinnedMeshRenderer headSmr;
        public MeshRenderer crownMesh;

        public void Start()
        {
            characterModel = GetComponentInParent<CharacterModel>();
            voidSurvivorController = characterModel?.AsValidOrNull()?.body?.AsValidOrNull()?.GetComponent<VoidSurvivorController>();

            /*if (characterModel.AsValidOrNull())
            {
                //there doesnt seem to be a child locator entry for it or anything ,., yell at me if im being stupid and wwrong :plead: ,.,
                Transform headTransform = characterModel.gameObject.transform.Find("mdlVoidSurvivorHead");
                if (headTransform.AsValidOrNull())
                {
                    SS2Log.Debug("head");
                    headSmr = headTransform.gameObject.GetComponent<SkinnedMeshRenderer>();
                    Material[] materials = headSmr.sharedMaterials;
                    HG.ArrayUtils.ArrayAppend(ref materials, Addressables.LoadAssetAsync<Material>("RoR2/Base/ElitePoison/matElitePoisonOverlay.mat").WaitForCompletion());
                    headSmr.sharedMaterials = materials;
                }
            }*/
        }

        public void Update()
        {
            //why didnt hopoo games think of adding an event when you go evil mode ,..
            crownMesh.gameObject.SetActive(voidSurvivorController.AsValidOrNull()?.isCorrupted == true);
        }
    }
}