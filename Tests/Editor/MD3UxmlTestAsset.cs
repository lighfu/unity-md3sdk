using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor.Tests
{
    /// <summary>Exercises Unity's real importer, factory registration, and VisualTreeAsset cloning.</summary>
    internal static class MD3UxmlTestAsset
    {
        static readonly List<string> Paths = new List<string>();
        static readonly List<VisualTreeAsset> Assets = new List<VisualTreeAsset>();

        internal static void KeepAsset(string path)
        {
            if (!Paths.Contains(path)) Paths.Add(path);
        }

        internal static TemplateContainer Clone(string body)
        {
            string path = "Assets/MD3UxmlTest_" + Guid.NewGuid().ToString("N") + ".uxml";
            try
            {
                File.WriteAllText(path, "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\" xmlns:md3=\"AjisaiFlow.MD3SDK.Editor\">" + body + "</ui:UXML>");
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(path);
                Assert.That(asset, Is.Not.Null, "UXML must import successfully: " + body);
                // UXML inline style sheets are subassets of this asset. Deleting it
                // before the tree is laid out destroys those rules on the live clone.
                KeepAsset(path);
                Assets.Add(asset);
                return asset.CloneTree();
            }
            catch
            {
                AssetDatabase.DeleteAsset(path);
                throw;
            }
        }

        internal static void Cleanup()
        {
            // Delete dependent documents before their templates to avoid importing
            // a document while one of its referenced assets is already missing.
            for (int i = Paths.Count - 1; i >= 0; i--) AssetDatabase.DeleteAsset(Paths[i]);
            Paths.Clear();
            Assets.Clear();
        }
    }

    [SetUpFixture]
    public sealed class MD3UxmlAssetCleanup
    {
        [OneTimeTearDown]
        public void RemoveTemporaryAssets() => MD3UxmlTestAsset.Cleanup();
    }
}
