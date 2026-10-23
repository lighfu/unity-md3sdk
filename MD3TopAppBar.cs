using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3TopAppBar : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3TopAppBar, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3TopAppBar>
        {
            readonly UxmlStringAttributeDescription _title = new UxmlStringAttributeDescription { name = "title", defaultValue = "Title" };
            readonly UxmlStringAttributeDescription _navIcon = new UxmlStringAttributeDescription { name = "nav-icon", defaultValue = null };

            public override MD3TopAppBar CreateElement(IUxmlAttributes bag, CreationContext cc)
            {
                var title = _title.GetValueFromBag(bag, cc);
                var navIcon = _navIcon.GetValueFromBag(bag, cc);
                var element = new MD3TopAppBar(title, MD3Uxml.ResolveIcon(navIcon));
                return element;
            }

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var element = (MD3TopAppBar)ve;
                element.Title = _title.GetValueFromBag(bag, cc);
                element._navIcon.text = MD3Uxml.ResolveIcon(_navIcon.GetValueFromBag(bag, cc)) ?? MD3Icon.ArrowBack;
                base.Init(ve, bag, cc);
            }
        }

        public event Action navigationClicked;

        readonly VisualElement _nav;
        readonly Label _navIcon;
        readonly Label _title;
        readonly VisualElement _actions;
        MD3Theme _theme;
        bool _navHovered;

        public string Title
        {
            get => _title.text;
            set => _title.text = value;
        }

        public override VisualElement contentContainer => _actions ?? this;

        public VisualElement Actions => _actions;

        public MD3TopAppBar() : this("Title") { }

        public MD3TopAppBar(string title, string navIcon = null)
        {
            AddToClassList("md3-top-app-bar");

            _nav = new VisualElement();
            _nav.AddToClassList("md3-top-app-bar__nav");

            _navIcon = new Label(navIcon ?? MD3Icon.ArrowBack);
            _navIcon.AddToClassList("md3-top-app-bar__nav-icon");
            _navIcon.pickingMode = PickingMode.Ignore;
            MD3Icon.Apply(_navIcon);
            _nav.Add(_navIcon);

            _nav.RegisterCallback<MouseEnterEvent>(e => { _navHovered = true; ApplyColors(); });
            _nav.RegisterCallback<MouseLeaveEvent>(e => { _navHovered = false; ApplyColors(); });
            _nav.RegisterCallback<MouseDownEvent>(e =>
                MD3Ripple.Spawn(_nav, e, _theme != null ? _theme.OnSurface : Color.white));
            _nav.RegisterCallback<ClickEvent>(e => navigationClicked?.Invoke());
            hierarchy.Add(_nav);

            _title = new Label(title);
            _title.AddToClassList("md3-top-app-bar__title");
            _title.pickingMode = PickingMode.Ignore;
            hierarchy.Add(_title);

            _actions = new VisualElement();
            _actions.AddToClassList("md3-top-app-bar__actions");
            hierarchy.Add(_actions);

            RegisterCallback<AttachToPanelEvent>(OnAttach);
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

            style.backgroundColor = _theme.Surface;
            _title.style.color = _theme.OnSurface;
            _navIcon.style.color = _theme.OnSurface;

            var navBg = Color.clear;
            if (_navHovered) navBg = _theme.HoverOverlay(navBg, _theme.OnSurface);
            _nav.style.backgroundColor = navBg;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
