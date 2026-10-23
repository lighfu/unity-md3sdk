using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3Tab : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Tab, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Tab>
        {
            readonly UxmlStringAttributeDescription _text = new UxmlStringAttributeDescription { name = "text", defaultValue = "Tab" };
            readonly UxmlBoolAttributeDescription _selected = new UxmlBoolAttributeDescription { name = "selected", defaultValue = false };

            public override MD3Tab CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3Tab(_text.GetValueFromBag(bag, cc), _selected.GetValueFromBag(bag, cc));

            public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(element, bag, cc);
                var el = (MD3Tab)element;
                el.Text = _text.GetValueFromBag(bag, cc);
                el._selected = _selected.GetValueFromBag(bag, cc);
                el.ApplyColors();
            }
        }

        public event Action<bool> changed;

        readonly Label _label;
        MD3Theme _theme;
        bool _hovered;
        bool _pressed;

        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected == value) return;
                _selected = value;
                ApplyColors();
                changed?.Invoke(_selected);
            }
        }
        bool _selected;

        public string Text
        {
            get => _label.text;
            set => _label.text = value;
        }

        public MD3Tab() : this("Tab") { }

        public MD3Tab(string label, bool selected = false)
        {
            _selected = selected;
            AddToClassList("md3-tab");

            _label = new Label(label);
            _label.AddToClassList("md3-tab__label");
            _label.pickingMode = PickingMode.Ignore;
            Add(_label);

            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<MouseEnterEvent>(e => { _hovered = true; ApplyColors(); });
            RegisterCallback<MouseLeaveEvent>(e => { _hovered = false; _pressed = false; ApplyColors(); });
            RegisterCallback<MouseDownEvent>(e => { _pressed = true; ApplyColors(); MD3Ripple.Spawn(this, e, _theme != null ? _theme.Primary : Color.white); });
            RegisterCallback<MouseUpEvent>(e => { _pressed = false; ApplyColors(); });
            RegisterCallback<ClickEvent>(OnClick);
        }

        public void RefreshTheme()
        {
            _theme = ResolveTheme();
            ApplyColors();
        }

        void OnAttach(AttachToPanelEvent evt) => RefreshTheme();

        void OnClick(ClickEvent evt)
        {
            Selected = true;
            // ripple は MouseDown で発火済み
        }

        void ApplyColors()
        {
            if (_theme == null) _theme = ResolveTheme();
            if (_theme == null) return;

            var bg = Color.clear;
            Color fg;

            if (_selected)
            {
                fg = _theme.Primary;
                _label.style.unityFontStyleAndWeight = FontStyle.Bold;
            }
            else
            {
                fg = _theme.OnSurfaceVariant;
                _label.style.unityFontStyleAndWeight = FontStyle.Normal;
            }

            if (_pressed)
                bg = _theme.PressOverlay(bg, fg);
            else if (_hovered)
                bg = _theme.HoverOverlay(bg, fg);

            style.backgroundColor = bg;
            _label.style.color = fg;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }

    public class MD3TabBar : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3TabBar, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3TabBar>
        {
            readonly UxmlStringAttributeDescription _labels = new UxmlStringAttributeDescription { name = "labels", defaultValue = "Tab 1|Tab 2" };
            readonly UxmlIntAttributeDescription _selected = new UxmlIntAttributeDescription { name = "selected-index", defaultValue = 0 };

            public override MD3TabBar CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3TabBar(MD3Uxml.ParseList(_labels.GetValueFromBag(bag, cc)), _selected.GetValueFromBag(bag, cc));

            public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(element, bag, cc);
                var el = (MD3TabBar)element;
                el.SetUxmlLabels(MD3Uxml.ParseList(_labels.GetValueFromBag(bag, cc)), _selected.GetValueFromBag(bag, cc));
                el.EnableUxmlChildren();
            }
        }

        public event Action<int> changed;

        readonly List<MD3Tab> _tabs = new List<MD3Tab>();
        readonly VisualElement _indicator;
        MD3Theme _theme;
        MD3AnimationHandle _indicatorLeftAnim;
        MD3AnimationHandle _indicatorWidthAnim;
        bool _hasIndicatorPosition;

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                if (_selectedIndex == value) return;
                _selectedIndex = value;
                int version = ++_selectionVersion;
                if (!UpdateSelection(version)) return;
                changed?.Invoke(_selectedIndex);
            }
        }
        int _selectedIndex;
        int _selectionVersion;

        public MD3TabBar() : this(new[] { "Tab 1", "Tab 2" }, 0) { }

        public MD3TabBar(string[] labels, int selectedIndex = 0, Action<int> onChanged = null)
        {
            _selectedIndex = selectedIndex;
            if (onChanged != null) changed += onChanged;

            AddToClassList("md3-tab-bar");

            for (int i = 0; i < labels.Length; i++)
            {
                var tab = new MD3Tab(labels[i], i == selectedIndex);
                tab.style.flexGrow = 1;
                var idx = i;
                tab.changed += selected =>
                {
                    if (selected) SelectedIndex = idx;
                };
                _tabs.Add(tab);
                Add(tab);
            }

            // Shared sliding indicator
            _indicator = new VisualElement();
            _indicator.AddToClassList("md3-tab-bar__indicator");
            _indicator.pickingMode = PickingMode.Ignore;
            Add(_indicator);

            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        bool _uxmlChildrenEnabled;
        bool _uxmlHasAuthoredChildren;
        readonly Dictionary<MD3Tab, Action<bool>> _uxmlChildHandlers = new Dictionary<MD3Tab, Action<bool>>();

        void SetUxmlLabels(string[] labels, int selectedIndex)
        {
            _selectedIndex = selectedIndex;
            if (!_uxmlHasAuthoredChildren)
            {
                bool same = labels.Length == _tabs.Count;
                for (int i = 0; same && i < labels.Length; i++) same = labels[i] == _tabs[i].Text;
                if (!same)
                {
                    foreach (var tab in _tabs) tab.RemoveFromHierarchy();
                    _tabs.Clear();
                    for (int i = 0; i < labels.Length; i++)
                    {
                        var tab = new MD3Tab(labels[i], i == selectedIndex);
                        tab.style.flexGrow = 1;
                        int index = i;
                        tab.changed += selected => { if (selected) SelectedIndex = index; };
                        _tabs.Add(tab);
                        Add(tab);
                    }
                    _indicator.BringToFront();
                }
            }
            UpdateSelection(++_selectionVersion);
        }

        void EnableUxmlChildren()
        {
            if (_uxmlChildrenEnabled) return;
            _uxmlChildrenEnabled = true;
            RegisterCallback<AttachToPanelEvent>(_ => AdoptUxmlChildren());
            RegisterCallback<GeometryChangedEvent>(_ => AdoptUxmlChildren());
            schedule.Execute(AdoptUxmlChildren);
        }

        internal void AdoptUxmlChildren()
        {
            var children = new List<MD3Tab>();
            foreach (var child in Children())
                if (child is MD3Tab tab) children.Add(tab);
            bool hasNew = children.Exists(tab => !_tabs.Contains(tab));
            if (!_uxmlHasAuthoredChildren && !hasNew) return;
            if (!_uxmlHasAuthoredChildren)
            {
                foreach (var generated in _tabs) generated.RemoveFromHierarchy();
                children.RemoveAll(tab => _tabs.Contains(tab));
                _uxmlHasAuthoredChildren = true;
            }
            bool same = children.Count == _tabs.Count;
            for (int i = 0; same && i < children.Count; i++) same = children[i] == _tabs[i];
            if (same) return;
            foreach (var entry in _uxmlChildHandlers) entry.Key.changed -= entry.Value;
            _uxmlChildHandlers.Clear();
            _tabs.Clear();
            _tabs.AddRange(children);
            foreach (var tab in _tabs)
            {
                tab.style.flexGrow = 1;
                Action<bool> handler = selected =>
                {
                    if (selected) SelectedIndex = _tabs.IndexOf(tab);
                };
                _uxmlChildHandlers.Add(tab, handler);
                tab.changed += handler;
            }
            _indicator.BringToFront();
            UpdateSelection(++_selectionVersion);
        }

        public void RefreshTheme()
        {
            _theme = ResolveTheme();
            ApplyColors();
        }

        void OnAttach(AttachToPanelEvent evt) => RefreshTheme();

        void OnGeometryChanged(GeometryChangedEvent evt)
        {
            if (evt.oldRect.size == evt.newRect.size) return;
            PositionIndicator(false);
        }

        bool UpdateSelection(int version)
        {
            if (!MD3Selection.Update(_tabs, _selectedIndex,
                tab => tab.Selected, (tab, selected) => tab.Selected = selected,
                () => version == _selectionVersion)) return false;
            PositionIndicator(true);
            return true;
        }

        void PositionIndicator(bool animate)
        {
            if (_selectedIndex < 0 || _selectedIndex >= _tabs.Count) return;

            var tab = _tabs[_selectedIndex];
            var tabBound = tab.worldBound;
            var barBound = this.worldBound;

            // Guard against uninitialized layout
            if (barBound.width <= 0 || tabBound.width <= 0) return;

            float targetLeft = tabBound.x - barBound.x;
            float targetWidth = tabBound.width;

            if (!animate || !_hasIndicatorPosition)
            {
                _indicatorLeftAnim?.Cancel();
                _indicatorWidthAnim?.Cancel();
                _indicator.style.left = targetLeft;
                _indicator.style.width = targetWidth;
                _hasIndicatorPosition = true;
                return;
            }

            float currentLeft = _indicator.resolvedStyle.left;
            float currentWidth = _indicator.resolvedStyle.width;
            if (float.IsNaN(currentLeft)) currentLeft = targetLeft;
            if (float.IsNaN(currentWidth)) currentWidth = targetWidth;

            _indicatorLeftAnim?.Cancel();
            _indicatorWidthAnim?.Cancel();

            _indicatorLeftAnim = MD3Animate.Float(_indicator, currentLeft, targetLeft, 80f, MD3Easing.EaseInOut,
                v => _indicator.style.left = v);
            _indicatorWidthAnim = MD3Animate.Float(_indicator, currentWidth, targetWidth, 80f, MD3Easing.EaseInOut,
                v => _indicator.style.width = v);
        }

        void ApplyColors()
        {
            if (_theme == null) _theme = ResolveTheme();
            if (_theme == null) return;

            style.borderBottomColor = _theme.OutlineVariant;
            _indicator.style.backgroundColor = _theme.Primary;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
