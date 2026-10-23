using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.TestTools;

namespace AjisaiFlow.MD3SDK.Editor.Tests
{
    public class MD3UxmlLayoutTests
    {
        [Test]
        public void NestedLayoutsReadSpacingAlignmentAndWrappingFromAnImportedFile()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3Column name=\"column\" gap=\"12\" padding=\"16\" align-items=\"Center\"><md3:MD3Row name=\"row\" gap=\"8\" wrap=\"true\" justify-content=\"SpaceBetween\"><ui:Label text=\"A\"/><ui:Label text=\"B\"/></md3:MD3Row><md3:MD3Spacer size=\"0\"/></md3:MD3Column>");
            var column = root.Q<MD3Column>("column");
            var row = root.Q<MD3Row>("row");
            Assert.That(column.style.paddingTop.value.value, Is.EqualTo(16f));
            Assert.That(column.style.alignItems.value, Is.EqualTo(Align.Center));
            Assert.That(row.style.flexWrap.value, Is.EqualTo(Wrap.Wrap));
            Assert.That(row.style.justifyContent.value, Is.EqualTo(Justify.SpaceBetween));
            Assert.That(root.Q<MD3Spacer>().style.flexGrow.value, Is.Zero);
            WithWindow(root, () =>
            {
                SendGeometry(row, 300f, 100f);
                Assert.That(row.ElementAt(0).style.marginRight.value.value, Is.EqualTo(4f));
                Assert.That(row.ElementAt(1).style.marginLeft.value.value, Is.EqualTo(4f));
                SendGeometry(column, 300f, 300f);
                Assert.That(column.ElementAt(0).style.marginBottom.value.value, Is.EqualTo(6f));
            });
        }

        [Test]
        public void ScrollColumnPreservesNativeScrollAttributesAndTargetsItsContentPadding()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3ScrollColumn gap=\"10\" content-padding=\"14\" padding=\"3\" horizontal-scroller-visibility=\"Hidden\"><ui:Label/><ui:Label/></md3:MD3ScrollColumn>");
            var scroll = root.Q<MD3ScrollColumn>();
            Assert.That(scroll.horizontalScrollerVisibility, Is.EqualTo(ScrollerVisibility.Hidden));
            Assert.That(scroll.style.paddingLeft.value.value, Is.EqualTo(3f));
            Assert.That(scroll.contentContainer.style.paddingLeft.value.value, Is.EqualTo(14f));
            WithWindow(root, () =>
            {
                SendGeometry(scroll.contentContainer, 300f, 200f);
                Assert.That(scroll.contentContainer.ElementAt(0).style.marginBottom.value.value, Is.EqualTo(5f));
            });
        }

        [Test]
        public void GridReadsItsModeAndReflowsAuthoredChildren()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3Grid name=\"fixed\" columns=\"3\" gap=\"8\" min-cell-width=\"0\"><ui:Label/><ui:Label/><ui:Label/></md3:MD3Grid><md3:MD3Grid name=\"dynamic\" grid-mode=\"DynamicCellWidth\" cell-width=\"100\" gap=\"10\"><ui:Label/><ui:Label/></md3:MD3Grid>");
            WithWindow(root, () =>
            {
                var fixedGrid = root.Q<MD3Grid>("fixed");
                SendGeometry(fixedGrid, 731f, 300f);
                Assert.That(fixedGrid.ElementAt(0).style.width.value.value, Is.EqualTo(238f));
                Assert.That(fixedGrid.ElementAt(1).style.width.value.value, Is.EqualTo(238f));
                Assert.That(fixedGrid.ElementAt(2).style.width.value.value, Is.EqualTo(239f));
                var dynamicGrid = root.Q<MD3Grid>("dynamic");
                SendGeometry(dynamicGrid, 230f, 300f);
                Assert.That(dynamicGrid.ElementAt(0).style.width.value.value, Is.EqualTo(110f));
                dynamicGrid.Add(new Label("Added in UI Builder"));
                SendGeometry(dynamicGrid, 230f, 300f);
                Assert.That(dynamicGrid.ElementAt(2).style.width.value.value, Is.EqualTo(110f));
            });
        }

        [Test]
        public void SplitPaneRoutesDeclaredSlotsIntoItsBuiltInPanels()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3SplitPane direction=\"Vertical\" initial-ratio=\"0.25\" min-first=\"0\" min-second=\"0\"><md3:MD3Pane pane=\"second\"><ui:Label name=\"second\"/></md3:MD3Pane><md3:MD3Pane pane=\"first\"><ui:Label name=\"first\"/></md3:MD3Pane></md3:MD3SplitPane>");
            var split = root.Q<MD3SplitPane>();
            WithWindow(root, () =>
            {
                Assert.That(split.First.Q<Label>("first"), Is.Not.Null);
                Assert.That(split.First.Q<Label>("second"), Is.Null);
                Assert.That(split.Second.Q<Label>("second"), Is.Not.Null);
                Assert.That(split.hierarchy.childCount, Is.EqualTo(3));
                Assert.That(split.style.flexDirection.value, Is.EqualTo(FlexDirection.Column));
                SendGeometry(split, 400f, 412f);
                Assert.That(split.First.style.height.value.value, Is.EqualTo(100f));
            });
        }

        [Test]
        public void SplitPaneRoutesLiveSlotEditsAndNewPanesWithoutDuplicatingContent()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3SplitPane><md3:MD3Pane name=\"movable\" pane=\"first\"><ui:Label text=\"Content\"/></md3:MD3Pane></md3:MD3SplitPane>");
            var split = root.Q<MD3SplitPane>();
            var pane = root.Q<MD3Pane>("movable");
            WithWindow(root, () =>
            {
                Assert.That(pane.hierarchy.parent, Is.SameAs(split.First));
                pane.Slot = "second";
                Assert.That(pane.hierarchy.parent, Is.SameAs(split.Second));
                Assert.That(split.First.childCount, Is.Zero);
                var added = new MD3Pane { Slot = "first" };
                added.Add(new Label("Added in UI Builder"));
                split.Add(added);
                Assert.That(added.hierarchy.parent, Is.SameAs(split.First));
                split.RemoveFromHierarchy();
                root.Add(split);
                Assert.That(split.First.childCount, Is.EqualTo(1));
                Assert.That(split.Second.childCount, Is.EqualTo(1));
                Assert.That(split.hierarchy.childCount, Is.EqualTo(3));
            });
        }

        [UnityTest]
        public IEnumerator StackOverlaysClonedChildrenAndKeepsInlineAndUssOffsets()
        {
            string path = "Assets/MD3UxmlStack_" + Guid.NewGuid().ToString("N") + ".uss";
            var window = ScriptableObject.CreateInstance<MD3LayoutTestWindow>();
            try
            {
                System.IO.File.WriteAllText(path, "#styled { top: 13px; left: 17px; right: auto; bottom: auto; }");
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                var root = MD3UxmlTestAsset.Clone("<md3:MD3Stack style=\"width: 100px; height: 100px;\"><ui:VisualElement name=\"base\"/><ui:VisualElement name=\"overlay\" style=\"top: 7px;\"/><ui:VisualElement name=\"styled\"/></md3:MD3Stack>");
                MD3Theme.AddStyleSheetsTo(root);
                root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(path));
                window.Show();
                window.rootVisualElement.Add(root);
                yield return null;
                // Layout coordinates are rounded to physical pixels at the Editor's DPI.
                float pixelTolerance = 1f / EditorGUIUtility.pixelsPerPoint;
                var overlay = root.Q("overlay");
                var stack = root.Q<MD3Stack>();
                Assert.That(overlay.ClassListContains("md3-stack__overlay"), Is.True);
                Assert.That(overlay.resolvedStyle.position, Is.EqualTo(Position.Absolute));
                Assert.That(overlay.resolvedStyle.top, Is.EqualTo(7f).Within(pixelTolerance));
                // IResolvedStyle.bottom exposes Yoga's offset, so verify the rendered fill edges.
                Assert.That(overlay.layout.yMax, Is.EqualTo(stack.contentRect.height).Within(pixelTolerance));
                Assert.That(overlay.layout.xMin, Is.EqualTo(0f).Within(pixelTolerance));
                Assert.That(overlay.layout.xMax, Is.EqualTo(stack.contentRect.width).Within(pixelTolerance));
                Assert.That(root.Q("base").resolvedStyle.position, Is.EqualTo(Position.Relative));
                Assert.That(root.Q("styled").resolvedStyle.top, Is.EqualTo(13f).Within(pixelTolerance));
                Assert.That(root.Q("styled").resolvedStyle.left, Is.EqualTo(17f).Within(pixelTolerance));
            }
            finally
            {
                window.Close();
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void TypographyBadgesAndAvatarsReadTheirVariantsAndExplicitEmptyText()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3Text name=\"title\" text=\"Settings\" text-style=\"TitleMedium\" color=\"#ff0000\"/><md3:MD3Text name=\"empty\" text=\"\"/><md3:MD3Badge count=\"120\"/><md3:MD3Avatar initials=\"MD\" size=\"60\"/><md3:MD3Tag text=\"Ready\"/><md3:MD3SectionLabel text=\"General\"/>");
            Assert.That(root.Q<MD3Text>("title").Text, Is.EqualTo("Settings"));
            Assert.That(root.Q<MD3Text>("title").ClassListContains("md3-text--title-medium"), Is.True);
            Assert.That(root.Q<MD3Text>("title").ColorOverride, Is.EqualTo(Color.red));
            Assert.That(root.Q<MD3Text>("empty").Text, Is.Empty);
            Assert.That(root.Q<MD3Badge>().Q<Label>().text, Is.EqualTo("99+"));
            Assert.That(root.Q<MD3Avatar>().Q<Label>().text, Is.EqualTo("MD"));
            Assert.That(root.Q<MD3Avatar>().style.width.value.value, Is.EqualTo(60f));
            Assert.That(root.Q<MD3Tag>().Text, Is.EqualTo("Ready"));
            Assert.That(root.Q<MD3SectionLabel>().Text, Is.EqualTo("General"));
        }

        [Test]
        public void ImageControlsLoadTextureAssetsByPathAndGuid()
        {
            string path = "Assets/MD3UxmlTexture_" + Guid.NewGuid().ToString("N") + ".asset";
            var texture = new Texture2D(2, 2);
            try
            {
                AssetDatabase.CreateAsset(texture, path);
                string guid = AssetDatabase.AssetPathToGUID(path);
                var root = MD3UxmlTestAsset.Clone("<md3:MD3Image texture=\"" + path + "\" fit=\"Contain\" width=\"80\" height=\"50\"/><md3:MD3Thumbnail texture=\"" + guid + "\" size=\"72\" label=\"Preview\"/><md3:MD3ShapedAvatar texture=\"" + path + "\" shape=\"Star\" size=\"90\" rotation-speed=\"30\"/>");
                var importedTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.That(root.Q<MD3Image>().Texture == importedTexture, Is.True);
                Assert.That(AssetDatabase.GetAssetPath(root.Q<MD3Image>().Texture), Is.EqualTo(path));
                Assert.That(root.Q<MD3Image>().Fit, Is.EqualTo(MD3ImageFit.Contain));
                Assert.That(root.Q<MD3Image>().style.width.value.value, Is.EqualTo(80f));
                Assert.That(root.Q<MD3Thumbnail>().Texture == importedTexture, Is.True);
                Assert.That(root.Q<MD3Thumbnail>().LabelText, Is.EqualTo("Preview"));
                Assert.That(root.Q<MD3ShapedAvatar>().GetTexture() == importedTexture, Is.True);
                Assert.That(root.Q<MD3ShapedAvatar>().style.width.value.value, Is.EqualTo(90f));
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void ProgressAndLoadingControlsReadValuesVariantsAndSizes()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3CircularProgress value=\"0.6\" size=\"64\" progress-style=\"WavyFill\" stroke-width=\"5\"/><md3:MD3LinearProgress value=\"0.7\" progress-style=\"TrackWave\" stroke-width=\"3\"/><md3:MD3Loading loading-style=\"BouncingDots\" size=\"52\"/><md3:MD3Spinner size=\"32\"/><md3:MD3Skeleton width=\"70\" height=\"70\" circle=\"true\"/><md3:MD3SuccessCheck size=\"80\"/>");
            Assert.That(root.Q<MD3CircularProgress>().Value, Is.EqualTo(0.6f));
            Assert.That(root.Q<MD3CircularProgress>().StrokeWidth, Is.EqualTo(5f));
            Assert.That(root.Q<MD3CircularProgress>().style.width.value.value, Is.EqualTo(64f));
            Assert.That(root.Q<MD3LinearProgress>().Value, Is.EqualTo(0.7f));
            Assert.That(root.Q<MD3LinearProgress>().StrokeWidth, Is.EqualTo(3f));
            Assert.That(root.Q<MD3Loading>().style.width.value.value, Is.EqualTo(52f));
            Assert.That(root.Q<MD3Spinner>().style.width.value.value, Is.EqualTo(32f));
            Assert.That(root.Q<MD3Skeleton>().ClassListContains("md3-skeleton--circle"), Is.True);
            Assert.That(root.Q<MD3Skeleton>().style.width.value.value, Is.EqualTo(70f));
            Assert.That(root.Q<MD3SuccessCheck>().style.width.value.value, Is.EqualTo(128f));
        }

        [Test]
        public void VirtualListProvidesAnAuthorableStringSpecialization()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3VirtualList item-height=\"36\" overscan=\"4\" items=\"Alpha|Beta\\|Gamma|Delta\"/>");
            var list = root.Q<MD3VirtualList>();
            Assert.That(list, Is.Not.Null);
            Assert.That(list.ItemHeight, Is.EqualTo(36f));
            Assert.That(list.Overscan, Is.EqualTo(4));
            Assert.That(list.Items, Is.EqualTo(new[] { "Alpha", "Beta|Gamma", "Delta" }));
        }

        static void WithWindow(VisualElement root, Action assertions)
        {
            var window = ScriptableObject.CreateInstance<MD3LayoutTestWindow>();
            try
            {
                window.Show();
                window.rootVisualElement.Add(root);
                assertions();
            }
            finally
            {
                window.Close();
            }
        }

        static void SendGeometry(VisualElement element, float width, float height)
        {
            using (var evt = GeometryChangedEvent.GetPooled(Rect.zero, new Rect(0f, 0f, width, height)))
            {
                evt.target = element;
                element.SendEvent(evt);
            }
        }
    }
}
