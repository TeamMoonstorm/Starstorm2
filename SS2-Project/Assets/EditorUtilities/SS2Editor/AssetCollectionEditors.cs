#if SS2_GAME_IMPORTED
using MSU;
using RoR2;
using RoR2.Skills;
using RoR2.ExpansionManagement;
using RoR2.EntitlementManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using HG;
using RoR2.Projectile;
using System.IO;
using Path = System.IO.Path;
using SS2;
using UnityEngine.Networking;
using System.Linq;
using Object = UnityEngine.Object;

namespace Moonstorm.Starstorm2.Editor
{
    [CustomEditor(typeof(ExtendedAssetCollection), editorForChildClasses: true)]
    public class AssetCollectionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            EditorGUILayout.BeginVertical("box");

            if (GUILayout.Button("Auto Find"))
            {
                AddFromContainingFolder();
            }
            if (GUILayout.Button("Add Selected Objects"))
            {
                AddSelection();
            }
            //if (GUILayout.Button("Remove Duplicates"))
            //{
            //    RemoveDuplicates();
            //}
            EditorGUILayout.EndVertical();
        }
        private void AddFromContainingFolder()
        {
            Undo.RecordObject(target, "Add assets to AssetCollection");

            UnityEngine.Object[] objects = Selection.objects;

            string path = GetFolderPath(target);
            if (!string.IsNullOrEmpty(path))
            {
                string[] guids = AssetDatabase.FindAssets("*", new string[] { path });
                List<UnityEngine.Object> folderObjects = new List<UnityEngine.Object>();
                foreach (string guid in guids)
                {
                    var pathh = AssetDatabase.GUIDToAssetPath(guid);
                    // LOADALLASSETSATPATH WOULDNT WORK IDKKKKKKKKKKKKKKKKKKKKKKKKKK
                    folderObjects.Add(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(pathh));
                }
                objects = folderObjects.ToArray();
            }


            ExtendedAssetCollection assetCollection = (ExtendedAssetCollection)target;

            for (int i = 0; i < objects.Length; i++)
            {
                UnityEngine.Object ob = (UnityEngine.Object)objects[i];
                if (ob && IsAsset(ob) && !assetCollection.assets.Contains(ob)) //we O^50 in this bitch
                    ArrayUtils.ArrayInsert<UnityEngine.Object>(ref assetCollection.assets, 0, ob);
            }

            EditorUtility.SetDirty(target);
            //assetCollection.OnValidate(); // is this even right?

        }

        private void AddSelection()
        {
            Undo.RecordObject(target, "Add selected assets to AssetCollection");


            UnityEngine.Object[] objects = Selection.objects;

            string path = GetSelectedFolderPath();
            if (!string.IsNullOrEmpty(path))
            {
                string[] guids = AssetDatabase.FindAssets("*", new string[] { path });
                List<UnityEngine.Object> folderObjects = new List<UnityEngine.Object>();
                foreach (string guid in guids)
                {
                    var pathh = AssetDatabase.GUIDToAssetPath(guid);
                    // LOADALLASSETSATPATH WOULDNT WORK IDKKKKKKKKKKKKKKKKKKKKKKKKKK
                    folderObjects.Add(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(pathh));
                }
                objects = folderObjects.ToArray();
            }


            ExtendedAssetCollection assetCollection = (ExtendedAssetCollection)target;

            for (int i = 0; i < objects.Length; i++)
            {
                UnityEngine.Object ob = (UnityEngine.Object)objects[i];
                if (ob && IsAsset(ob) && !assetCollection.assets.Contains(ob)) //we O^50 in this bitch
                    ArrayUtils.ArrayInsert<UnityEngine.Object>(ref assetCollection.assets, 0, ob);
            }

            EditorUtility.SetDirty(target);
            //assetCollection.OnValidate(); // is this even right?

        }

        void RemoveDuplicates()
        {
            Undo.RecordObject(target, "Remove duplicate entries from AssetCollection");
            ExtendedAssetCollection assetCollection = (ExtendedAssetCollection)target;
            assetCollection.assets = assetCollection.assets.Distinct().ToArray();
            assetCollection.OnValidate();
        }

        public static string GetFolderPath(UnityEngine.Object target)
        {
            string path = AssetDatabase.GetAssetPath(target);
            string folder = path.Remove(path.LastIndexOf("/")); // ?
            Debug.Log("Auto Finding assets at path " + folder);
            if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
            {
                return Path.GetDirectoryName(folder) + @"\" + Path.GetFileName(folder);
            }
            return null;
        }
        public static string GetSelectedFolderPath()
        {
            string path = null;
            foreach (UnityEngine.Object obj in Selection.GetFiltered(typeof(UnityEngine.Object), SelectionMode.Assets))
            {
                string folder = AssetDatabase.GetAssetPath(obj);
                if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                {
                    path = Path.GetDirectoryName(folder) + @"\" + Path.GetFileName(folder);
                    break;
                }
            }
            return path;
        }

        public bool IsAsset(UnityEngine.Object asset)
        {
            switch (asset)
            {
                case GameObject gObject: return IsGameObjectAsset(gObject);
                case SkillDef sd:
                case SkillFamily sf:
                case SceneDef _sd:
                case ItemDef id:
                case ItemTierDef itd:
                case ItemRelationshipProvider irp:
                case ItemRelationshipType irt:
                case EquipmentDef ed:
                case BuffDef bd:
                case EliteDef _ed:
                case UnlockableDef ud:
                case SurvivorDef __sd:
                case ArtifactDef ad:
                case SurfaceDef ___sd:
                case NetworkSoundEventDef nsed:
                case MusicTrackDef mtd:
                case GameEndingDef ged:
                case EntityStateConfiguration esc:
                case ExpansionDef __ed:
                case EntitlementDef ___ed:
                case MiscPickupDef mpd:
                case EntityStateTypeCollection estc: return true;
            }
            return false;
        }
        public bool IsGameObjectAsset(GameObject go)
        {
            NetworkIdentity identity = go.GetComponent<NetworkIdentity>();
            bool isNetworkedByDefault = false;
            if (go.TryGetComponent<CharacterBody>(out var bodyComponent))
            {
                isNetworkedByDefault = true;
                return true;
            }
            if (go.TryGetComponent<CharacterMaster>(out var masterComponent))
            {
                isNetworkedByDefault = true;
                return true;
            }
            if (go.TryGetComponent<ProjectileController>(out var controllerComponent))
            {
                isNetworkedByDefault = true;
                return true;
            }
            if (go.TryGetComponent<Run>(out var runComponent))
            {
                isNetworkedByDefault = true;
                return true;
            }
            if (go.TryGetComponent<EffectComponent>(out var effectComponent))
            {
                return true;
            }
            if (identity && !isNetworkedByDefault)
            {
                return true;
            }
            return false;
        }
    }
    //[CustomEditor(typeof(BodyAssetCollection))]
    //public class BodyAssetCollectionEditor : AssetCollectionEditor
    //{
    //}
    //[CustomEditor(typeof(SurvivorAssetCollection))]
    //public class SurvivorAssetCollectionEditor : AssetCollectionEditor
    //{
    //}
    //[CustomEditor(typeof(MonsterAssetCollection))]
    //public class MonsterAssetCollectionEditor : AssetCollectionEditor
    //{
    //}
    //[CustomEditor(typeof(ArtifactAssetCollection))]
    //public class ArtifactAssetCollectionEditor : AssetCollectionEditor
    //{
    //}
    //[CustomEditor(typeof(EquipmentAssetCollection))]
    //public class EquipmentAssetCollectionEditor : AssetCollectionEditor
    //{
    //}
    //[CustomEditor(typeof(EliteAssetCollection))]
    //public class EliteAssetCollectionEditor : AssetCollectionEditor
    //{
    //}
    //[CustomEditor(typeof(InteractableAssetCollection))]
    //public class InteractableAssetCollectionEditor : AssetCollectionEditor
    //{
    //}
    //[CustomEditor(typeof(ItemAssetCollection))]
    //public class ItemAssetCollectionEditor : AssetCollectionEditor
    //{
    //}

    //[CustomEditor(typeof(SceneAssetCollection))]
    //public class SceneAssetCollectionEditor : AssetCollectionEditor
    //{
    //}
    
    /*[CustomPropertyDrawer(typeof(SkinAssetCollectionEntry))]
    public class SkinAssetCollectionEditor : PropertyDrawer
    {
        private List<Object> skinObjects = new();
        private bool firstRun;
        
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            
            SerializedProperty baseObject = property.FindPropertyRelative("baseObject");
            SerializedProperty skinObject = property.FindPropertyRelative("skinObject");

            if (baseObject.objectReferenceValue)
            {
                if (skinObjects.Count == 0 && skinObject.objectReferenceValue != null)
                {
                    Debug.Log("regnerating skin list .,,.");
                    skinObjects = new();
                    RegenerateSkinList(property);
                    Debug.Log("skin lis = ");
                    foreach (var skin in skinObjects)
                    {
                        Debug.Log(skin.name);
                    }
                }

                if (skinObject.objectReferenceValue == null)
                {
                    Debug.Log("skinobject was null .,,.");
                    skinObjects = new();
                    RegenerateSkinList(property);
                    
                    var assets = property.serializedObject.FindProperty("assets");
                    for (int j = 0; j < assets.arraySize; j++)
                    {
                        var element = assets.GetArrayElementAtIndex(j);
                        if (!skinObjects.Contains(element.objectReferenceValue))
                        {
                            assets.MoveArrayElement(assets.arraySize - 1, j);
                            assets.arraySize--;
                            break;
                        }
                    }
                }
                else if (!skinObjects.Contains(skinObject.objectReferenceValue))
                {
                    Debug.Log("skinobject was replaced .,,.");
                    //try to find new object
                    if(property.serializedObject.targetObject is SkinAssetCollection sac)
                    {
                        Debug.Log("asd");
                        List<Object> instanceList = new();
                        foreach (var asset in sac.skinOriginAssets)
                        {
                            if(asset.skinObject != null)
                                instanceList.Add(asset.skinObject);
                        }
                        
                        Object newObj = null;
                        Object oldObj = null;
                        foreach (var instance in instanceList)
                        {
                            if (!skinObjects.Contains(instance))
                            {
                                Debug.Log("2");
                                newObj = instance;
                                break;
                            }
                        }
                        foreach (var instance in skinObjects)
                        {
                            if (!instanceList.Contains(instance))
                            {
                                Debug.Log("2");
                                oldObj = instance;
                                break;
                            }
                        }

                        Debug.Log($"looking for {oldObj} to replace wiht {newObj}");

                        bool replaced = false;
                        //replace object in asset collection
                        for (int i = 0; i < sac.assets.Length; i++)
                        {
                            if (sac.assets[i] == oldObj)
                            {
                                Debug.Log($"found !! replacing {oldObj} with {newObj}");
                                sac.assets[i] = newObj;
                                replaced = true;
                                break;
                            }
                        }

                        if (!replaced)
                        {
                            Debug.Log("couldnt find ,., appending !");
                            HG.ArrayUtils.ArrayAppend(ref sac.assets, newObj);
                        }
                        
                        skinObjects = new();
                        RegenerateSkinList(property);
                    }
                    else
                    {
                        skinObjects = new();
                        RegenerateSkinList(property);
                    }
                }
            }
            

            Rect labelRect = new Rect(position.x, position.y, position.width, position.height);
            
            position = EditorGUI.PrefixLabel(labelRect, 
                GUIUtility.GetControlID(FocusType.Passive), 
                new GUIContent( baseObject.objectReferenceValue != null ?
                baseObject.objectReferenceValue.name : 
                "empty"));
            
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            
            float widthSize = position.width / 2;
            
            Rect pos1 = new Rect(position.x, position.y, widthSize, position.height);
            Rect pos2 = new Rect(position.x + widthSize, position.y, widthSize, position.height);
            
            EditorGUI.PropertyField(pos1, baseObject, GUIContent.none);
            EditorGUI.PropertyField(pos2, skinObject, GUIContent.none);
            
            EditorGUI.indentLevel = indent;
            
            EditorGUI.EndProperty();
        }

        private void RegenerateSkinList(SerializedProperty property)
        {
            //build a local list of skin objects to make sur ethe base asset collection has ,..,
            if(property.serializedObject.targetObject is SkinAssetCollection sac)
            {
                foreach (var asset in sac.skinOriginAssets)
                {
                    if(asset.skinObject != null)
                        skinObjects.Add(asset.skinObject);
                }
                
                //make sure the base asset collection has every skin object ,.,.
                foreach (var skin in skinObjects)
                {
                    bool hasSkin = sac.assets.Any(element => element == skin);

                    if (!hasSkin)
                    {
                        HG.ArrayUtils.ArrayAppend(ref sac.assets, skin);
                    }
                }
            }
          
            
        }
    }*/
}
#endif