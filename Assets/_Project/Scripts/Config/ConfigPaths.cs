using System.IO;
using UnityEngine;

namespace _Project.Scripts.Config
{
    public static class ConfigPaths
    {
        public const string ConfigFolderName = "Configs";
        public const string WeaponsFolderName = "Weapons";
        public const string ItemsTableRelativePath = "Tables/items.csv";
        public const string ItemModifiersTableRelativePath = "Tables/item_modifiers.csv";
        public const string AssetCatalogResourcePath = "Configs/ConfigAssetCatalog";

        public static string StreamingAssetsConfigDirectory =>
            Path.Combine(Application.streamingAssetsPath, ConfigFolderName);
    }
}
