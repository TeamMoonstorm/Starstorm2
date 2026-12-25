using MSU;
using R2API.ScriptableObjects;
using RoR2;
using RoR2.ContentManagement;
using System.Collections;
using System.Collections.Generic;
using MSU.Config;
using RiskOfOptions.OptionConfigs;
using UnityEngine;

namespace SS2
{
    /// <summary>
    /// <inheritdoc cref="IArtifactContentPiece"/>
    /// </summary>
    public abstract class SS2Artifact : IArtifactContentPiece, IContentPackModifier
    {
        public ArtifactAssetCollection assetCollection { get; private set; }
        public NullableRef<ArtifactCode> artifactCode { get; protected set; }
        public ArtifactDef artifactDef { get; protected set; }

        NullableRef<ArtifactCode> IArtifactContentPiece.artifactCode => artifactCode;
        ArtifactDef IContentPiece<ArtifactDef>.asset => artifactDef;

        public abstract SS2AssetRequest assetRequest { get; }

        public abstract void Initialize();
        
        public virtual bool IsAvailable(ContentPack contentPack)
        {
            ConfiguredBool isDisabled = SS2Config.ConfigFactory.MakeConfiguredBool(false, b =>
            {
                b.section = "00 - Artifact Disabling";
                b.key = $"Disable Artifact: {MSUtil.NicifyString(GetType().Name)}";
                b.description = "Set this to true if you want to disable this artifact from appearing in game.";
                b.configFile = SS2Config.ConfigArtifact;
                b.checkBoxConfig = new CheckBoxConfig
                {
                    restartRequired = true
                };
            }).DoConfigure();

            return !isDisabled;
        }

        public virtual IEnumerator LoadContentAsync()
        {
            using SS2AssetRequest request = assetRequest;

            while (!request.IsComplete)
                yield return null;

            if(request.BoxedAsset is ArtifactAssetCollection collection)
            {
                assetCollection = collection;
                artifactDef = collection.artifactDef;
                artifactCode = collection.artifactCode;
            }
            else if(request.BoxedAsset is ArtifactDef artifact)
            {
                artifactDef = artifact;
            }
            else
            {
                SS2Log.Error($"Invalid AssetRequest {request.AssetName} of type {request.BoxedAsset.GetType()}");
            }
        }

        public abstract void OnArtifactDisabled();
        public abstract void OnArtifactEnabled();

        public void ModifyContentPack(ContentPack contentPack)
        {
            if (assetCollection)
                contentPack.AddContentFromAssetCollection(assetCollection);
        }
    }
}