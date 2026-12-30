using System;
using RoR2.Skills;
using UnityEngine;
using Object = System.Object;

namespace SS2
{
    [CreateAssetMenu(menuName = "Starstorm2/SkinAssetObject")]
    public class SkinAssetObject : ScriptableObject
    {
        // a guid/path to a vanilla asset .,,.
        public string vanillaAsset;
        
        // loaded by a manager of some kind that caches all them so they arent loaded midgame .,.,
        [NonSerialized]
        public Object vanillaObject;
    }
}
