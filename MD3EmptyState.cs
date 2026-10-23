using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3EmptyState : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3EmptyState, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3EmptyState>
        {
            readonly UxmlStringAttributeDescription _title = new UxmlStringAttributeDescription { name = "title", defaultValue = "Empty" };
            readonly UxmlStringAttributeDescription _description = new UxmlStringAttributeDescription { name = "description", defaultValue = "Nothing here yet" };
            readonly UxmlStringAttributeDescription _icon = new UxmlStringAttributeDescription { name = "icon", defaultValue = null };

            public override MD3EmptyState CreateElement(IUxmlAttributes bag, CreationContext cc)
            {
                var title = _title.GetValueFromBag(bag, cc);
                var description = _description.GetValueFromBag(bag, cc);
                var icon = _icon.GetValueFromBag(bag, cc);
                return new MD3EmptyState(title, description, MD3Uxml.ResolveIcon(icon));
            }

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var element = (MD3EmptyState)ve;
                element.SetContent(_title.GetValueFromBag(bag, cc), _description.GetValueFromBag(bag, cc), MD3Uxml.ResolveIcon(_icon.GetValueFromBag(bag, cc)));
                base.Init(ve, bag, cc);
            }
        }

        Label _icon;
        readonly Label _title;
        Label _description;
        MD3Theme _theme;

        public MD3EmptyState() : this("Empty", "Nothing here yet") { }

        public MD3EmptyState(string title, string description = null, string icon = null)
        {
            AddToClassList("md3-empty-state");

            if (icon != null)
            {
                _icon = new Label(icon);
                _icon.AddToClassList("md3-empty-state__icon");
                _icon.pickingMode = PickingMode.Ignore;
                MD3Icon.Apply(_icon, 48f);
                Add(_icon);
            }

            _title = new Label(title);
            _title.AddToClassList("md3-empty-state__title");
            _title.pickingMode = PickingMode.Ignore;
            Add(_title);

            if (description != null)
            {
                _description = new Label(description);
                _description.AddToClassList("md3-empty-state__description");
                _description.pickingMode = PickingMode.Ignore;
                Add(_description);
            }

            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        void SetContent(string title, string description, string icon)
        {
            _title.text = title;
            if (_description == null && description != null)
            {
                _description = new Label();
                _description.AddToClassList("md3-empty-state__description");
                _description.pickingMode = PickingMode.Ignore;
                hierarchy.Add(_description);
            }
            if (_description != null)
            {
                _description.text = description;
                _description.style.display = description == null ? DisplayStyle.None : DisplayStyle.Flex;
            }
            if (_icon == null && icon != null)
            {
                _icon = new Label();
                _icon.AddToClassList("md3-empty-state__icon");
                _icon.pickingMode = PickingMode.Ignore;
                MD3Icon.Apply(_icon, 48f);
                hierarchy.Insert(0, _icon);
            }
            if (_icon != null)
            {
                _icon.text = icon;
                _icon.style.display = icon == null ? DisplayStyle.None : DisplayStyle.Flex;
            }
            ApplyColors();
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

            if (_icon != null) _icon.style.color = _theme.OnSurfaceVariant;
            _title.style.color = _theme.OnSurface;
            if (_description != null) _description.style.color = _theme.OnSurfaceVariant;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
