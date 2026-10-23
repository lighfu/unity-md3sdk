using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor.Tests
{
    public class MD3UxmlSurfaceTests
    {
        [Test]
        public void SurfaceAttributesAndNestedContentAreImported()
        {
            var tree = MD3UxmlTestAsset.Clone(@"
                <md3:MD3Card name='card' title='Account' body='Profile' card-style='Outlined' padding='20'>
                    <md3:MD3Text name='card-child' text='Extra'/>
                </md3:MD3Card>
                <md3:MD3ImageCard name='image' title='Preview' description='Description' image-height='96'>
                    <md3:MD3Text name='image-child' text='Metadata'/>
                </md3:MD3ImageCard>
                <md3:MD3Foldout name='foldout' label='Details' expanded='true'>
                    <md3:MD3Text name='fold-child' text='Visible content'/>
                </md3:MD3Foldout>
                <md3:MD3Banner name='banner' message='Saved' icon='Check'>
                    <md3:MD3Button name='banner-action' text='Undo'/>
                </md3:MD3Banner>
                <md3:MD3TopAppBar name='bar' title='Editor' nav-icon='Menu'>
                    <md3:MD3Button name='bar-action' text='Settings'/>
                </md3:MD3TopAppBar>
                <md3:MD3ListItem name='list' headline='File' supporting='Ready' avatar='A' trailing='1'/>
                <md3:MD3MenuItem name='menu-item' text='Open' shortcut='Ctrl+O'/>
                <md3:MD3EmptyState name='empty' title='No files' description='Add a file' icon='Add'/>
                <md3:MD3Toolbar name='toolbar'><md3:MD3Button name='tool' text='Run'/></md3:MD3Toolbar>");

            using var panel = new MD3TestPanel();
            panel.Root.Add(tree);
            var card = tree.Q<MD3Card>("card");
            Assert.That(card.Title, Is.EqualTo("Account"));
            Assert.That(card.Body, Is.EqualTo("Profile"));
            Assert.That(card.ClassListContains("md3-card--outlined"), Is.True);
            Assert.That(card.style.paddingLeft.value.value, Is.EqualTo(20f));
            Assert.That(tree.Q("card-child").hierarchy.parent, Is.SameAs(card));
            var image = tree.Q<MD3ImageCard>("image");
            Assert.That(image.Title, Is.EqualTo("Preview"));
            Assert.That(image.Description, Is.EqualTo("Description"));
            Assert.That(tree.Q("image-child").hierarchy.parent, Is.SameAs(image.Content));
            var foldout = tree.Q<MD3Foldout>("foldout");
            Assert.That(foldout.Label, Is.EqualTo("Details"));
            Assert.That(foldout.Expanded, Is.True);
            Assert.That(tree.Q("fold-child").hierarchy.parent, Is.SameAs(foldout.Content));
            Assert.That(tree.Q("banner-action").hierarchy.parent, Is.SameAs(tree.Q<MD3Banner>("banner").Actions));
            Assert.That(tree.Q("bar-action").hierarchy.parent, Is.SameAs(tree.Q<MD3TopAppBar>("bar").Actions));
            Assert.That(tree.Q<MD3MenuItem>("menu-item").Text, Is.EqualTo("Open"));
            Assert.That(tree.Q<MD3ListItem>("list").Q<Label>(className: "md3-list-item__supporting").text, Is.EqualTo("Ready"));
            Assert.That(tree.Q<MD3EmptyState>("empty").Q<Label>(className: "md3-empty-state__title").text, Is.EqualTo("No files"));
            Assert.That(tree.Q("tool").hierarchy.parent, Is.SameAs(tree.Q<MD3Toolbar>("toolbar")));
        }

        [TestCase("MD3Dialog")]
        [TestCase("MD3FullScreenDialog")]
        [TestCase("MD3BottomSheet")]
        [TestCase("MD3SideSheet")]
        public void DialogAndSheetChildrenUseContentSlotAndStartClosed(string tag)
        {
            var tree = MD3UxmlTestAsset.Clone("<md3:" + tag + " name='popup' title='Details'><md3:MD3Text name='inside' text='Content'/></md3:" + tag + ">");
            using var panel = new MD3TestPanel();
            panel.Root.Add(tree);
            var popup = tree.Q("popup");
            Assert.That(popup.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(tree.Q("inside").hierarchy.parent, Is.SameAs(popup.contentContainer));
            Assert.That(popup.contentContainer, Is.Not.SameAs(popup));
            if (popup is MD3Dialog dialog) dialog.Show(tree);
            else if (popup is MD3FullScreenDialog fullScreen) fullScreen.Show(tree);
            else if (popup is MD3BottomSheet bottom) bottom.Show(tree);
            else if (popup is MD3SideSheet side) side.Show(tree);
            Assert.That(popup.style.display.value, Is.EqualTo(DisplayStyle.Flex));
        }

        [Test]
        public void TooltipAndSnackbarAttributesAndOpeningAreSupported()
        {
            var tree = MD3UxmlTestAsset.Clone(@"
                <ui:VisualElement name='anchor'/>
                <md3:MD3Tooltip name='tip' rich='true' title='Help' description='Description' action-label='Read more'/>
                <md3:MD3Snackbar name='snack' message='Saved' action-label='Undo'/>");
            var tooltip = tree.Q<MD3Tooltip>("tip");
            Assert.That(tooltip.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(tooltip.ClassListContains("md3-tooltip--rich"), Is.True);
            Assert.That(tooltip.Q<Label>(className: "md3-tooltip__title").text, Is.EqualTo("Help"));
            tooltip.ShowAt(tree.Q("anchor"));
            Assert.That(tooltip.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            var snackbar = tree.Q<MD3Snackbar>("snack");
            Assert.That(snackbar.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(snackbar.Q<Label>(className: "md3-snackbar__message").text, Is.EqualTo("Saved"));
            snackbar.Show(tree);
            Assert.That(snackbar.style.display.value, Is.EqualTo(DisplayStyle.Flex));
        }

        [Test]
        public void TablesBuildDeclaredColumnsAndRowsOnlyOnceOnReattachment()
        {
            var tree = MD3UxmlTestAsset.Clone(@"
                <md3:MD3Table name='table'>
                    <md3:MD3TableColumn title='Name' column-width='160'/>
                    <md3:MD3TableColumn title='State' align='MiddleRight'/>
                    <md3:MD3TableRow cells='Alice|Ready'/>
                    <md3:MD3TableRow><md3:MD3Text name='custom-cell' text='Bob'/><ui:Label text='Busy'/></md3:MD3TableRow>
                </md3:MD3Table>
                <md3:MD3DataTable name='data' selection-mode='Multi'>
                    <md3:MD3TableColumn title='Score' sortable='true'/>
                    <md3:MD3TableRow cells='10'/><md3:MD3TableRow cells='2'/>
                </md3:MD3DataTable>");
            var window = ScriptableObject.CreateInstance<MD3LayoutTestWindow>();
            try
            {
                window.Show();
                window.rootVisualElement.Add(tree);
                var table = tree.Q<MD3Table>("table");
                var header = table.Q(className: "md3-table__header");
                var body = table.Q<ScrollView>(className: "md3-table__body");
                Assert.That(header.childCount, Is.EqualTo(2));
                Assert.That(header[0].Q<Label>().text, Is.EqualTo("Name"));
                Assert.That(header[0].style.width.value.value, Is.EqualTo(160f));
                Assert.That(body.childCount, Is.EqualTo(2));
                Assert.That(table.Q("custom-cell"), Is.Not.Null);
                tree.RemoveFromHierarchy();
                window.rootVisualElement.Add(tree);
                Assert.That(header.childCount, Is.EqualTo(2));
                Assert.That(body.childCount, Is.EqualTo(2));

                var data = tree.Q<MD3DataTable>("data");
                Assert.That(data.SelectionMode, Is.EqualTo(MD3SelectionMode.Multi));
                var dataHeader = data.Q(className: "md3-table__header");
                var dataBody = data.Q<ScrollView>(className: "md3-table__body");
                SendClick(dataHeader[0]);
                Assert.That(dataBody[0].Q<Label>().text, Is.EqualTo("2"));
                SendClick(dataBody[0]);
                Assert.That(data.SelectedIndices, Does.Contain(1));
            }
            finally { window.Close(); }
        }

        [Test]
        public void ContextMenuSupportsNestedItemsAndEscapedItemLists()
        {
            var tree = MD3UxmlTestAsset.Clone(@"
                <md3:MD3ContextMenu name='menu'><md3:MD3MenuItem name='open-item' text='Open'/><md3:MD3MenuItem name='close-item' text='Close'/></md3:MD3ContextMenu>
                <md3:MD3ContextMenu name='list-menu' items='One\|Two|Three'/>");
            using var panel = new MD3TestPanel();
            panel.Root.Add(tree);
            var menu = tree.Q<MD3ContextMenu>("menu");
            int selected = -1;
            menu.selected += index => selected = index;
            menu.ShowAtPosition(tree, 0, 0);
            SendClick(tree.Q<MD3MenuItem>("close-item"));
            Assert.That(selected, Is.EqualTo(1));
            var list = tree.Q<MD3ContextMenu>("list-menu");
            Assert.That(list.contentContainer.childCount, Is.EqualTo(2));
            Assert.That(((MD3MenuItem)list.contentContainer[0]).Text, Is.EqualTo("One|Two"));
        }

        static void SendClick(VisualElement element)
        {
            using (var evt = ClickEvent.GetPooled())
            {
                evt.target = element;
                element.SendEvent(evt);
            }
        }
    }
}
