using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using _Project.Scripts.Config;

namespace ProjectSkarger.Tests.EditMode
{
    public class GameConfigTests
    {
        [SetUp]
        public void SetUp()
        {
            GameConfig.DatabaseLoader = ConfigLoader.LoadFromStreamingAssets;
            GameConfig.AssetsLoader = ConfigAssetResolver.LoadDefault;
            GameConfig.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            GameConfig.DatabaseLoader = ConfigLoader.LoadFromStreamingAssets;
            GameConfig.AssetsLoader = ConfigAssetResolver.LoadDefault;
            GameConfig.Reset();
        }

        [Test]
        public void Database_LoadsStreamingAssetsConfigs()
        {
            ConfigDatabase database = GameConfig.Database;

            Assert.IsNotNull(database);
            Assert.IsTrue(database.Weapons.Contains("bow"));
            Assert.IsTrue(database.Items.Contains("iron_sword"));
            Assert.AreEqual(1, database.ItemModifiers.Get("leather_armor").Count);
        }

        [Test]
        public void Assets_ResolvesDefaultProjectileFromCatalog()
        {
            ConfigAssetResolver assets = GameConfig.Assets;
            WeaponDefinition bow = GameConfig.Database.Weapons.Get("bow");

            Assert.IsNotNull(assets);
            Assert.IsTrue(assets.TryResolveProjectile(bow, out GameObject prefab));
            Assert.IsNotNull(prefab);
        }

        [Test]
        public void Reset_ReloadsDatabase()
        {
            ConfigDatabase first = GameConfig.Database;
            GameConfig.Reset();
            ConfigDatabase second = GameConfig.Database;

            Assert.AreNotSame(first, second);
            Assert.IsTrue(second.Items.Contains("health_potion"));
        }

        [Test]
        public void Database_WhenLoaderThrows_LogsErrorAndReturnsEmptyDatabase()
        {
            GameConfig.DatabaseLoader = () => throw new InvalidOperationException("boom");
            LogAssert.Expect(LogType.Error, "GameConfig.LoadDatabase(): boom");

            ConfigDatabase database = GameConfig.Database;

            Assert.IsNotNull(database);
            Assert.AreEqual(0, database.Items.Count);
            Assert.AreEqual(0, database.Weapons.Count);
        }

        [Test]
        public void Assets_WhenLoaderThrows_LogsErrorAndReturnsEmptyResolver()
        {
            GameConfig.AssetsLoader = () => throw new InvalidOperationException("asset boom");
            LogAssert.Expect(LogType.Error, "GameConfig.LoadAssets(): asset boom");

            ConfigAssetResolver assets = GameConfig.Assets;

            Assert.IsNotNull(assets);
            Assert.IsFalse(assets.TryResolveProjectile(new WeaponDefinition { attackType = "Ranged" }, out _));
        }
    }
}
