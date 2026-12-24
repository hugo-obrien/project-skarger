using System;
using UnityEditor;
using UnityEngine;
using _Project.Scripts.Config;

namespace ProjectSkarger.EditorTools
{
    public static class ConfigValidationMenu
    {
        [MenuItem("Tools/Configs/Validate")]
        public static void Validate()
        {
            try
            {
                ConfigDatabase database = ConfigLoader.LoadFromStreamingAssets();

                ConfigAssetCatalog catalog = Resources.Load<ConfigAssetCatalog>(ConfigPaths.AssetCatalogResourcePath);
                if (catalog == null)
                {
                    Debug.LogWarning($"[Configs] Asset catalog not found at Resources/{ConfigPaths.AssetCatalogResourcePath}.");
                }
                else
                {
                    var duplicates = catalog.GetDuplicateKeys();
                    if (duplicates.Count > 0)
                    {
                        Debug.LogError("[Configs] Duplicate asset keys: " + string.Join(", ", duplicates));
                        return;
                    }
                }

                Debug.Log($"[Configs] Validation passed: weapons={database.Weapons.Count}, items={database.Items.Count}, itemModifiers={database.ItemModifiers.ItemCount}.");
            }
            catch (ConfigLoadException exception)
            {
                Debug.LogError("[Configs] Validation failed:\n" + exception.Message);
            }
            catch (Exception exception)
            {
                Debug.LogError("[Configs] Validation failed: " + exception);
            }
        }
    }
}
