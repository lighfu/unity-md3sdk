using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3Badge : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Badge, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Badge>
        {
            readonly UxmlStringAttributeDescription _text = new UxmlStringAttributeDescription { name = "text", defaultValue = null };
            readonly UxmlIntAttributeDescription _count = new UxmlIntAttributeDescription { name = "count", defaultValue = 0 };

            public override MD3Badge CreateElement(IUxmlAttributes bag, CreationContext cc)
                => MD3Uxml.TryGetAttribute(bag, cc, "text", out _) ? new MD3Badge(_text.GetValueFromBag(bag, cc)) : MD3Uxml.TryGetAttribute(bag, cc, "count", out _) ? new MD3Badge(_count.GetValueFromBag(bag, cc)) : new MD3Badge();

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var el = (MD3Badge)ve;
                bool hasText = MD3Uxml.TryGetAttribute(bag, cc, "text", out _);
                bool hasCount = MD3Uxml.TryGetAttribute(bag, cc, "count", out _);
                el.EnableInClassList("md3-badge--dot", !hasText && !hasCount);
                el.EnableInClassList("md3-badge--label", hasText || hasCount);
                if (hasText || hasCount)
                {
                    if (el._label == null) el.CreateLabel();
                    int count = _count.GetValueFromBag(bag, cc);
                    el._label.text = hasText ? _text.GetValueFromBag(bag, cc) : count > 99 ? "99+" : count.ToString();
                    el._label.style.display = DisplayStyle.Flex;
                }
                else if (el._label != null) el._label.style.display = DisplayStyle.None;
                if (el.panel != null) el.ApplyColors();
                base.Init(ve, bag, cc);
            }
        }

        Label _label;
        MD3Theme _theme;

        /// <summary>Dot badge (no text)</summary>
        public MD3Badge()
        {
            AddToClassList("md3-badge");
            AddToClassList("md3-badge--dot");
            _label = null;
            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        /// <summary>Numeric badge — shows count (99+ if over 99)</summary>
        public MD3Badge(int count)
        {
            AddToClassList("md3-badge");
            AddToClassList("md3-badge--label");

            string text = count > 99 ? "99+" : count.ToString();
            _label = new Label(text);
            _label.pickingMode = PickingMode.Ignore;
            _label.style.fontSize = 10;
            _label.style.unityFontStyleAndWeight = FontStyle.Bold;
            _label.style.unityTextAlign = TextAnchor.MiddleCenter;
            _label.style.marginLeft = 0;
            _label.style.marginRight = 0;
            _label.style.marginTop = 0;
            _label.style.marginBottom = 0;
            _label.style.paddingLeft = 0;
            _label.style.paddingRight = 0;
            _label.style.paddingTop = 0;
            _label.style.paddingBottom = 0;
            Add(_label);
            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        /// <summary>Text badge — shows arbitrary text</summary>
        public MD3Badge(string text)
        {
            AddToClassList("md3-badge");
            AddToClassList("md3-badge--label");

            _label = new Label(text);
            _label.pickingMode = PickingMode.Ignore;
            _label.style.fontSize = 10;
            _label.style.unityFontStyleAndWeight = FontStyle.Bold;
            _label.style.unityTextAlign = TextAnchor.MiddleCenter;
            _label.style.marginLeft = 0;
            _label.style.marginRight = 0;
            _label.style.marginTop = 0;
            _label.style.marginBottom = 0;
            _label.style.paddingLeft = 0;
            _label.style.paddingRight = 0;
            _label.style.paddingTop = 0;
            _label.style.paddingBottom = 0;
            Add(_label);
            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        void CreateLabel()
        {
            _label = new Label();
            _label.pickingMode = PickingMode.Ignore;
            _label.style.fontSize = 10;
            _label.style.unityFontStyleAndWeight = FontStyle.Bold;
            _label.style.unityTextAlign = TextAnchor.MiddleCenter;
            _label.style.marginLeft = _label.style.marginRight = _label.style.marginTop = _label.style.marginBottom = 0f;
            _label.style.paddingLeft = _label.style.paddingRight = _label.style.paddingTop = _label.style.paddingBottom = 0f;
            Add(_label);
        }

        public void RefreshTheme()
        {
            _theme = ResolveTheme();
            ApplyColors();
        }

        void OnAttach(AttachToPanelEvent evt)
        {
            RefreshTheme();
        }

        void ApplyColors()
        {
            if (_theme == null) _theme = ResolveTheme();
            if (_theme == null) return;

            style.backgroundColor = _theme.Error;
            if (_label != null)
                _label.style.color = _theme.OnError;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
