using Garethp.ModsOfMistriaInstallerLib.ModTypes;
using Newtonsoft.Json.Linq;
using Tomlyn;
using Tomlyn.Model;

namespace ModsOfMistriaInstallerLibTests.ModTypes;

[TestFixture]
public class ModManifestGmlPatchTest
{
    [Test]
    public void FromJsonParsesGmlPatchesAndDefaultsExpectedMatches()
    {
        var manifest = ModManifest.FromJson(JObject.Parse("""
            {
              "name": "Patch Mod",
              "author": "Tester",
              "version": "1.0.0",
              "deployments": ["json", "gmlPatches"],
              "gmlPatches": [
                {
                  "id": "learn-food",
                  "target": "scripts/Items/UseItem.gml",
                  "operation": "insertAfter",
                  "anchorFile": "gml/learn-food.anchor.gml",
                  "contentFile": "gml/learn-food.content.gml",
                  "expectedMatches": 2
                },
                {
                  "id": "learn-drink",
                  "target": "scripts/Items/UseItem.gml",
                  "operation": "insertBefore",
                  "anchorFile": "gml/learn-drink.anchor.gml",
                  "contentFile": "gml/learn-drink.content.gml"
                }
              ]
            }
            """));

        Assert.That(manifest.GmlPatches, Is.EqualTo(new List<GmlPatchDefinition>
        {
            new(
                "learn-food",
                "scripts/Items/UseItem.gml",
                "insertAfter",
                "gml/learn-food.anchor.gml",
                "gml/learn-food.content.gml",
                2),
            new(
                "learn-drink",
                "scripts/Items/UseItem.gml",
                "insertBefore",
                "gml/learn-drink.anchor.gml",
                "gml/learn-drink.content.gml",
                1)
        }));
        Assert.That(manifest.Deployments, Is.EqualTo(new[] { "json", "gmlPatches" }));
    }

    [Test]
    public void FromTomlParsesGmlPatchTableArray()
    {
        var toml = TomlSerializer.Deserialize<TomlTable>("""
            name = "Patch Mod"
            author = "Tester"
            version = "1.0.0"
            deployments = ["toml", "gmlPatches"]

            [[gmlPatches]]
            id = "learn-food"
            target = "scripts/Items/UseItem.gml"
            operation = "replace"
            anchorFile = "gml/learn-food.anchor.gml"
            contentFile = "gml/learn-food.content.gml"
            expectedMatches = 3
            """)!;

        var manifest = ModManifest.FromToml(toml);

        Assert.That(manifest.GmlPatches, Is.EqualTo(new List<GmlPatchDefinition>
        {
            new(
                "learn-food",
                "scripts/Items/UseItem.gml",
                "replace",
                "gml/learn-food.anchor.gml",
                "gml/learn-food.content.gml",
                3)
        }));
        Assert.That(manifest.Deployments, Is.EqualTo(new[] { "toml", "gmlPatches" }));
    }

    [Test]
    public void MissingGmlPatchesProducesEmptyList()
    {
        var manifest = ModManifest.FromJson(JObject.Parse("""
            {
              "name": "No Patch Mod",
              "author": "Tester",
              "version": "1.0.0"
            }
            """));

        Assert.That(manifest.GmlPatches, Is.Empty);
    }
}
