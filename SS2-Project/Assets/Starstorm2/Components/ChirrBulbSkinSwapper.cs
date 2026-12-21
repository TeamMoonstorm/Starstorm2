using System;
using System.Collections.Generic;
using MSU;
using RoR2;
using SS2;
using SS2.Modules;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Serialization;

namespace Starstorm2.Components
{
    public class ChirrBulbSkinSwapper : MonoBehaviour
    {
        [SerializeField]
        public ItemDisplay itemDisplay;
        [SerializeField]
        public List<Material> skinBulbMaterials = new();
        
        public CharacterModel characterModel;
        public Inventory inventory;
        
        private void OnEnable()
        {
            if (gameObject.transform.root?.TryGetComponent(out characterModel) != true) return;

            inventory = characterModel.AsValidOrNull()?.body.AsValidOrNull()?.inventory;
            if (!inventory.AsValidOrNull()) return;
            
            Skin(inventory.GetItemCountEffective(SS2Content.Items.FlowerTurret));
        }
        
        public void Skin(int skinIndex)
        {
            itemDisplay.rendererInfos[0].renderer.material = skinBulbMaterials[skinIndex - 1];
            itemDisplay.rendererInfos[0].defaultMaterial = skinBulbMaterials[skinIndex - 1];
        }
    }
}