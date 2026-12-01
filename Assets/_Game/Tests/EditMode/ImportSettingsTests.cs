using NUnit.Framework;
using Razef.Editor;

namespace Razef.Tests
{
    public class ImportSettingsTests
    {
        /// <summary>Unity 6000.6.10 warns on every FBX still set to the legacy External material location. Fix with
        /// Razef/Fix/Embed Legacy FBX Materials (a newly imported vendor pack can bring them back).</summary>
        [Test]
        public void NoModel_UsesTheLegacyExternalMaterialLocation()
        {
            var legacy = FbxMaterialLocationFixer.LegacyModels();
            Assert.IsEmpty(legacy, $"{legacy.Count} models, e.g. {(legacy.Count > 0 ? legacy[0] : "")}. Run Razef/Fix/Embed Legacy FBX Materials.");
        }
    }
}
