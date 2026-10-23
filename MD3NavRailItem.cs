using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3NavRailItem : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3NavRailItem, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3NavRailItem>
        {
            readonly UxmlStringAttributeDescription _icon = new UxmlStringAttributeDescription { name = "icon", defaultValue = MD3Icon.Home };
            readonly UxmlStringAttributeDescription _label = new UxmlStringAttributeDescription { name = "label", defaultValue = "Home" };
            readonly UxmlBoolAttributeDescription _selected = new UxmlBoolAttributeDescription { name = "selected", defaultValue = false };

            public override MD3NavRailItem CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3NavRailItem(MD3Uxml.ResolveIcon(_icon.GetValueFromBag(bag, cc)), _label.GetValueFromBag(bag, cc), _selected.GetValueFromBag(bag, cc));

            public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(element, bag, cc);
                var el = (MD3NavRailItem)element;
                el._icon.text = MD3Uxml.ResolveIcon(_icon.GetValueFromBag(bag, cc));
                MD3Icon.CheckIcon(el._icon);
                el._label.text = _label.GetValueFromBag(bag, cc);
                el._selected = _selected.GetValueFromBag(bag, cc);
                el.ApplyColors();
            }
        }

        public event Action<bool> changed;

        readonly VisualElement _pill;
        readonly Label _icon;
        readonly Label _label;
        MD3Theme _theme;
        bool _hovered;
        bool _pressed;

        internal VisualElement Pill => _pill;
        internal bool _useSharedHighlight;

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

        public string Text { get => _label.text; set => _label.text = value; }
        public string Icon
        {
            get => _icon.text;
            set { _icon.text = value; MD3Icon.CheckIcon(_icon); }
        }

        public MD3NavRailItem() : this(MD3Icon.Home, "Home") { }

        public MD3NavRailItem(string icon, string label, bool selected = false)
        {
            _selected = selected;
            AddToClassList("md3-nav-rail-item");

            _pill = new VisualElement();
            _pill.AddToClassList("md3-nav-rail-item__pill");
            _pill.pickingMode = PickingMode.Ignore;

            _icon = new Label(icon);
            _icon.AddToClassList("md3-nav-rail-item__icon");
            _icon.pickingMode = PickingMode.Ignore;
            MD3Icon.Apply(_icon, 18f);
            _pill.Add(_icon);
            Add(_pill);

            _label = new Label(label);
            _label.AddToClassList("md3-nav-rail-item__label");
            _label.pickingMode = PickingMode.Ignore;
            Add(_label);

            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<MouseEnterEvent>(e => { _hovered = true; ApplyColors(); });
            RegisterCallback<MouseLeaveEvent>(e => { _hovered = false; _pressed = false; ApplyColors(); });
            RegisterCallback<MouseDownEvent>(e =>
            {
                _pressed = true;
                ApplyColors();
                var local = _pill.WorldToLocal(e.mousePosition);
                MD3Ripple.Spawn(_pill, new Vector2(local.x, local.y),
                    _theme != null ? _theme.OnSecondaryContainer : Color.white);
            });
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
        }

        void ApplyColors()
        {
            if (_theme == null) _theme = ResolveTheme();
            if (_theme == null) return;

            Color pillBg, fg;
            if (_selected)
            {
                pillBg = _useSharedHighlight ? Color.clear : _theme.SecondaryContainer;
                fg = _theme.OnSecondaryContainer;
                _label.style.unityFontStyleAndWeight = FontStyle.Bold;
            }
            else
            {
                pillBg = Color.clear;
                fg = _theme.OnSurfaceVariant;
                _label.style.unityFontStyleAndWeight = FontStyle.Normal;
            }

            if (_pressed)
                pillBg = _theme.PressOverlay(pillBg, fg);
            else if (_hovered)
                pillBg = _theme.HoverOverlay(pillBg, fg);

            _pill.style.backgroundColor = pillBg;
            _icon.style.color = fg;
            _label.style.color = fg;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }

    public class MD3NavRail : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3NavRail, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3NavRail>
        {
            readonly UxmlStringAttributeDescription _labels = new UxmlStringAttributeDescription { name = "labels", defaultValue = "Home|Settings" };
            readonly UxmlStringAttributeDescription _icons = new UxmlStringAttributeDescription { name = "icons", defaultValue = "Home|Settings" };
            readonly UxmlIntAttributeDescription _selected = new UxmlIntAttributeDescription { name = "selected-index", defaultValue = 0 };

            public override MD3NavRail CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3NavRail(UxmlEntries(MD3Uxml.ParseList(_labels.GetValueFromBag(bag, cc)), MD3Uxml.ParseList(_icons.GetValueFromBag(bag, cc))), _selected.GetValueFromBag(bag, cc));

            public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(element, bag, cc);
                var el = (MD3NavRail)element;
                el.SetUxmlEntries(UxmlEntries(MD3Uxml.ParseList(_labels.GetValueFromBag(bag, cc)), MD3Uxml.ParseList(_icons.GetValueFromBag(bag, cc))), _selected.GetValueFromBag(bag, cc));
                el.EnableUxmlChildren();
            }
        }

        public event Action<int> changed;

        readonly List<MD3NavRailItem> _items = new List<MD3NavRailItem>();
        readonly VisualElement _highlight;
        MD3Theme _theme;
        MD3AnimationHandle _highlightAnim;
        float _currentTop = float.NaN;
        bool _isAnimating;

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

        public MD3NavRail() : this(new[] { (MD3Icon.Home, "Home"), (MD3Icon.Settings, "Settings") }) { }

        public MD3NavRail((string icon, string label)[] entries, int selectedIndex = 0, Action<int> onChanged = null)
        {
            _selectedIndex = selectedIndex;
            if (onChanged != null) changed += onChanged;

            AddToClassList("md3-nav-rail");
            style.flexDirection = FlexDirection.Column;
            style.width = 80;
            style.paddingTop = 8;
            style.flexShrink = 0;

            // Shared sliding highlight
            _highlight = new VisualElement();
            _highlight.AddToClassList("md3-nav-rail__highlight");
            _highlight.pickingMode = PickingMode.Ignore;
            _highlight.style.position = Position.Absolute;
            _highlight.style.width = 56;
            _highlight.style.height = 32;
            _highlight.style.borderTopLeftRadius = 16;
            _highlight.style.borderTopRightRadius = 16;
            _highlight.style.borderBottomLeftRadius = 16;
            _highlight.style.borderBottomRightRadius = 16;
            Add(_highlight);

            for (int i = 0; i < entries.Length; i++)
            {
                var item = new MD3NavRailItem(entries[i].icon, entries[i].label, i == selectedIndex);
                item._useSharedHighlight = true;
                var idx = i;
                item.changed += selected =>
                {
                    if (selected) SelectedIndex = idx;
                };
                _items.Add(item);
                Add(item);
            }

            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<GeometryChangedEvent>(e =>
            {
                if (e.oldRect.size == e.newRect.size) return;
                if (!_isAnimating)
                    PositionHighlight(false);
            });
        }

        static (string icon, string label)[] UxmlEntries(string[] labels, string[] icons)
        {
            var entries = new (string icon, string label)[labels.Length];
            for (int i = 0; i < labels.Length; i++)
                entries[i] = (MD3Uxml.ResolveIcon(i < icons.Length ? icons[i] : MD3Icon.Home), labels[i]);
            return entries;
        }

        bool _uxmlChildrenEnabled;
        bool _uxmlHasAuthoredChildren;
        readonly Dictionary<MD3NavRailItem, Action<bool>> _uxmlChildHandlers = new Dictionary<MD3NavRailItem, Action<bool>>();

        void SetUxmlEntries((string icon, string label)[] entries, int selectedIndex)
        {
            _selectedIndex = selectedIndex;
            if (!_uxmlHasAuthoredChildren)
            {
                bool same = entries.Length == _items.Count;
                for (int i = 0; same && i < entries.Length; i++)
                    same = entries[i].label == _items[i].Text && entries[i].icon == _items[i].Icon;
                if (!same)
                {
                    foreach (var item in _items) item.RemoveFromHierarchy();
                    _items.Clear();
                    for (int i = 0; i < entries.Length; i++)
                    {
                        var item = new MD3NavRailItem(entries[i].icon, entries[i].label, i == selectedIndex);
                        item._useSharedHighlight = true;
                        int index = i;
                        item.changed += selected => { if (selected) SelectedIndex = index; };
                        _items.Add(item);
                        Add(item);
                    }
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
            var children = new List<MD3NavRailItem>();
            foreach (var child in Children())
                if (child is MD3NavRailItem item) children.Add(item);
            bool hasNew = children.Exists(item => !_items.Contains(item));
            if (!_uxmlHasAuthoredChildren && !hasNew) return;
            if (!_uxmlHasAuthoredChildren)
            {
                foreach (var generated in _items) generated.RemoveFromHierarchy();
                children.RemoveAll(item => _items.Contains(item));
                _uxmlHasAuthoredChildren = true;
            }
            bool same = children.Count == _items.Count;
            for (int i = 0; same && i < children.Count; i++) same = children[i] == _items[i];
            if (same) return;
            foreach (var entry in _uxmlChildHandlers) entry.Key.changed -= entry.Value;
            _uxmlChildHandlers.Clear();
            _items.Clear();
            _items.AddRange(children);
            foreach (var item in _items)
            {
                item._useSharedHighlight = true;
                Action<bool> handler = selected =>
                {
                    if (selected) SelectedIndex = _items.IndexOf(item);
                };
                _uxmlChildHandlers.Add(item, handler);
                item.changed += handler;
            }
            UpdateSelection(++_selectionVersion);
        }

        public void RefreshTheme()
        {
            _theme = ResolveTheme();
            ApplyColors();
        }

        void OnAttach(AttachToPanelEvent evt)
        {
            RefreshTheme();
            schedule.Execute(() => PositionHighlight(false));
        }

        bool UpdateSelection(int version)
        {
            if (!MD3Selection.Update(_items, _selectedIndex,
                item => item.Selected, (item, selected) => item.Selected = selected,
                () => version == _selectionVersion)) return false;
            PositionHighlight(true);
            return true;
        }

        void PositionHighlight(bool animate)
        {
            if (_selectedIndex < 0 || _selectedIndex >= _items.Count) return;

            var pill = _items[_selectedIndex].Pill;
            var pillBound = pill.worldBound;
            var railBound = this.worldBound;

            if (railBound.height <= 0 || pillBound.height <= 0) return;

            float targetLeft = pillBound.x - railBound.x;
            float targetTop = pillBound.y - railBound.y;

            _highlight.style.left = targetLeft;

            if (!animate || float.IsNaN(_currentTop))
            {
                _highlightAnim?.Cancel();
                _isAnimating = false;
                _highlight.style.top = targetTop;
                _currentTop = targetTop;
                return;
            }

            _highlightAnim?.Cancel();
            float fromTop = _currentTop;
            _currentTop = targetTop;
            _isAnimating = true;
            _highlightAnim = MD3Animate.Float(_highlight, fromTop, targetTop, 80f, MD3Easing.EaseInOut,
                v => _highlight.style.top = v,
                () => _isAnimating = false);
        }

        void ApplyColors()
        {
            if (_theme == null) _theme = ResolveTheme();
            if (_theme == null) return;

            style.backgroundColor = _theme.Surface;
            style.borderRightWidth = 1;
            style.borderRightColor = _theme.OutlineVariant;
            _highlight.style.backgroundColor = _theme.SecondaryContainer;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
