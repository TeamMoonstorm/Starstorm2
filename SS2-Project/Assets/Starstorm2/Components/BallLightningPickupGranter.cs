using UnityEngine;
using UnityEngine.Networking;
using RoR2;
using SS2.Items;

namespace SS2.Components
{
    public class BallLightningPickupGranter : MonoBehaviour
    {
        private void OnTriggerStay(Collider other)
        {
            if (NetworkServer.active && alive && TeamComponent.GetObjectTeam(other.gameObject) == teamFilter.teamIndex)
            {
                CharacterBody body = other.GetComponent<CharacterBody>();
                if (body)
                {
                    body.OnPickup(CharacterBody.PickupClass.Item);

                    if (body.inventory)
                    {
                        // drop old equipment
                        if (body.inventory.currentEquipmentIndex != EquipmentIndex.None && body.inventory.currentEquipmentIndex != SS2Content.Equipments.BallLightning.equipmentIndex)
                        {
                            var pickupIndex = PickupCatalog.FindPickupIndex(body.inventory.currentEquipmentIndex);
                            Vector3 randomVelocity = new Vector3(UnityEngine.Random.Range(-4f, 4f), 20f, UnityEngine.Random.Range(-4f, 4f));
                            PickupDropletController.CreatePickupDroplet(pickupIndex, body.transform.position, randomVelocity);
                        }


                        body.inventory.SetEquipmentIndex(SS2Content.Equipments.BallLightning.equipmentIndex);
                        GenericPickupController.SendPickupMessage(body.master, new UniquePickup { pickupIndex = PickupCatalog.FindPickupIndex(SS2Content.Equipments.BallLightning.equipmentIndex) });
                    }
                    if (pickupEffect)
                    {
                        EffectManager.SpawnEffect(pickupEffect, new EffectData
                        {
                            origin = transform.position
                        }, true);
                    }

                    if (baseObject.TryGetComponent(out DetachParticlesOnDestroyAndEndEmission bryh))
                    {
                        Destroy(bryh);// idk
                    }
                    GameObject.Destroy(baseObject);
                }
            }
        }

        [Tooltip("The base object to destroy when this pickup is consumed.")]
        public GameObject baseObject;

        [Tooltip("The team filter object which determines who can pick up this pack.")]
        public TeamFilter teamFilter;

        public GameObject pickupEffect;

        private bool alive = true;
    }
}
