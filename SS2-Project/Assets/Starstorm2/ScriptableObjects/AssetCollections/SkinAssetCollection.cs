using System;
using System.Collections.Generic;
using MSU;
using R2API.AddressReferencedAssets;
using RoR2;
using RoR2.ContentManagement;
using SS2.Modules;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

namespace SS2
{
    //r2api skin vfx has a lottt of problems .,., since we re replacing our own vfx anyway this is a decent solution imo ,,.
    [CreateAssetMenu(fileName = "SkinAssetCollection", menuName = "Starstorm2/AssetCollections/SkinAssetCollection")]
    public class SkinAssetCollection : ExtendedAssetCollection
    {
        // if unity wasnt chuddy this would be a dict ,.,. probably have to build it during runtime ,.,
        public List<SkinAssetCollectionEntry> skinReplacements;
        public SkinDef skinDef;
        public string colorName;
        
        public Dictionary<GameObject, AddressReferencedPrefab> objectReplacementsDict { get; protected set; } 
        public Dictionary<string, AddressReferencedPrefab> vanillaReplacementsDict { get; protected set; } 

        public void Initialize(ContentPack contentPack)
        {
            objectReplacementsDict = new ();
            vanillaReplacementsDict = new ();
            
            foreach (var asset in skinReplacements)
            {
                if(asset.baseObject.Asset)
                    objectReplacementsDict.TryAdd(asset.baseObject.Asset, asset.skinObject);
                else
                    vanillaReplacementsDict.TryAdd(asset.baseObject.Address, asset.skinObject);
            }

            SkinSpecificOverrides.AddSkinReplacement(this);
            
            contentPack.AddContentFromAssetCollection(this);
        }
    }

    [Serializable]
    public class SkinAssetCollectionEntry
    {
        public AddressReferencedPrefab baseObject;
        public AddressReferencedPrefab skinObject;
    }
}
