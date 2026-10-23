using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3Dropdown : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Dropdown, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Dropdown>
        {
            readonly UxmlStringAttributeDescription _label = new UxmlStringAttributeDescription { name = "label", defaultValue = "Label" };
            readonly UxmlStringAttributeDescription _options = new UxmlStringAttributeDescription { name = "options", defaultValue = "Option 1|Option 2" };
            readonly UxmlIntAttributeDescription _selected = new UxmlIntAttributeDescription { name = "selected-index", defaultValue = 0 };

            public override MD3Dropdown CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3Dropdown(_label.GetValueFromBag(bag, cc), MD3Uxml.ParseList(_options.GetValueFromBag(bag, cc)), _selected.GetValueFromBag(bag, cc));

            public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(element, bag, cc);
                var el = (MD3Dropdown)element;
                el.ConfigureUxml(_label.GetValueFromBag(bag, cc), MD3Uxml.ParseList(_options.GetValueFromBag(bag, cc)), _selected.GetValueFromBag(bag, cc));
            }
        }

        public event Action<int> changed;

        readonly VisualElement _field;
        readonly Label _labelEl;
        readonly Label _valueEl;
        readonly Label _arrow;
        readonly VisualElement _menu;
        string[] _options;
        string _labelText;
        readonly List<MD3MenuItem> _menuItems = new List<MD3MenuItem>();
        MD3Theme _theme;
        bool _open;
        VisualElement _scrim;
        MD3AnimationHandle _menuAnim;
        VisualElement _shadowAmbient, _shadowKey;

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                if (_selectedIndex == value) return;
                _selectedIndex = value;
                _valueEl.text = _selectedIndex >= 0 && _selectedIndex < _options.Length
                    ? _options[_selectedIndex] : "";
                changed?.Invoke(_selectedIndex);
            }
        }
        int _selectedIndex;

        public MD3Dropdown() : this("Label", new[] { "Option 1", "Option 2" }) { }

        public MD3Dropdown(string label, string[] options, int selectedIndex = 0, Action<int> onChanged = null)
        {
            _options = options;
            _selectedIndex = selectedIndex;
            _labelText = label;
            if (onChanged != null) changed += onChanged;

            AddToClassList("md3-dropdown");

            // Field
            _field = new VisualElement();
            _field.AddToClassList("md3-dropdown__field");

            _labelEl = new Label(label);
            _labelEl.AddToClassList("md3-dropdown__label");
            _labelEl.pickingMode = PickingMode.Ignore;
            _field.Add(_labelEl);

            _valueEl = new Label(selectedIndex >= 0 && selectedIndex < options.Length ? options[selectedIndex] : "");
            _valueEl.AddToClassList("md3-dropdown__value");
            _valueEl.pickingMode = PickingMode.Ignore;
            _field.Add(_valueEl);

            _arrow = new Label(MD3Icon.ArrowDropDown);
            _arrow.AddToClassList("md3-dropdown__arrow");
            _arrow.pickingMode = PickingMode.Ignore;
            MD3Icon.Apply(_arrow, 14f);
            _field.Add(_arrow);

            _field.RegisterCallback<ClickEvent>(e => Toggle());
            Add(_field);

            // Menu (not added to hierarchy — will be added to themed root on open)
            _menu = new VisualElement();
            _menu.AddToClassList("md3-dropdown__menu");
            _menu.style.position = Position.Absolute;

            for (int i = 0; i < options.Length; i++)
            {
                var item = new MD3MenuItem(options[i]);
                var idx = i;
                item.clicked += () =>
                {
                    _selectedIndex = idx;
                    _valueEl.text = _options[idx];
                    Close();
                    changed?.Invoke(_selectedIndex);
                };
                _menuItems.Add(item);
                _menu.Add(item);
            }

            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        void Toggle()
        {
            if (_open) Close(); else Open();
        }

        void Open()
        {
            _open = true;
            _arrow.style.rotate = new Rotate(180f);

            // Find themed root
            var themedRoot = MD3Overlay.FindThemedRoot(this);
            if (themedRoot == null) themedRoot = this.parent ?? this;

            // Add transparent scrim
            _scrim = MD3Overlay.AddScrim(themedRoot, Color.clear, Close);

            // Add menu to themed root
            _menu.style.opacity = 0f;
            _menu.style.scale = new Scale(new Vector3(0.95f, 0.95f, 1f));
            MD3Overlay.InheritScope(_menu, this);
            themedRoot.Add(_menu);
            (_shadowAmbient, _shadowKey) = MD3Elevation.AddSiblingShadow(themedRoot, _menu, 4f, 2);

            // Position menu relative to field
            MD3Overlay.OnNextGeometry(_menu,
                () => MD3Overlay.PlaceBelow(_menu, _field, themedRoot, matchWidth: true));

            // Animate in
            _menuAnim?.Cancel();
            _menuAnim = MD3Animate.FadeScale(_menu, 0f, 1f, 0.95f, 1f, 100f, MD3Easing.EaseOut);

            ApplyColors();
        }

        void Close()
        {
            if (!_open) return;
            _open = false;
            _arrow.style.rotate = new Rotate(0f);

            _menuAnim?.Cancel();
            _menuAnim = MD3Animate.FadeScale(_menu, 1f, 0f, 1f, 0.95f, 70f, MD3Easing.EaseIn, () =>
            {
                _menu.RemoveFromHierarchy();
                _shadowAmbient?.RemoveFromHierarchy();
                _shadowKey?.RemoveFromHierarchy();
                _shadowAmbient = null;
                _shadowKey = null;
                _scrim?.RemoveFromHierarchy();
                _scrim = null;
            });

            ApplyColors();
        }

        void ConfigureUxml(string label, string[] options, int selectedIndex)
        {
            bool same = _options.Length == options.Length;
            for (int i = 0; same && i < options.Length; i++) same = _options[i] == options[i];
            _labelText = label;
            _labelEl.text = label;
            _selectedIndex = selectedIndex;
            if (!same)
            {
                if (_open) Close();
                _options = options;
                _menu.Clear();
                _menuItems.Clear();
                for (int i = 0; i < options.Length; i++)
                {
                    var item = new MD3MenuItem(options[i]);
                    int index = i;
                    item.clicked += () =>
                    {
                        _selectedIndex = index;
                        _valueEl.text = _options[index];
                        Close();
                        changed?.Invoke(index);
                    };
                    _menuItems.Add(item);
                    _menu.Add(item);
                }
            }
            _valueEl.text = selectedIndex >= 0 && selectedIndex < options.Length ? options[selectedIndex] : "";
        }

        public void RefreshTheme()
        {
            _theme = ResolveTheme();
            ApplyColors();
        }

        void OnAttach(AttachToPanelEvent evt) => RefreshTheme();

        void ApplyColors()
        {
            if (_theme == null) _theme = ResolveTheme();
            if (_theme == null) return;

            var borderColor = _open ? _theme.Primary : _theme.Outline;
            _field.style.borderTopColor = borderColor;
            _field.style.borderBottomColor = borderColor;
            _field.style.borderLeftColor = borderColor;
            _field.style.borderRightColor = borderColor;
            if (_open)
                _field.style.borderBottomWidth = 2;
            else
                _field.style.borderBottomWidth = 1;

            _field.style.backgroundColor = Color.clear;
            _valueEl.style.color = _theme.OnSurface;
            _arrow.style.color = _theme.OnSurfaceVariant;

            _labelEl.style.color = _open ? _theme.Primary : _theme.OnSurfaceVariant;
            _labelEl.style.backgroundColor = _theme.Surface;

            _menu.style.backgroundColor = _theme.SurfaceContainerHigh;

            MD3Elevation.UpdateShadowColor(_shadowAmbient, _shadowKey, _theme.IsDark, 2);
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
