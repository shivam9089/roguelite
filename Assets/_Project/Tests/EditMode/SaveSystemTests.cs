using System.IO;
using NUnit.Framework;

namespace Roguelite.Tests
{
    public class SaveSystemTests
    {
        string path;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), $"roguelite-test-{System.Guid.NewGuid():N}.json");
            SaveSystem.PathOverride = path;
            SaveSystem.Reload();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var f in new[] { path, path + ".corrupt", path + ".tmp" })
                if (File.Exists(f)) File.Delete(f);
            SaveSystem.PathOverride = null;
            SaveSystem.Reload();
        }

        [Test]
        public void MissingFile_GivesDefaults()
        {
            Assert.AreEqual(0, SaveSystem.Data.totalRuns);
            Assert.AreEqual(0.8f, SaveSystem.Data.masterVolume);
        }

        [Test]
        public void RecordRun_PersistsAcrossReload()
        {
            SaveSystem.RecordRun(wave: 4, kills: 37, timeSurvived: 95f);
            SaveSystem.Reload();

            var d = SaveSystem.Data;
            Assert.AreEqual(4, d.bestWave);
            Assert.AreEqual(37, d.bestKills);
            Assert.AreEqual(95f, d.bestTime);
            Assert.AreEqual(1, d.totalRuns);
            Assert.AreEqual(SaveData.CurrentVersion, d.version);
        }

        [Test]
        public void Best_IsHighestWave_TiesBrokenByKills()
        {
            Assert.IsTrue(SaveSystem.RecordRun(3, 10, 60f));
            Assert.IsFalse(SaveSystem.RecordRun(2, 50, 60f), "Lower wave should not be best even with more kills");
            Assert.IsFalse(SaveSystem.RecordRun(3, 9, 60f));
            Assert.IsTrue(SaveSystem.RecordRun(3, 12, 60f));

            Assert.AreEqual(4, SaveSystem.Data.totalRuns);
            Assert.AreEqual(81, SaveSystem.Data.totalKills);
            Assert.AreEqual(12, SaveSystem.Data.bestKills);
        }

        [Test]
        public void OldSaveWithoutNewFields_KeepsNewFieldDefaults()
        {
            // A save written before screenShake existed must load with the setting ON, not false.
            File.WriteAllText(path, "{\"version\":1,\"bestWave\":5,\"totalRuns\":3}");
            SaveSystem.Reload();
            Assert.AreEqual(5, SaveSystem.Data.bestWave);
            Assert.IsTrue(SaveSystem.Data.screenShake);
            Assert.AreEqual(0.8f, SaveSystem.Data.masterVolume);
        }

        [Test]
        public void CorruptFile_IsBackedUp_AndDefaultsUsed()
        {
            File.WriteAllText(path, "{ this is not json");
            SaveSystem.Reload();

            Assert.AreEqual(0, SaveSystem.Data.totalRuns);
            Assert.IsTrue(File.Exists(path + ".corrupt"));

            SaveSystem.RecordRun(1, 1, 1f); // and we can save over it
            SaveSystem.Reload();
            Assert.AreEqual(1, SaveSystem.Data.totalRuns);
        }
    }
}
