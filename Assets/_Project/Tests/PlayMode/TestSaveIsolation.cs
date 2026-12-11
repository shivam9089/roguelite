using System.IO;
using NUnit.Framework;

namespace Roguelite.Tests
{
    /// <summary>Points every play mode test at a throwaway save file so test runs never touch the player's real save.</summary>
    [SetUpFixture]
    public class TestSaveIsolation
    {
        string path;

        [OneTimeSetUp]
        public void Redirect()
        {
            path = Path.Combine(Path.GetTempPath(), $"roguelite-playmode-{System.Guid.NewGuid():N}.json");
            SaveSystem.PathOverride = path;
            SaveSystem.Reload();
        }

        [OneTimeTearDown]
        public void Restore()
        {
            if (File.Exists(path)) File.Delete(path);
            SaveSystem.PathOverride = null;
            SaveSystem.Reload();
        }
    }
}
