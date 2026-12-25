using MSU;
using RoR2;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MSU.Config;
using RiskOfOptions.OptionConfigs;
using UnityEngine;
using RoR2.ContentManagement;

namespace SS2
{
    /// <summary>
    /// <inheritdoc cref="IInteractableContentPiece"/>
    /// </summary>
    public abstract class SS2Interactable : IInteractableContentPiece, IContentPackModifier
    {
        public InteractableAssetCollection AssetCollection { get; private set; }
        public InteractableCardProvider CardProvider { get; protected set; }
        IInteractable IGameObjectContentPiece<IInteractable>.component => InteractablePrefab.GetComponent<IInteractable>();
        GameObject IContentPiece<GameObject>.asset => InteractablePrefab;
        public GameObject InteractablePrefab { get; protected set; }

        public abstract SS2AssetRequest<InteractableAssetCollection> AssetRequest { get; }

        NullableRef<InteractableCardProvider> IInteractableContentPiece.cardProvider => CardProvider;

        public abstract void Initialize();
        
        public virtual bool IsAvailable(ContentPack contentPack)
        {
            ConfiguredBool isDisabled = SS2Config.ConfigFactory.MakeConfiguredBool(false, b =>
            {
                b.section = "00 - Interactable Disabling";
                b.key = $"Disable Interactable: {MSUtil.NicifyString(GetType().Name)}";
                b.description = "Set this to true if you want to disable this interactable from appearing in game.";
                b.configFile = SS2Config.ConfigInteractable;
                b.checkBoxConfig = new CheckBoxConfig
                {
                    restartRequired = true
                };
            }).DoConfigure();

            return !isDisabled;
        }
        
        public virtual IEnumerator LoadContentAsync()
        {
            using SS2AssetRequest<InteractableAssetCollection> request = AssetRequest;

            while (!request.IsComplete)
                yield return null;

            AssetCollection = request.Asset;

            CardProvider = AssetCollection.interactableCardProvider;
            InteractablePrefab = AssetCollection.interactablePrefab;
        }

        public virtual void ModifyContentPack(ContentPack contentPack)
        {
            contentPack.AddContentFromAssetCollection(AssetCollection);
        }
    }
}