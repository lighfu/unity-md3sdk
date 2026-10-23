using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3Tooltip : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Tooltip, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Tooltip>
        {
            readonly UxmlStringAttributeDescription _text = new UxmlStringAttributeDescription { name = "text", defaultValue = "" };
            readonly UxmlBoolAttributeDescription _rich = new UxmlBoolAttributeDescription { name = "rich", defaultValue = false };
            readonly UxmlStringAttributeDescription _title = new UxmlStringAttributeDescription { name = "title", defaultValue = "" };
            readonly UxmlStringAttributeDescription _description = new UxmlStringAttributeDescription { name = "description", defaultValue = "" };
            readonly UxmlStringAttributeDescription _actionLabel = new UxmlStringAttributeDescription { name = "action-label", defaultValue = null };
            readonly UxmlBoolAttributeDescription _open = new UxmlBoolAttributeDescription { name = "open", defaultValue = false };

            public override MD3Tooltip CreateElement(IUxmlAttributes bag, CreationContext cc)
            {
                var text = _text.GetValueFromBag(bag, cc);
                var rich = _rich.GetValueFromBag(bag, cc);
                var title = _title.GetValueFromBag(bag, cc);
                var description = _description.GetValueFromBag(bag, cc);
                var actionLabel = _actionLabel.GetValueFromBag(bag, cc);
                var open = _open.GetValueFromBag(bag, cc);
                return rich ? MD3Tooltip.Rich(title, description, actionLabel) : MD3Tooltip.Plain(text);
            }

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var element = (MD3Tooltip)ve;
                element.Configure(_rich.GetValueFromBag(bag, cc), _text.GetValueFromBag(bag, cc), _title.GetValueFromBag(bag, cc), _description.GetValueFromBag(bag, cc), _actionLabel.GetValueFromBag(bag, cc));
                element.style.display = _open.GetValueFromBag(bag, cc) ? DisplayStyle.Flex : DisplayStyle.None;
                base.Init(ve, bag, cc);
            }
        }

        bool _isRich;
        Action _onAction;
        public event Action actionClicked;
        Label _text;
        Label _title;
        Label _description;
        Label _actionLabel;
        MD3Theme _theme;
        MD3AnimationHandle _animHandle;

        public MD3Tooltip() : this(false) { }

        MD3Tooltip(bool isRich)
        {
            _isRich = isRich;
            AddToClassList("md3-tooltip");
            if (isRich) AddToClassList("md3-tooltip--rich");

            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        public static MD3Tooltip Plain(string text)
        {
            var tip = new MD3Tooltip(false);
            tip.Configure(false, text, null, null, null);
            return tip;
        }

        public static MD3Tooltip Rich(string title, string description, string actionLabel = null, Action onAction = null)
        {
            var tip = new MD3Tooltip(true) { _onAction = onAction };
            tip.Configure(true, null, title, description, actionLabel);
            return tip;
        }

        void Configure(bool rich, string text, string title, string description, string actionLabel)
        {
            _isRich = rich;
            EnableInClassList("md3-tooltip--rich", rich);
            ConfigureLabel(ref _text, "md3-tooltip__text", text, !rich);
            ConfigureLabel(ref _title, "md3-tooltip__title", title, rich);
            ConfigureLabel(ref _description, "md3-tooltip__description", description, rich);
            bool createAction = _actionLabel == null;
            ConfigureLabel(ref _actionLabel, "md3-tooltip__action-label", actionLabel, rich && actionLabel != null);
            if (createAction)
            {
                _actionLabel.pickingMode = PickingMode.Position;
                _actionLabel.RegisterCallback<ClickEvent>(_ => { _onAction?.Invoke(); actionClicked?.Invoke(); Hide(); });
            }
            ApplyColors();
        }

        void ConfigureLabel(ref Label label, string className, string text, bool visible)
        {
            if (label == null)
            {
                label = new Label();
                label.AddToClassList(className);
                label.pickingMode = PickingMode.Ignore;
                hierarchy.Add(label);
            }
            label.text = text;
            label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void ShowAt(VisualElement anchor)
        {
            style.display = DisplayStyle.Flex;
            // Find the themed root (element with md3-dark/md3-light class)
            var themedRoot = MD3Overlay.FindThemedRoot(anchor);
            if (themedRoot == null) themedRoot = anchor.parent ?? anchor;
            MD3Overlay.InheritScope(this, anchor);
            themedRoot.Add(this);

            // Position below the anchor (one-shot geometry callback)
            MD3Overlay.OnNextGeometry(this, () => MD3Overlay.PlaceBelow(this, anchor, themedRoot, 4f));

            // Animate in
            style.opacity = 0f;
            style.scale = new Scale(new Vector3(0.9f, 0.9f, 1f));
            _animHandle = MD3Animate.FadeScale(this, 0f, 1f, 0.9f, 1f, 150f, MD3Easing.EaseOut);
        }

        public void Hide()
        {
            _animHandle?.Cancel();
            _animHandle = MD3Animate.FadeScale(this, 1f, 0f, 1f, 0.9f, 100f, MD3Easing.EaseIn,
                () => RemoveFromHierarchy());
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

            if (_isRich)
            {
                style.backgroundColor = _theme.SurfaceContainerHigh;
                if (_title != null) _title.style.color = _theme.OnSurface;
                if (_description != null) _description.style.color = _theme.OnSurfaceVariant;
                if (_actionLabel != null) _actionLabel.style.color = _theme.Primary;
            }
            else
            {
                style.backgroundColor = _theme.InverseSurface;
                if (_text != null) _text.style.color = _theme.InverseOnSurface;
            }
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
