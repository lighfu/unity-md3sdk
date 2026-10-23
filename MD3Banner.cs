using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3Banner : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Banner, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Banner>
        {
            readonly UxmlStringAttributeDescription _message = new UxmlStringAttributeDescription { name = "message", defaultValue = "Information message." };
            readonly UxmlStringAttributeDescription _icon = new UxmlStringAttributeDescription { name = "icon", defaultValue = null };
            readonly UxmlStringAttributeDescription _actionLabel = new UxmlStringAttributeDescription { name = "action-label", defaultValue = null };

            public override MD3Banner CreateElement(IUxmlAttributes bag, CreationContext cc)
            {
                var message = _message.GetValueFromBag(bag, cc);
                var icon = _icon.GetValueFromBag(bag, cc);
                var actionLabel = _actionLabel.GetValueFromBag(bag, cc);
                var element = new MD3Banner(message, MD3Uxml.ResolveIcon(icon), actionLabel);
                return element;
            }

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var element = (MD3Banner)ve;
                element._message.text = _message.GetValueFromBag(bag, cc);
                element._icon.text = MD3Uxml.ResolveIcon(_icon.GetValueFromBag(bag, cc)) ?? MD3Icon.Warning;
                element.SetActionLabel(_actionLabel.GetValueFromBag(bag, cc));
                base.Init(ve, bag, cc);
            }
        }

        public event Action actionClicked;
        MD3Button _actionButton;
        readonly Label _icon;
        readonly Label _message;
        readonly VisualElement _actions;
        MD3Theme _theme;

        public override VisualElement contentContainer => _actions ?? this;

        public VisualElement Actions => _actions;

        public MD3Banner() : this("Information message.") { }

        public MD3Banner(string message, string icon = null, string actionLabel = null, Action onAction = null)
        {
            AddToClassList("md3-banner");

            _icon = new Label(icon ?? MD3Icon.Warning);
            _icon.AddToClassList("md3-banner__icon");
            _icon.pickingMode = PickingMode.Ignore;
            MD3Icon.Apply(_icon);
            hierarchy.Add(_icon);

            var body = new VisualElement();
            body.AddToClassList("md3-banner__body");
            body.pickingMode = PickingMode.Ignore;

            _message = new Label(message);
            _message.AddToClassList("md3-banner__message");
            _message.pickingMode = PickingMode.Ignore;
            body.Add(_message);

            _actions = new VisualElement();
            _actions.AddToClassList("md3-banner__actions");

            if (actionLabel != null)
            {
                _actionButton = new MD3Button(actionLabel, MD3ButtonStyle.Text);
                _actionButton.clicked += () => { onAction?.Invoke(); actionClicked?.Invoke(); };
                _actions.Add(_actionButton);
            }
            body.Add(_actions);
            hierarchy.Add(body);

            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        void SetActionLabel(string text)
        {
            if (_actionButton == null && text != null)
            {
                _actionButton = new MD3Button(text, MD3ButtonStyle.Text);
                _actionButton.clicked += () => actionClicked?.Invoke();
                _actions.Add(_actionButton);
            }
            if (_actionButton == null) return;
            _actionButton.Text = text;
            _actionButton.style.display = text == null ? DisplayStyle.None : DisplayStyle.Flex;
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
            style.borderBottomColor = _theme.OutlineVariant;
            _icon.style.color = _theme.OnSurfaceVariant;
            _message.style.color = _theme.OnSurface;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
