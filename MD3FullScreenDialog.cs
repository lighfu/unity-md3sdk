using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3FullScreenDialog : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3FullScreenDialog, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3FullScreenDialog>
        {
            readonly UxmlStringAttributeDescription _title = new UxmlStringAttributeDescription { name = "title", defaultValue = "Full Screen Dialog" };
            readonly UxmlStringAttributeDescription _actionLabel = new UxmlStringAttributeDescription { name = "action-label", defaultValue = null };
            readonly UxmlBoolAttributeDescription _open = new UxmlBoolAttributeDescription { name = "open", defaultValue = false };

            public override MD3FullScreenDialog CreateElement(IUxmlAttributes bag, CreationContext cc)
            {
                var title = _title.GetValueFromBag(bag, cc);
                var actionLabel = _actionLabel.GetValueFromBag(bag, cc);
                var open = _open.GetValueFromBag(bag, cc);
                var element = new MD3FullScreenDialog(title, actionLabel);
                return element;
            }

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var element = (MD3FullScreenDialog)ve;
                element._titleLabel.text = _title.GetValueFromBag(bag, cc);
                element.SetActionLabel(_actionLabel.GetValueFromBag(bag, cc));
                element.style.display = _open.GetValueFromBag(bag, cc) ? DisplayStyle.Flex : DisplayStyle.None;
                base.Init(ve, bag, cc);
            }
        }

        public event Action dismissed;
        public event Action actionClicked;

        readonly VisualElement _container;
        readonly VisualElement _topBar;
        readonly VisualElement _closeBtn;
        readonly Label _titleLabel;
        MD3Button _actionBtn;
        readonly ScrollView _contentScroll;
        MD3Theme _theme;
        MD3AnimationHandle _anim;

        public override VisualElement contentContainer => _contentScroll == null ? this : _contentScroll.contentContainer;

        public VisualElement Content => _contentScroll.contentContainer;

        public MD3FullScreenDialog() : this("Full Screen Dialog") { }

        public MD3FullScreenDialog(string title, string actionLabel = null, Action onAction = null)
        {
            AddToClassList("md3-fullscreen-dialog");

            // Container fills parent
            _container = new VisualElement();
            _container.style.flexGrow = 1;
            _container.style.flexDirection = FlexDirection.Column;

            // Top bar
            _topBar = new VisualElement();
            _topBar.AddToClassList("md3-fullscreen-dialog__top-bar");

            _closeBtn = new VisualElement();
            _closeBtn.AddToClassList("md3-fullscreen-dialog__close");
            var closeLabel = MD3Icon.Create(MD3Icon.Close);
            _closeBtn.Add(closeLabel);
            _closeBtn.RegisterCallback<ClickEvent>(e => Dismiss());
            _topBar.Add(_closeBtn);

            _titleLabel = new Label(title);
            _titleLabel.AddToClassList("md3-fullscreen-dialog__title");
            _titleLabel.pickingMode = PickingMode.Ignore;
            _topBar.Add(_titleLabel);

            if (actionLabel != null)
            {
                _actionBtn = new MD3Button(actionLabel, MD3ButtonStyle.Filled);
                if (onAction != null)
                    _actionBtn.clicked += onAction;
                _actionBtn.clicked += () => actionClicked?.Invoke();
                _topBar.Add(_actionBtn);
            }

            _container.Add(_topBar);

            // Content scroll
            _contentScroll = new ScrollView(ScrollViewMode.Vertical);
            _contentScroll.AddToClassList("md3-fullscreen-dialog__content");
            _container.Add(_contentScroll);

            hierarchy.Add(_container);

            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        public void Show(VisualElement parent)
        {
            style.display = DisplayStyle.Flex;
            parent.Add(this);

            // Slide up from bottom
            _container.style.opacity = 0f;
            EventCallback<GeometryChangedEvent> geoCb = null;
            geoCb = e =>
            {
                _container.UnregisterCallback(geoCb);

                float parentHeight = parent.resolvedStyle.height;
                if (parentHeight <= 0) parentHeight = 600f;

                _container.style.opacity = 1f;
                _container.style.translate = new Translate(0, parentHeight);
                _anim = MD3Animate.Float(this, parentHeight, 0f, 200f, MD3Easing.EaseOut, y =>
                {
                    _container.style.translate = new Translate(0, y);
                });
            };
            _container.RegisterCallback(geoCb);
        }

        public void Dismiss()
        {
            _anim?.Cancel();

            float parentHeight = parent?.resolvedStyle.height ?? 600f;
            if (parentHeight <= 0) parentHeight = 600f;

            _anim = MD3Animate.Float(this, 0f, parentHeight, 150f, MD3Easing.EaseIn, y =>
            {
                _container.style.translate = new Translate(0, y);
            }, () =>
            {
                RemoveFromHierarchy();
                dismissed?.Invoke();
            });
        }

        void SetActionLabel(string text)
        {
            if (_actionBtn == null && text != null)
            {
                _actionBtn = new MD3Button(text, MD3ButtonStyle.Filled);
                _actionBtn.clicked += () => actionClicked?.Invoke();
                _topBar.Add(_actionBtn);
            }
            if (_actionBtn == null) return;
            _actionBtn.Text = text;
            _actionBtn.style.display = text == null ? DisplayStyle.None : DisplayStyle.Flex;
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

            _container.style.backgroundColor = _theme.Surface;
            _topBar.style.backgroundColor = _theme.Surface;
            _topBar.style.borderBottomColor = _theme.OutlineVariant;
            _closeBtn.style.color = _theme.OnSurface;
            _titleLabel.style.color = _theme.OnSurface;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
}
