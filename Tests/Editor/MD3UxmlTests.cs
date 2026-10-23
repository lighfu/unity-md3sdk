using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor.Tests
{
    public class MD3UxmlTests
    {
        sealed class Attributes : IUxmlAttributes
        {
            readonly Dictionary<string, string> _values;
            internal Attributes(params string[] pairs)
            {
                _values = new Dictionary<string, string>();
                for (int i = 0; i < pairs.Length; i += 2) _values.Add(pairs[i], pairs[i + 1]);
            }
            public bool TryGetAttributeValue(string name, out string value) => _values.TryGetValue(name, out value);
        }

        static IEnumerable<Type> Controls => typeof(MD3Button).Assembly.GetExportedTypes()
            .Where(type => !type.IsAbstract && !type.ContainsGenericParameters && typeof(VisualElement).IsAssignableFrom(type))
            .OrderBy(type => type.Name);

        [TestCaseSource(nameof(Controls))]
        public void EveryPublicVisualControlHasARegisteredFactoryAndClones(Type type)
        {
            var factoryType = type.GetNestedType("UxmlFactory");
            Assert.That(factoryType, Is.Not.Null, type.Name + " must be exposed to UXML");
            var factory = (IUxmlFactory)Activator.CreateInstance(factoryType);
            Assert.That(factory.uxmlType, Is.EqualTo(type));
            var root = MD3UxmlTestAsset.Clone("<md3:" + type.Name + " name=\"subject\" />");
            Assert.That(root.Q("subject"), Is.InstanceOf(type), type.Name + " must clone through Unity's UXML importer");
        }

        [TestCaseSource(nameof(Controls))]
        public void FactoryExposesTypedAttributesWithoutDuplicateNames(Type type)
        {
            var factory = (IUxmlFactory)Activator.CreateInstance(type.GetNestedType("UxmlFactory"));
            var attributes = factory.uxmlAttributesDescription.ToArray();
            Assert.That(attributes.Select(attribute => attribute.name), Is.Unique, type.Name);
            Assert.That(attributes.Any(attribute => attribute.name == "name"), Is.True, type.Name + " must retain Unity's base attributes");
            Assert.That(attributes.Any(attribute => attribute.name == "padding"), Is.True, type.Name + " must expose shared layout attributes");
        }

        [Test]
        public void CommonLayoutShortcutsUseSpecificSidesAfterShorthands()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3Column name=\"content\" padding=\"16\" padding-horizontal=\"20\" padding-left=\"24\" margin=\"8\" margin-top=\"0\" width=\"320\" min-height=\"100\" radius=\"12\" grow=\"2\" shrink=\"0\" />");
            var content = root.Q<MD3Column>("content");
            Assert.That(content.style.paddingTop.value.value, Is.EqualTo(16));
            Assert.That(content.style.paddingRight.value.value, Is.EqualTo(20));
            Assert.That(content.style.paddingLeft.value.value, Is.EqualTo(24));
            Assert.That(content.style.marginTop.value.value, Is.Zero);
            Assert.That(content.style.marginBottom.value.value, Is.EqualTo(8));
            Assert.That(content.style.width.value.value, Is.EqualTo(320));
            Assert.That(content.style.minHeight.value.value, Is.EqualTo(100));
            Assert.That(content.style.borderTopLeftRadius.value.value, Is.EqualTo(12));
            Assert.That(content.style.flexGrow.value, Is.EqualTo(2));
            Assert.That(content.style.flexShrink.value, Is.Zero);
        }

        [Test]
        public void UnspecifiedCommonLayoutDoesNotSetInlineOverrides()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3Column name=\"content\" class=\"custom-layout\" />");
            var content = root.Q<MD3Column>("content");
            Assert.That(content.ClassListContains("custom-layout"), Is.True);
            Assert.That(content.style.paddingLeft.keyword, Is.EqualTo(StyleKeyword.Null));
            Assert.That(content.style.width.keyword, Is.EqualTo(StyleKeyword.Null));
        }

        [Test]
        public void RemovingShortcutAttributesRestoresUssAndOriginalInlineValues()
        {
            var element = new MD3Column();
            element.style.paddingTop = 5f;
            var traits = new MD3Column.UxmlTraits();
            traits.Init(element, new Attributes("padding", "16", "width", "320", "grow", "2"), default);
            Assert.That(element.style.paddingTop.value.value, Is.EqualTo(16));
            traits.Init(element, new Attributes("padding-left", "8"), default);
            Assert.That(element.style.paddingTop.value.value, Is.EqualTo(5));
            Assert.That(element.style.paddingLeft.value.value, Is.EqualTo(8));
            Assert.That(element.style.paddingRight.keyword, Is.EqualTo(StyleKeyword.Null));
            Assert.That(element.style.width.keyword, Is.EqualTo(StyleKeyword.Null));
            Assert.That(element.style.flexGrow.keyword, Is.EqualTo(StyleKeyword.Null));
            traits.Init(element, new Attributes(), default);
            Assert.That(element.style.paddingLeft.keyword, Is.EqualTo(StyleKeyword.Null));
        }

        [Test]
        public void RemovingShortcutDoesNotOverwriteAComponentReconfiguredDefault()
        {
            var element = new MD3Column();
            MD3Uxml.ApplyLayout(element, new Attributes("width", "320"), default);
            element.style.width = 200f;
            MD3Uxml.ApplyLayout(element, new Attributes(), default);
            Assert.That(element.style.width.value.value, Is.EqualTo(200));
        }

        [Test]
        public void DeclarativeThemeScopesInstallStylesAndKeepNestedPalettes()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3ThemeScope name=\"dark\" mode=\"Dark\"><md3:MD3Button name=\"outer\" text=\"Outer\" /><md3:MD3ThemeScope name=\"light\" mode=\"Light\"><md3:MD3Text name=\"inner\" text=\"Inner\" /></md3:MD3ThemeScope></md3:MD3ThemeScope>");
            using (var panel = new MD3TestPanel())
            {
                panel.Root.Add(root);
                var dark = root.Q<MD3ThemeScope>("dark");
                var light = root.Q<MD3ThemeScope>("light");
                Assert.That(dark.styleSheets.count, Is.GreaterThanOrEqualTo(2));
                Assert.That(MD3Theme.Resolve(root.Q("outer")), Is.SameAs(dark.Theme));
                Assert.That(MD3Theme.Resolve(root.Q("inner")), Is.SameAs(light.Theme));
                Assert.That(dark.Theme.IsDark, Is.True);
                Assert.That(light.Theme.IsDark, Is.False);
            }
        }

        [TestCase(null, new string[0])]
        [TestCase("", new string[0])]
        [TestCase("One|Two", new[] { "One", "Two" })]
        [TestCase("One\\|Two|Three\\\\Four|", new[] { "One|Two", "Three\\Four", "" })]
        public void ListsPreserveEscapedSeparatorsAndEmptyItems(string source, string[] expected)
            => Assert.That(MD3Uxml.ParseList(source), Is.EqualTo(expected));

        [Test]
        public void SymbolicIconsResolveWithoutRestrictingLiteralGlyphs()
        {
            Assert.That(MD3Uxml.ResolveIcon("Home"), Is.EqualTo(MD3Icon.Home));
            Assert.That(MD3Uxml.ResolveIcon("MD3Icon.Home"), Is.EqualTo(MD3Icon.Home));
            Assert.That(MD3Uxml.ResolveIcon(MD3Icon.Home), Is.EqualTo(MD3Icon.Home));
            Assert.That(MD3Uxml.ResolveIcon(""), Is.Null);
        }

        [Test]
        public void ShippedUxmlSampleImportsAndBindsButtonEvents()
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(MD3UxmlSampleWindow.LayoutPath);
            Assert.That(asset, Is.Not.Null);
            var window = ScriptableObject.CreateInstance<MD3UxmlSampleWindow>();
            try
            {
                window.Show();
                window.CreateGUI();
                var root = window.rootVisualElement;
                Assert.That(root.Q<MD3TextField>("display-name").Value, Is.EqualTo("Ajisai"));
                Assert.That(root.Q<MD3Switch>("notifications").Value, Is.True);
                root.Q<MD3TextField>("display-name").Value = "Test User";
                using (var click = ClickEvent.GetPooled())
                {
                    click.target = root.Q<MD3Button>("save");
                    root.Q<MD3Button>("save").SendEvent(click);
                }
                Assert.That(root.Q<MD3Text>("status").Text, Does.Contain("Test User"));
            }
            finally { window.Close(); }
        }
    }
}
