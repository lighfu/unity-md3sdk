using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3Divider : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Divider, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Divider>
        {
            readonly UxmlFloatAttributeDescription _inset = new UxmlFloatAttributeDescription { name = "inset", defaultValue = 0f };

            public override MD3Divider CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3Divider(_inset.GetValueFromBag(bag, cc));

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var el = (MD3Divider)ve;
                el.style.marginLeft = _inset.GetValueFromBag(bag, cc);
                base.Init(ve, bag, cc);
            }
        }

        MD3Theme _theme;

        public MD3Divider() : this(0f) { }

        public MD3Divider(float inset)
        {
            AddToClassList("md3-divider");
            style.marginLeft = inset;

            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        public void RefreshTheme()
        {
            _theme = ResolveTheme();
            ApplyColors();
        }

        void OnAttach(AttachToPanelEvent evt)
        {
            _theme = ResolveTheme();
            ApplyColors();
        }

        void ApplyColors()
        {
            if (_theme == null) _theme = ResolveTheme();
            if (_theme == null) return;

            style.backgroundColor = _theme.OutlineVariant;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
