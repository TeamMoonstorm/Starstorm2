using System;
using System.Collections.Generic;
using R2API.AddressReferencedAssets;
using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace SS2
{
    [CreateAssetMenu(fileName = "SkinAssetCollection", menuName = "Starstorm2/AssetCollections/SkinAssetCollection")]
    public class SkinAssetCollection : ExtendedAssetCollection
    {
        // if unity wasnt chuddy this would be a dict ,.,. probably have to build it during runtime ,.,
        public List<SkinAssetCollectionEntry> skinOriginAssets;
        public SkinDef skinDef;
        public AssetReferenceT<Object> baseObject;
        public string colorName;
    }

    [Serializable]
    public class SkinAssetCollectionEntry
    {
        public AddressReferencedPrefab baseObject;
        public AddressReferencedPrefab skinObject;
    }
}
