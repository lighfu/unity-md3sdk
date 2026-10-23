using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor.Tests
{
    public class MD3UxmlInputTests
    {
        sealed class Attributes : IUxmlAttributes
        {
            readonly Dictionary<string, string> _values;
            internal Attributes(params string[] values)
            {
                _values = new Dictionary<string, string>();
                for (int i = 0; i < values.Length; i += 2) _values.Add(values[i], values[i + 1]);
            }
            public bool TryGetAttributeValue(string attributeName, out string value)
                => _values.TryGetValue(attributeName, out value);
        }

        [Test]
        public void ImportedUxmlConfiguresButtonVariantsIconsAndState()
        {
            var root = MD3UxmlTestAsset.Clone(@"
                <md3:MD3Button name='save' text='保存' button-style='Outlined' size='Large' icon='Save' is-disabled='true' />
                <md3:MD3IconButton name='toggle' icon-button-style='Tonal' is-toggle='true'
                    selected='true' selected-icon='Check' unselected-icon='Close' />
                <md3:MD3Fab name='fab' icon='Add' label='作成' size='Small' floating='true' bottom='24' right='32' />
                <md3:MD3SplitButton name='split' text='実行' />");
            var button = root.Q<MD3Button>("save");
            Assert.That(button.Text, Is.EqualTo("保存"));
            Assert.That(button.Icon, Is.EqualTo(MD3Icon.Save));
            Assert.That(button.IsDisabled, Is.True);
            Assert.That(button.enabledSelf, Is.False);
            Assert.That(button.ClassListContains("md3-button--outlined"), Is.True);
            Assert.That(button.ClassListContains("md3-button--large"), Is.True);
            var toggle = root.Q<MD3IconButton>("toggle");
            Assert.That(toggle.Selected, Is.True);
            Assert.That(toggle.Icon, Is.EqualTo(MD3Icon.Check));
            toggle.Selected = false;
            Assert.That(toggle.Icon, Is.EqualTo(MD3Icon.Close));
            var fab = root.Q<MD3Fab>("fab");
            Assert.That(fab.Q<Label>(className: "md3-fab__label").text, Is.EqualTo("作成"));
            Assert.That(fab.style.bottom.value.value, Is.EqualTo(24f));
            Assert.That(fab.style.right.value.value, Is.EqualTo(32f));
            Assert.That(root.Q<MD3SplitButton>("split").Text, Is.EqualTo("実行"));
        }

        [Test]
        public void ImportedUxmlInitializesSelectionAndBoundedNumericInputs()
        {
            var root = MD3UxmlTestAsset.Clone(@"
                <md3:MD3Checkbox name='check' value='true' label='有効' is-disabled='true' />
                <md3:MD3Switch name='switch' value='true' />
                <md3:MD3Radio name='radio' selected='true' label='選択肢' />
                <md3:MD3DialogRadio name='option' selected='true' label='Option A' />
                <md3:MD3Chip name='chip' text='タグ' selected='true' closeable='true' />
                <md3:MD3Slider name='slider' value='9' min='2' max='6' step='2' />
                <md3:MD3NumberField name='number' label='個数' value='3.8' min='1' max='5' step='1' int-mode='true' />");
            Assert.That(root.Q<MD3Checkbox>("check").Value, Is.True);
            Assert.That(root.Q<MD3Checkbox>("check").IsDisabled, Is.True);
            Assert.That(root.Q<MD3Switch>("switch").Value, Is.True);
            Assert.That(root.Q<MD3Radio>("radio").Selected, Is.True);
            Assert.That(root.Q<MD3DialogRadio>("option").Selected, Is.True);
            Assert.That(root.Q<MD3Chip>("chip").Selected, Is.True);
            Assert.That(root.Q<MD3Chip>("chip").Q<Label>(className: "md3-chip__close"), Is.Not.Null);
            Assert.That(root.Q<MD3Slider>("slider").Value, Is.EqualTo(6f));
            Assert.That(root.Q<MD3NumberField>("number").Value, Is.EqualTo(4f));
        }

        [Test]
        public void ImportedUxmlConfiguresTextDropdownSearchAndIsoDate()
        {
            var root = MD3UxmlTestAsset.Clone(@"
                <md3:MD3TextField name='text' label='説明' value='入力済み' text-field-style='Filled'
                    leading-icon='Search' trailing-icon='Close' helper-text='補足' max-length='20'
                    multiline='true' placeholder='入力してください' has-error='true' error-text='確認してください'
                    border-width='2' border-radius='8' border-color='#ff0000' />
                <md3:MD3Dropdown name='dropdown' label='種類' options='A|B\|C|D' selected-index='1' />
                <md3:MD3SearchBar name='search' placeholder='検索' value='abc' suggestions='first|second' />
                <md3:MD3DatePicker name='date' label='日付' value='2026-10-23' />");
            var text = root.Q<MD3TextField>("text");
            Assert.That(text.LabelText, Is.EqualTo("説明"));
            Assert.That(text.Value, Is.EqualTo("入力済み"));
            Assert.That(text.LeadingIcon, Is.EqualTo(MD3Icon.Search));
            Assert.That(text.TrailingIcon, Is.EqualTo(MD3Icon.Close));
            Assert.That(text.HasError, Is.True);
            Assert.That(text.ErrorText, Is.EqualTo("確認してください"));
            Assert.That(text.BorderWidth, Is.EqualTo(2f));
            Assert.That(text.BorderRadius, Is.EqualTo(8f));
            Assert.That(text.Q<TextField>().multiline, Is.True);
            Assert.That(root.Q<MD3Dropdown>("dropdown").SelectedIndex, Is.EqualTo(1));
            Assert.That(root.Q<MD3Dropdown>("dropdown").Q<Label>(className: "md3-dropdown__value").text, Is.EqualTo("B|C"));
            Assert.That(root.Q<MD3SearchBar>("search").Value, Is.EqualTo("abc"));
            Assert.That(root.Q<MD3DatePicker>("date").Value, Is.EqualTo(new DateTime(2026, 10, 23)));
        }

        [Test]
        public void ReapplyingTraitsUpdatesVariantsAndRangesWithoutUserNotifications()
        {
            var button = new MD3Button();
            var traits = new MD3Button.UxmlTraits();
            traits.Init(button, new Attributes("text", "変更", "button-style", "Outlined", "size", "Small"), default);
            Assert.That(button.Text, Is.EqualTo("変更"));
            Assert.That(button.ClassListContains("md3-button--outlined"), Is.True);
            traits.Init(button, new Attributes("button-style", "Text", "size", "Large"), default);
            Assert.That(button.ClassListContains("md3-button--outlined"), Is.False);
            Assert.That(button.ClassListContains("md3-button--small"), Is.False);
            Assert.That(button.ClassListContains("md3-button--text"), Is.True);
            var slider = new MD3Slider();
            int notifications = 0;
            slider.changed += _ => notifications++;
            new MD3Slider.UxmlTraits().Init(slider,
                new Attributes("min", "10", "max", "20", "step", "2", "value", "13"), default);
            Assert.That(slider.Value, Is.EqualTo(14f));
            Assert.That(notifications, Is.Zero);
            var field = new MD3TextField();
            field.changed += _ => notifications++;
            new MD3TextField.UxmlTraits().Init(field,
                new Attributes("value", "changed", "text-field-style", "Filled", "helper-text", "Hint"), default);
            Assert.That(field.Value, Is.EqualTo("changed"));
            Assert.That(field.Q(className: "md3-textfield__container--filled"), Is.Not.Null);
            Assert.That(notifications, Is.Zero);
        }

        [Test]
        public void DeclarativeTabsReplaceDefaultsAndWireOneSelectionHandler()
        {
            var root = MD3UxmlTestAsset.Clone(@"
                <md3:MD3TabBar name='tabs' selected-index='0'>
                    <md3:MD3Tab name='first' text='基本' />
                    <md3:MD3Tab name='second' text='詳細' />
                </md3:MD3TabBar>");
            var bar = root.Q<MD3TabBar>("tabs");
            bar.AdoptUxmlChildren();
            bar.AdoptUxmlChildren();
            Assert.That(bar.Query<MD3Tab>().ToList().Count, Is.EqualTo(2));
            int notifications = 0;
            bar.changed += _ => notifications++;
            root.Q<MD3Tab>("second").Selected = true;
            Assert.That(bar.SelectedIndex, Is.EqualTo(1));
            Assert.That(root.Q<MD3Tab>("first").Selected, Is.False);
            Assert.That(notifications, Is.EqualTo(1));
        }

        [TestCase("Bar")]
        [TestCase("Drawer")]
        [TestCase("Rail")]
        public void DeclarativeNavigationChildrenParticipateInSelection(string kind)
        {
            string group = "MD3Nav" + kind;
            string item = group + "Item";
            var root = MD3UxmlTestAsset.Clone("<md3:" + group + " name='nav'>"
                + "<md3:" + item + " name='first' icon='Home' label='ホーム' />"
                + "<md3:" + item + " name='second' icon='Settings' label='設定' />"
                + "</md3:" + group + ">");
            if (kind == "Bar")
            {
                var nav = root.Q<MD3NavBar>();
                nav.AdoptUxmlChildren();
                nav.AdoptUxmlChildren();
                root.Q<MD3NavBarItem>("second").Selected = true;
                Assert.That(nav.SelectedIndex, Is.EqualTo(1));
                Assert.That(nav.Query<MD3NavBarItem>().ToList().Count, Is.EqualTo(2));
            }
            else if (kind == "Drawer")
            {
                var nav = root.Q<MD3NavDrawer>();
                nav.AdoptUxmlChildren();
                nav.AdoptUxmlChildren();
                root.Q<MD3NavDrawerItem>("second").Selected = true;
                Assert.That(nav.SelectedIndex, Is.EqualTo(1));
                Assert.That(nav.Query<MD3NavDrawerItem>().ToList().Count, Is.EqualTo(2));
            }
            else
            {
                var nav = root.Q<MD3NavRail>();
                nav.AdoptUxmlChildren();
                nav.AdoptUxmlChildren();
                root.Q<MD3NavRailItem>("second").Selected = true;
                Assert.That(nav.SelectedIndex, Is.EqualTo(1));
                Assert.That(nav.Query<MD3NavRailItem>().ToList().Count, Is.EqualTo(2));
            }
        }

        [Test]
        public void DeclarativeSegmentsAndStepsKeepNamedEntriesAndUpdateLabels()
        {
            var root = MD3UxmlTestAsset.Clone(@"
                <md3:MD3SegmentedButton name='segments' selected-index='1'>
                    <md3:MD3Segment name='small' label='小' />
                    <md3:MD3Segment name='large' label='大' />
                </md3:MD3SegmentedButton>
                <md3:MD3Stepper name='steps' current-step='1'>
                    <md3:MD3Step name='input' label='入力' />
                    <md3:MD3Step name='done' label='完了' />
                </md3:MD3Stepper>");
            var segmented = root.Q<MD3SegmentedButton>("segments");
            segmented.AdoptUxmlChildren();
            Assert.That(segmented.Query(className: "md3-segmented__item").ToList().Count, Is.EqualTo(2));
            Assert.That(segmented.SelectedIndex, Is.EqualTo(1));
            var entry = root.Q<MD3Segment>("large");
            entry.Text = "特大";
            Assert.That(entry.Q<Label>(className: "md3-segmented__label").text, Is.EqualTo("特大"));
            var stepper = root.Q<MD3Stepper>("steps");
            stepper.AdoptUxmlChildren();
            Assert.That(stepper.Query(className: "md3-stepper__circle").ToList().Count, Is.EqualTo(2));
            Assert.That(stepper.CurrentStep, Is.EqualTo(1));
            root.Q<MD3Step>("done").Text = "保存済み";
            Assert.That(root.Q<MD3Step>("done").Q<Label>(className: "md3-stepper__label").text, Is.EqualTo("保存済み"));
        }

        [Test]
        public void NavigationUxmlDefaultsMatchTheParameterlessCSharpConstructors()
        {
            var root = MD3UxmlTestAsset.Clone("<md3:MD3NavBar/><md3:MD3NavDrawer/><md3:MD3NavRail/>");
            var bar = root.Q<MD3NavBar>().Query<MD3NavBarItem>().ToList();
            var csBar = new MD3NavBar().Query<MD3NavBarItem>().ToList();
            var drawer = root.Q<MD3NavDrawer>().Query<MD3NavDrawerItem>().ToList();
            var csDrawer = new MD3NavDrawer().Query<MD3NavDrawerItem>().ToList();
            var rail = root.Q<MD3NavRail>().Query<MD3NavRailItem>().ToList();
            var csRail = new MD3NavRail().Query<MD3NavRailItem>().ToList();
            Assert.That(bar.Count, Is.EqualTo(csBar.Count));
            Assert.That(drawer.Count, Is.EqualTo(csDrawer.Count));
            Assert.That(rail.Count, Is.EqualTo(csRail.Count));
            for (int i = 0; i < bar.Count; i++)
            {
                Assert.That(bar[i].Icon, Is.EqualTo(csBar[i].Icon));
                Assert.That(bar[i].Text, Is.EqualTo(csBar[i].Text));
                Assert.That(bar[i].Selected, Is.EqualTo(csBar[i].Selected));
                Assert.That(drawer[i].Icon, Is.EqualTo(csDrawer[i].Icon));
                Assert.That(drawer[i].Text, Is.EqualTo(csDrawer[i].Text));
                Assert.That(drawer[i].Selected, Is.EqualTo(csDrawer[i].Selected));
                Assert.That(rail[i].Icon, Is.EqualTo(csRail[i].Icon));
                Assert.That(rail[i].Text, Is.EqualTo(csRail[i].Text));
                Assert.That(rail[i].Selected, Is.EqualTo(csRail[i].Selected));
            }
        }

        [Test]
        public void TemplateInstancesOverrideConstructorAttributesLayoutAndEmptyStringsIndependently()
        {
            string path = "Assets/MD3InputTemplate_" + Guid.NewGuid().ToString("N") + ".uxml";
            File.WriteAllText(path, @"<ui:UXML xmlns:ui='UnityEngine.UIElements' xmlns:md3='AjisaiFlow.MD3SDK.Editor'>
                <md3:MD3Button name='subject' text='Base' button-style='Filled' padding='4' />
                </ui:UXML>");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            MD3UxmlTestAsset.KeepAsset(path);
            var root = MD3UxmlTestAsset.Clone("<ui:Template name='InputButton' src='/" + path + "'/>"
                + "<ui:Instance name='first' template='InputButton'>"
                + "<ui:AttributeOverrides element-name='subject' text='Overridden' button-style='Outlined' padding='24' is-disabled='true'/>"
                + "</ui:Instance>"
                + "<ui:Instance name='second' template='InputButton'>"
                + "<ui:AttributeOverrides element-name='subject' text='' button-style='Text' padding='8'/>"
                + "</ui:Instance>"
                + "<ui:Instance name='default' template='InputButton'/>");
            var first = root.Q<TemplateContainer>("first").Q<MD3Button>("subject");
            var second = root.Q<TemplateContainer>("second").Q<MD3Button>("subject");
            var defaults = root.Q<TemplateContainer>("default").Q<MD3Button>("subject");
            Assert.That(first.Text, Is.EqualTo("Overridden"));
            Assert.That(first.ClassListContains("md3-button--outlined"), Is.True);
            Assert.That(first.IsDisabled, Is.True);
            Assert.That(first.style.paddingLeft.value.value, Is.EqualTo(24f));
            Assert.That(second.Text, Is.Empty);
            Assert.That(second.ClassListContains("md3-button--text"), Is.True);
            Assert.That(second.style.paddingLeft.value.value, Is.EqualTo(8f));
            Assert.That(defaults.Text, Is.EqualTo("Base"));
            Assert.That(defaults.ClassListContains("md3-button--outlined"), Is.False);
            Assert.That(defaults.IsDisabled, Is.False);
            Assert.That(defaults.style.paddingLeft.value.value, Is.EqualTo(4f));
        }
    }
}
