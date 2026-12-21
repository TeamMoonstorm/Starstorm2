using RoR2;
using RoR2.Hologram;
using System.Collections;
using UnityEngine; 
using UnityEngine.Networking; 
namespace SS2 
{ 
    public class ShrineEtherealBehavior : NetworkBehaviour, IHologramContentProvider
    {
        private static NetworkSoundEventDef activationSound;

        private MeshRenderer difficultyDisplay;
 
        [SerializeField] 
        public ChildLocator childLocator; 
        [SerializeField] 
        public PurchaseInteraction purchaseInteraction; 
        [SerializeField] 
        public HologramProjector valueProjector;

        [SyncVar(hook = nameof(OnShrineEnabledChanged))]
        private bool shrineEnabled = true;

        [MSU.AsyncAssetLoad]
        internal static IEnumerator Init()
        {
            activationSound = SS2Assets.LoadAsset<NetworkSoundEventDef>("nseShrineEtherealActivation", SS2Bundle.Indev);
            SS2Content.SS2ContentPack.networkSoundEventDefs.Add(new NetworkSoundEventDef[] { activationSound });
            yield return null;
        }

        // Awake rather than Start so childLocator is set before OnStartClient
        public void Awake()
        {
            purchaseInteraction = GetComponent<PurchaseInteraction>();
            childLocator = GetComponent<ChildLocator>();
        }

        public void Start()
        {
            purchaseInteraction.onDetailedPurchaseServer.AddListener(ActivateEtherealTerminal);
            TeleporterInteraction.onTeleporterBeginChargingGlobal += OnTeleporterBeginCharging;

            if (valueProjector)
            {
                valueProjector.contentProvider = this;
            }
        }

        public void OnDisable()
        {
            TeleporterInteraction.onTeleporterBeginChargingGlobal -= OnTeleporterBeginCharging;
            purchaseInteraction.onDetailedPurchaseServer.RemoveListener(ActivateEtherealTerminal);
        }

        // Late joiners get the SyncVar without its hook, so apply the disabled look without the one-off effects
        public override void OnStartClient()
        {
            if (!shrineEnabled)
            {
                UpdateVisuals(false);
            }
        }

        private void OnTeleporterBeginCharging(TeleporterInteraction teleporter)
        {
            if (NetworkServer.active)
            {
                DisableShrine();
            }
        }

        [Server]
        private void DisableShrine()
        {
            if (!shrineEnabled)
            {
                return;
            }

            shrineEnabled = false;
            purchaseInteraction.SetAvailable(false);
        }

        private void OnShrineEnabledChanged(bool newShrineEnabled)
        {
            shrineEnabled = newShrineEnabled;
            if (!shrineEnabled)
            {
                UpdateVisuals(true);
            }
        }

        private void UpdateVisuals(bool playEffects)
        {
            if (playEffects)
            {
                gameObject.GetComponent<ShakeEmitter>()?.StartShake();
            }

            if (childLocator)
            {
                childLocator.FindChild("Burst").gameObject.SetActive(playEffects);
                childLocator.FindChild("Particles").gameObject.SetActive(false);
                childLocator.FindChild("Symbol").gameObject.SetActive(false);
            }
        }

        private void ActivateEtherealTerminal(CostTypeDef.PayCostContext payCostContext, CostTypeDef.PayCostResults payCostResults)
        {
            DisableShrine();

            if (TeleporterUpgradeController.instance) 
                TeleporterUpgradeController.instance.UpgradeEthereal(); 

            Chat.SendBroadcastChat(new Chat.SimpleChatMessage() 
            { 
                baseToken = "SS2_SHRINE_ETHEREAL_USE_MESSAGE",
            }); 
                
            EffectManager.SimpleSoundEffect(activationSound.index, transform.position, transmit: true);
        } 
        
        // difficulty hologram stuff ,.,.
        public bool ShouldDisplayHologram(GameObject viewer)
        {
            return (!EtherealBehavior.instance.runIsEthereal && purchaseInteraction.available && !EtherealBehavior.instance.runIsEclipse);
        }

        public GameObject GetHologramContentPrefab()
        {
            return SS2Assets.LoadAsset<GameObject>("SymbolDifficulty", SS2Bundle.Indev);
        }

        public void UpdateHologramContent(GameObject hologramContentObject, Transform viewerBody)
        {
            if (difficultyDisplay != null || EtherealBehavior.instance.runIsEthereal) return; // maybe an upgrade arrow or something if its already etherea l>?.,,. idk .,,. something to signify that youre able to hit it again and go even more ethereal ,.,.
            
            difficultyDisplay = hologramContentObject.GetComponent<MeshRenderer>();
            if (!difficultyDisplay) return;
            
            DifficultyDef difficultyDef = DifficultyCatalog.GetDifficultyDef(EtherealBehavior.instance.GetUpdatedDifficulty());
            difficultyDisplay.material.mainTexture = difficultyDef.GetIconSprite().texture;
            difficultyDisplay.material.SetColor(TintColor, difficultyDef.color);
                
            ChildLocator difficultyChildLocator = hologramContentObject.GetComponent<ChildLocator>();
            if (!difficultyChildLocator) return;
            
            ParticleSystem fire = difficultyChildLocator.FindChild("Fire").gameObject.GetComponent<ParticleSystem>();
            fire.GetComponent<Renderer>().material.SetColor(TintColor, difficultyDef.color);
            fire.colorOverLifetime.color.gradient.colorKeys[1].color = difficultyDef.color;
                
            ParticleSystem rings = difficultyChildLocator.FindChild("Rings").gameObject.GetComponent<ParticleSystem>();
            rings.GetComponent<Renderer>().material.SetColor(TintColor, difficultyDef.color);
        }
        
        private static readonly int TintColor = Shader.PropertyToID("_TintColor"); // rider is telling me to do this <//3 ,.., 
    } 
} 
