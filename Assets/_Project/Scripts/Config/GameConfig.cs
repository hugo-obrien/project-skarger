using System;
using _Project.Scripts.Utils;

namespace _Project.Scripts.Config
{
    /// <summary>
    /// Lazy runtime access to the shared config database and asset catalog.
    /// </summary>
    public static class GameConfig
    {
        internal static Func<ConfigDatabase> DatabaseLoader = ConfigLoader.LoadFromStreamingAssets;
        internal static Func<ConfigAssetResolver> AssetsLoader = ConfigAssetResolver.LoadDefault;

        private static ConfigDatabase database;
        private static ConfigAssetResolver assets;

        public static ConfigDatabase Database => database ??= LoadDatabase();

        public static ConfigAssetResolver Assets => assets ??= LoadAssets();

        public static void Reset()
        {
            database = null;
            assets = null;
        }

        private static ConfigDatabase LoadDatabase()
        {
            try
            {
                return DatabaseLoader();
            }
            catch (Exception exception)
            {
                LogUtil.Error(nameof(GameConfig), nameof(LoadDatabase), exception.Message);
                return new ConfigDatabase();
            }
        }

        private static ConfigAssetResolver LoadAssets()
        {
            try
            {
                return AssetsLoader();
            }
            catch (Exception exception)
            {
                LogUtil.Error(nameof(GameConfig), nameof(LoadAssets), exception.Message);
                return new ConfigAssetResolver(null);
            }
        }
    }
}
