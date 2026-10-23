using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3SearchBar : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3SearchBar, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3SearchBar>
        {
            readonly UxmlStringAttributeDescription _placeholder = new UxmlStringAttributeDescription { name = "placeholder", defaultValue = "Search..." };
            readonly UxmlStringAttributeDescription _value = new UxmlStringAttributeDescription { name = "value", defaultValue = "" };
            readonly UxmlStringAttributeDescription _suggestions = new UxmlStringAttributeDescription { name = "suggestions", defaultValue = "" };

            public override MD3SearchBar CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3SearchBar(_placeholder.GetValueFromBag(bag, cc));

            public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(element, bag, cc);
                var el = (MD3SearchBar)element;
                el.SetUxmlPlaceholder(_placeholder.GetValueFromBag(bag, cc));
                el._input.SetValueWithoutNotify(_value.GetValueFromBag(bag, cc));
                el.UpdateClearButton();
                el.CloseDropdown();
                el._suggestions = MD3Uxml.ParseList(_suggestions.GetValueFromBag(bag, cc));
                el.RebuildDropdownItems();
            }
        }

        public event Action<string> searchChanged;
        public event Action<int> suggestionSelected;

        readonly VisualElement _container;
        readonly Label _searchIcon;
        readonly TextField _input;
        readonly Label _clearBtn;
        readonly VisualElement _dropdown;
        readonly List<MD3MenuItem> _menuItems = new List<MD3MenuItem>();
        string[] _suggestions = Array.Empty<string>();
        VisualElement _scrim;
        MD3AnimationHandle _dropdownAnim;
        MD3Theme _theme;
        bool _dropdownOpen;

        public string Value
        {
            get => _input.value;
            set
            {
                _input.value = value;
                UpdateClearButton();
            }
        }

        public MD3SearchBar() : this("Search...") { }

        public MD3SearchBar(string placeholder = "Search...", Action<string> onSearchChanged = null)
        {
            if (onSearchChanged != null) searchChanged += onSearchChanged;

            AddToClassList("md3-search-bar");

            // Container (pill shape)
            _container = new VisualElement();
            _container.AddToClassList("md3-search-bar__container");

            // Search icon
            _searchIcon = new Label(MD3Icon.Search);
            _searchIcon.AddToClassList("md3-search-bar__icon");
            _searchIcon.pickingMode = PickingMode.Ignore;
            MD3Icon.Apply(_searchIcon);
            _container.Add(_searchIcon);

            // Input
            _input = new TextField();
            _input.AddToClassList("md3-search-bar__input");
            var inputField = _input.Q<VisualElement>(className: "unity-text-field__input");
            if (inputField != null)
            {
                inputField.style.borderTopWidth = 0;
                inputField.style.borderBottomWidth = 0;
                inputField.style.borderLeftWidth = 0;
                inputField.style.borderRightWidth = 0;
                inputField.style.backgroundColor = Color.clear;
            }
            _input.RegisterValueChangedCallback(e =>
            {
                UpdateClearButton();
                searchChanged?.Invoke(e.newValue);
                if (_suggestions.Length > 0 && !string.IsNullOrEmpty(e.newValue))
                    OpenDropdown();
                else
                    CloseDropdown();
            });
            _container.Add(_input);

            // Clear button
            _clearBtn = new Label(MD3Icon.Close);
            _clearBtn.AddToClassList("md3-search-bar__clear");
            MD3Icon.Apply(_clearBtn, 18f);
            _clearBtn.RegisterCallback<ClickEvent>(e =>
            {
                e.StopPropagation();
                Clear();
            });
            _clearBtn.style.display = DisplayStyle.None;
            _container.Add(_clearBtn);

            Add(_container);

            // Dropdown (not added to hierarchy — added to themed root on open)
            _dropdown = new VisualElement();
            _dropdown.AddToClassList("md3-search-bar__dropdown");
            _dropdown.style.position = Position.Absolute;

            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        public void SetSuggestions(string[] items)
        {
            _suggestions = items ?? Array.Empty<string>();
            RebuildDropdownItems();

            if (_suggestions.Length > 0 && !string.IsNullOrEmpty(_input.value))
                OpenDropdown();
            else
                CloseDropdown();
        }

        public new void Clear()
        {
            _input.value = "";
            UpdateClearButton();
            CloseDropdown();
            searchChanged?.Invoke("");
        }

        Label _uxmlPlaceholder;

        void SetUxmlPlaceholder(string text)
        {
            if (_uxmlPlaceholder == null)
            {
                _uxmlPlaceholder = new Label();
                _uxmlPlaceholder.AddToClassList("md3-search-bar__placeholder");
                _uxmlPlaceholder.pickingMode = PickingMode.Ignore;
                _uxmlPlaceholder.style.position = Position.Absolute;
                _uxmlPlaceholder.style.left = 0;
                _uxmlPlaceholder.style.top = 0;
                _uxmlPlaceholder.style.bottom = 0;
                _uxmlPlaceholder.style.unityTextAlign = TextAnchor.MiddleLeft;
                _uxmlPlaceholder.style.opacity = 0.6f;
                _input.Add(_uxmlPlaceholder);
                _input.RegisterValueChangedCallback(_ => UpdateUxmlPlaceholder());
                _input.RegisterCallback<FocusInEvent>(_ => _uxmlPlaceholder.style.display = DisplayStyle.None);
                _input.RegisterCallback<FocusOutEvent>(_ => UpdateUxmlPlaceholder());
            }
            _uxmlPlaceholder.text = text;
            UpdateUxmlPlaceholder();
        }

        void UpdateUxmlPlaceholder()
        {
            if (_uxmlPlaceholder == null) return;
            _uxmlPlaceholder.style.display = string.IsNullOrEmpty(_input.value)
                && !string.IsNullOrEmpty(_uxmlPlaceholder.text) ? DisplayStyle.Flex : DisplayStyle.None;
            _uxmlPlaceholder.style.color = _theme?.OnSurfaceVariant ?? Color.gray;
        }

        public void RefreshTheme()
        {
            _theme = ResolveTheme();
            ApplyColors();
        }

        void OnAttach(AttachToPanelEvent evt) => RefreshTheme();

        void UpdateClearButton()
        {
            _clearBtn.style.display = string.IsNullOrEmpty(_input.value)
                ? DisplayStyle.None : DisplayStyle.Flex;
        }

        void RebuildDropdownItems()
        {
            _dropdown.Clear();
            _menuItems.Clear();

            for (int i = 0; i < _suggestions.Length; i++)
            {
                var item = new MD3MenuItem(_suggestions[i]);
                var idx = i;
                item.clicked += () =>
                {
                    _input.value = _suggestions[idx];
                    UpdateClearButton();
                    CloseDropdown();
                    suggestionSelected?.Invoke(idx);
                    searchChanged?.Invoke(_input.value);
                };
                _menuItems.Add(item);
                _dropdown.Add(item);
            }
        }

        void OpenDropdown()
        {
            if (_dropdownOpen) return;
            if (_suggestions.Length == 0) return;
            _dropdownOpen = true;

            // Find themed root
            var themedRoot = MD3Overlay.FindThemedRoot(this);
            if (themedRoot == null) themedRoot = this.parent ?? this;

            // Scrim (transparent click catcher)
            _scrim = MD3Overlay.AddScrim(themedRoot, Color.clear, CloseDropdown);

            // Add dropdown
            _dropdown.style.opacity = 0f;
            _dropdown.style.scale = new Scale(new Vector3(0.95f, 0.95f, 1f));
            MD3Overlay.InheritScope(_dropdown, this);
            themedRoot.Add(_dropdown);

            // Position dropdown below search bar
            MD3Overlay.OnNextGeometry(_dropdown,
                () => MD3Overlay.PlaceBelow(_dropdown, _container, themedRoot, matchWidth: true));

            // Animate in
            _dropdownAnim?.Cancel();
            _dropdownAnim = MD3Animate.FadeScale(_dropdown, 0f, 1f, 0.95f, 1f, 150f, MD3Easing.EaseOut);

            ApplyColors();
        }

        void CloseDropdown()
        {
            if (!_dropdownOpen) return;
            _dropdownOpen = false;

            _dropdownAnim?.Cancel();
            _dropdownAnim = MD3Animate.FadeScale(_dropdown, 1f, 0f, 1f, 0.95f, 100f, MD3Easing.EaseIn, () =>
            {
                _dropdown.RemoveFromHierarchy();
                _scrim?.RemoveFromHierarchy();
                _scrim = null;
            });
        }

        void ApplyColors()
        {
            if (_theme == null) _theme = ResolveTheme();
            if (_theme == null) return;

            _container.style.backgroundColor = _theme.SurfaceContainerHigh;
            _searchIcon.style.color = _theme.OnSurfaceVariant;
            _clearBtn.style.color = _theme.OnSurfaceVariant;
            _input.style.color = _theme.OnSurface;
            var textEl = _input.Q<TextElement>();
            if (textEl != null) textEl.style.color = _theme.OnSurface;
            // placeholder カーソル色
            var placeholder = _input.Q(className: "unity-text-field__placeholder");
            if (placeholder != null) placeholder.style.color = _theme.OnSurfaceVariant;
            _dropdown.style.backgroundColor = _theme.SurfaceContainerHigh;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
