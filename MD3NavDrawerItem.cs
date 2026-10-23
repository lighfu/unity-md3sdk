using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3NavDrawerItem : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3NavDrawerItem, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3NavDrawerItem>
        {
            readonly UxmlStringAttributeDescription _icon = new UxmlStringAttributeDescription { name = "icon", defaultValue = MD3Icon.Home };
            readonly UxmlStringAttributeDescription _label = new UxmlStringAttributeDescription { name = "label", defaultValue = "Home" };
            readonly UxmlIntAttributeDescription _badge = new UxmlIntAttributeDescription { name = "badge", defaultValue = 0 };
            readonly UxmlBoolAttributeDescription _selected = new UxmlBoolAttributeDescription { name = "selected", defaultValue = false };

            public override MD3NavDrawerItem CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3NavDrawerItem(MD3Uxml.ResolveIcon(_icon.GetValueFromBag(bag, cc)), _label.GetValueFromBag(bag, cc), _badge.GetValueFromBag(bag, cc), _selected.GetValueFromBag(bag, cc));

            public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(element, bag, cc);
                var el = (MD3NavDrawerItem)element;
                el._icon.text = MD3Uxml.ResolveIcon(_icon.GetValueFromBag(bag, cc));
                MD3Icon.CheckIcon(el._icon);
                el._label.text = _label.GetValueFromBag(bag, cc);
                el._selected = _selected.GetValueFromBag(bag, cc);
                el.SetUxmlBadge(_badge.GetValueFromBag(bag, cc));
                el.ApplyColors();
            }
        }

        public event Action<bool> changed;

        readonly Label _icon;
        readonly Label _label;
        Label _badge;
        MD3Theme _theme;
        bool _hovered;
        bool _pressed;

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
        public int Badge
        {
            get => _badge != null && int.TryParse(_badge.text, out var value) ? value : 0;
            set => SetUxmlBadge(value);
        }
        public string Icon
        {
            get => _icon.text;
            set { _icon.text = value; MD3Icon.CheckIcon(_icon); }
        }

        public MD3NavDrawerItem() : this(MD3Icon.Home, "Home") { }

        public MD3NavDrawerItem(string icon, string label, int badge = 0, bool selected = false)
        {
            _selected = selected;
            AddToClassList("md3-nav-drawer-item");

            _icon = new Label(icon);
            _icon.AddToClassList("md3-nav-drawer-item__icon");
            _icon.pickingMode = PickingMode.Ignore;
            MD3Icon.Apply(_icon);
            Add(_icon);

            _label = new Label(label);
            _label.AddToClassList("md3-nav-drawer-item__label");
            _label.pickingMode = PickingMode.Ignore;
            Add(_label);

            if (badge > 0)
            {
                _badge = new Label(badge.ToString());
                _badge.AddToClassList("md3-nav-drawer-item__badge");
                _badge.pickingMode = PickingMode.Ignore;
                Add(_badge);
            }

            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<MouseEnterEvent>(e => { _hovered = true; ApplyColors(); });
            RegisterCallback<MouseLeaveEvent>(e => { _hovered = false; _pressed = false; ApplyColors(); });
            RegisterCallback<MouseDownEvent>(e =>
            {
                _pressed = true;
                ApplyColors();
                var local = this.WorldToLocal(e.mousePosition);
                MD3Ripple.Spawn(this, new Vector2(local.x, local.y),
                    _theme != null ? _theme.OnSecondaryContainer : Color.white);
            });
            RegisterCallback<MouseUpEvent>(e => { _pressed = false; ApplyColors(); });
            RegisterCallback<ClickEvent>(OnClick);
        }

        void SetUxmlBadge(int value)
        {
            if (_badge == null && value > 0)
            {
                _badge = new Label();
                _badge.AddToClassList("md3-nav-drawer-item__badge");
                _badge.pickingMode = PickingMode.Ignore;
                Add(_badge);
            }
            if (_badge != null)
            {
                _badge.text = value.ToString();
                _badge.style.display = value > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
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

            Color bg, fg;
            if (_selected)
            {
                bg = _useSharedHighlight ? Color.clear : _theme.SecondaryContainer;
                fg = _theme.OnSecondaryContainer;
                _label.style.unityFontStyleAndWeight = FontStyle.Bold;
            }
            else
            {
                bg = Color.clear;
                fg = _theme.OnSurfaceVariant;
                _label.style.unityFontStyleAndWeight = FontStyle.Normal;
            }

            if (_pressed)
                bg = _theme.PressOverlay(bg, fg);
            else if (_hovered)
                bg = _theme.HoverOverlay(bg, fg);

            style.backgroundColor = bg;
            _icon.style.color = fg;
            _label.style.color = fg;
            if (_badge != null) _badge.style.color = fg;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }

    public class MD3NavDrawer : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3NavDrawer, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3NavDrawer>
        {
            readonly UxmlStringAttributeDescription _labels = new UxmlStringAttributeDescription { name = "labels", defaultValue = "Home|Settings" };
            readonly UxmlStringAttributeDescription _icons = new UxmlStringAttributeDescription { name = "icons", defaultValue = "Home|Settings" };
            readonly UxmlIntAttributeDescription _selected = new UxmlIntAttributeDescription { name = "selected-index", defaultValue = 0 };
            readonly UxmlStringAttributeDescription _badges = new UxmlStringAttributeDescription { name = "badges", defaultValue = "" };

            public override MD3NavDrawer CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3NavDrawer(UxmlEntries(MD3Uxml.ParseList(_labels.GetValueFromBag(bag, cc)), MD3Uxml.ParseList(_icons.GetValueFromBag(bag, cc)), MD3Uxml.ParseList(_badges.GetValueFromBag(bag, cc))), _selected.GetValueFromBag(bag, cc));

            public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(element, bag, cc);
                var el = (MD3NavDrawer)element;
                el.SetUxmlEntries(UxmlEntries(MD3Uxml.ParseList(_labels.GetValueFromBag(bag, cc)), MD3Uxml.ParseList(_icons.GetValueFromBag(bag, cc)), MD3Uxml.ParseList(_badges.GetValueFromBag(bag, cc))), _selected.GetValueFromBag(bag, cc));
                el.EnableUxmlChildren();
            }
        }

        public event Action<int> changed;

        readonly List<MD3NavDrawerItem> _items = new List<MD3NavDrawerItem>();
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

        public MD3NavDrawer() : this(new[] { (MD3Icon.Home, "Home", 0), (MD3Icon.Settings, "Settings", 0) }) { }

        public MD3NavDrawer((string icon, string label, int badge)[] entries, int selectedIndex = 0, Action<int> onChanged = null)
        {
            _selectedIndex = selectedIndex;
            if (onChanged != null) changed += onChanged;

            AddToClassList("md3-nav-drawer");
            style.flexShrink = 0;

            // Shared sliding highlight
            _highlight = new VisualElement();
            _highlight.AddToClassList("md3-nav-drawer__highlight");
            _highlight.pickingMode = PickingMode.Ignore;
            _highlight.style.position = Position.Absolute;
            _highlight.style.left = 0;
            _highlight.style.right = 0;
            _highlight.style.height = 56;
            _highlight.style.borderTopLeftRadius = 28;
            _highlight.style.borderTopRightRadius = 28;
            _highlight.style.borderBottomLeftRadius = 28;
            _highlight.style.borderBottomRightRadius = 28;
            Add(_highlight);

            for (int i = 0; i < entries.Length; i++)
            {
                var item = new MD3NavDrawerItem(entries[i].icon, entries[i].label, entries[i].badge, i == selectedIndex);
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

        static (string icon, string label, int badge)[] UxmlEntries(string[] labels, string[] icons, string[] badges)
        {
            var entries = new (string icon, string label, int badge)[labels.Length];
            for (int i = 0; i < labels.Length; i++)
                entries[i] = (MD3Uxml.ResolveIcon(i < icons.Length ? icons[i] : MD3Icon.Home), labels[i], i < badges.Length && int.TryParse(badges[i], out var badge) ? badge : 0);
            return entries;
        }

        bool _uxmlChildrenEnabled;
        bool _uxmlHasAuthoredChildren;
        readonly Dictionary<MD3NavDrawerItem, Action<bool>> _uxmlChildHandlers = new Dictionary<MD3NavDrawerItem, Action<bool>>();

        void SetUxmlEntries((string icon, string label, int badge)[] entries, int selectedIndex)
        {
            _selectedIndex = selectedIndex;
            if (!_uxmlHasAuthoredChildren)
            {
                bool same = entries.Length == _items.Count;
                for (int i = 0; same && i < entries.Length; i++)
                    same = entries[i].label == _items[i].Text && entries[i].icon == _items[i].Icon
                        && entries[i].badge == _items[i].Badge;
                if (!same)
                {
                    foreach (var item in _items) item.RemoveFromHierarchy();
                    _items.Clear();
                    for (int i = 0; i < entries.Length; i++)
                    {
                        var item = new MD3NavDrawerItem(entries[i].icon, entries[i].label, entries[i].badge, i == selectedIndex);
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
            var children = new List<MD3NavDrawerItem>();
            foreach (var child in Children())
                if (child is MD3NavDrawerItem item) children.Add(item);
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

            var item = _items[_selectedIndex];
            var itemBound = item.worldBound;
            var drawerBound = this.worldBound;

            if (drawerBound.height <= 0 || itemBound.height <= 0) return;

            float targetTop = itemBound.y - drawerBound.y;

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

            _highlight.style.backgroundColor = _theme.SecondaryContainer;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
