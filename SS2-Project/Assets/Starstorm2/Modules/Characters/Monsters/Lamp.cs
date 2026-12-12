using MSU;
using R2API;
using RoR2;
using RoR2.ContentManagement;
using System.Collections;
using UnityEngine;
using R2API;
namespace SS2.Monsters
{
    public sealed class Lamp : SS2Monster
    {
        public override SS2AssetRequest<MonsterAssetCollection> AssetRequest => SS2Assets.LoadAssetAsync<MonsterAssetCollection>("acLamp", SS2Bundle.Monsters);

        public static GameObject _masterPrefab;

        public static BodyIndex BodyIndex; // TYPE FIELDS!!!!!!!!!!!!!!!!!!

        public static Color barrierColor = new Color(252f / 255f, 198f / 255f, 3f / 255f);
        public static DamageColorIndex barrierDamageColor;
        public override void Initialize()
        {
            _masterPrefab = AssetCollection.FindAsset<GameObject>("LampMaster");
            RoR2Application.onLoad += () => BodyIndex = BodyCatalog.FindBodyIndex("LampBody");

            barrierDamageColor = ColorsAPI.RegisterDamageColor(barrierColor);

            var style = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<RoR2.UI.HealthBarStyle>("RoR2/Base/Common/CombatHealthBar.asset").WaitForCompletion();
            var barrierStyle = style.barrierBarStyle;
            bool wasThisThingModifiedBySomeoneOrSomethingElse = !barrierStyle.sprite.name.Equals("texCombatUIHealthbar") && barrierStyle.sizeDelta != 0 && barrierStyle.imageType != UnityEngine.UI.Image.Type.Sliced;
            if (wasThisThingModifiedBySomeoneOrSomethingElse == false)
            {
                barrierStyle.imageType = UnityEngine.UI.Image.Type.Sliced;
                barrierStyle.baseColor = Color.white;
                barrierStyle.baseColor.a = 200f;
                barrierStyle.sizeDelta = 2;
                barrierStyle.sprite = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>("RoR2/Base/Common/texBarrierBarPlaceholder.png").WaitForCompletion();
            }
            style.barrierBarStyle = barrierStyle;
        }
    }
}
