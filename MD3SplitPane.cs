using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public enum MD3SplitDirection { Horizontal, Vertical }

    /// <summary>
    /// Resizable split pane with a draggable divider.
    /// Contains two panels whose sizes can be adjusted by dragging.
    /// </summary>
    public class MD3SplitPane : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3SplitPane, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3SplitPane>
        {
            readonly UxmlEnumAttributeDescription<MD3SplitDirection> _direction = new UxmlEnumAttributeDescription<MD3SplitDirection> { name = "direction", defaultValue = MD3SplitDirection.Horizontal };
            readonly UxmlFloatAttributeDescription _ratio = new UxmlFloatAttributeDescription { name = "initial-ratio", defaultValue = 0.5f };
            readonly UxmlFloatAttributeDescription _minFirst = new UxmlFloatAttributeDescription { name = "min-first", defaultValue = 100f };
            readonly UxmlFloatAttributeDescription _minSecond = new UxmlFloatAttributeDescription { name = "min-second", defaultValue = 100f };

            public override MD3SplitPane CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3SplitPane { _declarative = true };

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var el = (MD3SplitPane)ve;
                el._direction = _direction.GetValueFromBag(bag, cc);
                el._initialRatio = Mathf.Clamp01(_ratio.GetValueFromBag(bag, cc));
                el._minFirst = Mathf.Max(0f, _minFirst.GetValueFromBag(bag, cc));
                el._minSecond = Mathf.Max(0f, _minSecond.GetValueFromBag(bag, cc));
                el._pendingInitialLayout = true;
                bool horizontal = el._direction == MD3SplitDirection.Horizontal;
                el.style.flexDirection = horizontal ? FlexDirection.Row : FlexDirection.Column;
                el._first.style.width = StyleKeyword.Null;
                el._first.style.height = StyleKeyword.Null;
                el._handle.style.width = horizontal ? new StyleLength(12f) : new StyleLength(StyleKeyword.Null);
                el._handle.style.height = horizontal ? new StyleLength(StyleKeyword.Null) : new StyleLength(12f);
                el._handleBar.style.width = horizontal ? 4f : 32f;
                el._handleBar.style.height = horizontal ? 32f : 4f;
                base.Init(ve, bag, cc);
                using (var evt = GeometryChangedEvent.GetPooled(Rect.zero, el.layout)) el.ApplyInitialRatio(evt);
            }
        }

        public event Action<float> ratioChanged;

        readonly VisualElement _first;
        readonly VisualElement _second;
        readonly VisualElement _handle;
        readonly VisualElement _handleBar;
        MD3SplitDirection _direction;
        float _initialRatio;
        bool _pendingInitialLayout = true;
        bool _declarative;
        MD3Theme _theme;
        bool _dragging;
        float _dragStartPos;
        float _dragStartSize;
        float _minFirst;
        float _minSecond;

        /// <summary>The first (left or top) panel. Add your content here.</summary>
        public VisualElement First => _first;

        /// <summary>The second (right or bottom) panel. Add your content here.</summary>
        public VisualElement Second => _second;

        /// <summary>Current ratio (0..1) of first panel size to total size.</summary>
        public float Ratio
        {
            get
            {
                float total = _direction == MD3SplitDirection.Horizontal
                    ? resolvedStyle.width : resolvedStyle.height;
                if (float.IsNaN(total) || total <= 0) return 0.5f;
                float firstSize = _direction == MD3SplitDirection.Horizontal
                    ? _first.resolvedStyle.width : _first.resolvedStyle.height;
                if (float.IsNaN(firstSize)) return 0.5f;
                return Mathf.Clamp01(firstSize / total);
            }
        }

        public MD3SplitPane() : this(MD3SplitDirection.Horizontal) { }

        /// <param name="direction">Horizontal = left|right, Vertical = top|bottom</param>
        /// <param name="initialRatio">Initial size ratio of the first panel (0..1)</param>
        /// <param name="minFirst">Minimum size in px of the first panel</param>
        /// <param name="minSecond">Minimum size in px of the second panel</param>
        public MD3SplitPane(MD3SplitDirection direction = MD3SplitDirection.Horizontal,
            float initialRatio = 0.5f, float minFirst = 100f, float minSecond = 100f)
        {
            _direction = direction;
            _initialRatio = initialRatio;
            _minFirst = minFirst;
            _minSecond = minSecond;

            AddToClassList("md3-split-pane");
            style.flexGrow = 1;
            style.flexDirection = direction == MD3SplitDirection.Horizontal
                ? FlexDirection.Row : FlexDirection.Column;

            // First panel
            _first = new VisualElement();
            _first.AddToClassList("md3-split-pane__first");
            _first.style.flexGrow = 0;
            _first.style.flexShrink = 0;
            _first.style.overflow = Overflow.Hidden;
            Add(_first);

            // Handle
            _handle = new VisualElement();
            _handle.AddToClassList("md3-split-pane__handle");
            _handle.style.flexShrink = 0;
            _handle.style.alignItems = Align.Center;
            _handle.style.justifyContent = Justify.Center;

            if (direction == MD3SplitDirection.Horizontal)
            {
                _handle.style.width = 12;
                _handle.style.cursor = StyleKeyword.None;
            }
            else
            {
                _handle.style.height = 12;
                _handle.style.cursor = StyleKeyword.None;
            }
            Add(_handle);

            // Handle visual bar
            _handleBar = new VisualElement();
            _handleBar.AddToClassList("md3-split-pane__handle-bar");
            _handleBar.pickingMode = PickingMode.Ignore;
            if (direction == MD3SplitDirection.Horizontal)
            {
                _handleBar.style.width = 4;
                _handleBar.style.height = 32;
                _handleBar.Radius(2);
            }
            else
            {
                _handleBar.style.width = 32;
                _handleBar.style.height = 4;
                _handleBar.Radius(2);
            }
            _handle.Add(_handleBar);

            // Second panel
            _second = new VisualElement();
            _second.AddToClassList("md3-split-pane__second");
            _second.style.flexGrow = 1;
            _second.style.flexShrink = 1;
            _second.style.overflow = Overflow.Hidden;
            Add(_second);

            RegisterCallback<GeometryChangedEvent>(ApplyInitialRatio);

            // Drag events
            _handle.RegisterCallback<MouseDownEvent>(OnDragStart);
            _handle.RegisterCallback<MouseMoveEvent>(OnDragMove);
            _handle.RegisterCallback<MouseUpEvent>(OnDragEnd);
            _handle.RegisterCallback<MouseEnterEvent>(_ => _handleBar.style.opacity = 1f);
            _handle.RegisterCallback<MouseLeaveEvent>(_ =>
            {
                if (!_dragging) _handleBar.style.opacity = 0.5f;
            });

            RegisterCallback<AttachToPanelEvent>(evt =>
            {
                if (evt.target != this) return;
                if (_declarative) AdoptDeclarativePanes();
                RefreshTheme();
            });
        }

        void ApplyInitialRatio(GeometryChangedEvent evt)
        {
            if (_declarative) AdoptDeclarativePanes();
            if (!_pendingInitialLayout || _dragging) return;
            float total = _direction == MD3SplitDirection.Horizontal ? evt.newRect.width : evt.newRect.height;
            if (!(total > 0f)) return;
            float available = Mathf.Max(0f, total - 12f);
            float firstSize = Mathf.Clamp(available * _initialRatio, Mathf.Min(_minFirst, available), Mathf.Max(Mathf.Min(_minFirst, available), available - _minSecond));
            if (_direction == MD3SplitDirection.Horizontal) _first.style.width = firstSize;
            else _first.style.height = firstSize;
            _pendingInitialLayout = false;
        }

        void AdoptDeclarativePanes()
        {
            // UXML children arrive after factory creation. Keep the built-in panels/handle
            // intact and move authored content into the appropriate panel on attachment.
            var authored = new System.Collections.Generic.List<VisualElement>();
            foreach (var child in hierarchy.Children())
                if (child != _first && child != _second && child != _handle) authored.Add(child);
            foreach (var child in authored)
            {
                var pane = child as MD3Pane;
                if (pane != null) RoutePane(pane);
                else (_first.childCount == 0 ? _first : _second).Add(child);
            }
        }

        internal void RoutePane(MD3Pane pane)
        {
            var target = string.Equals(pane.Slot, "second", StringComparison.OrdinalIgnoreCase) ? _second : _first;
            if (pane.parent != target) target.Add(pane);
        }

        void OnDragStart(MouseDownEvent e)
        {
            if (e.button != 0) return;
            _dragging = true;
            _handle.CaptureMouse();
            _handleBar.style.opacity = 1f;

            if (_direction == MD3SplitDirection.Horizontal)
            {
                _dragStartPos = e.mousePosition.x;
                _dragStartSize = _first.resolvedStyle.width;
            }
            else
            {
                _dragStartPos = e.mousePosition.y;
                _dragStartSize = _first.resolvedStyle.height;
            }
            e.StopPropagation();
        }

        void OnDragMove(MouseMoveEvent e)
        {
            if (!_dragging) return;

            float total = _direction == MD3SplitDirection.Horizontal
                ? resolvedStyle.width : resolvedStyle.height;
            if (float.IsNaN(total) || total <= 0) return;

            float delta = _direction == MD3SplitDirection.Horizontal
                ? e.mousePosition.x - _dragStartPos
                : e.mousePosition.y - _dragStartPos;

            float handleSize = 12f;
            float newSize = _dragStartSize + delta;
            newSize = Mathf.Clamp(newSize, _minFirst, total - handleSize - _minSecond);

            if (_direction == MD3SplitDirection.Horizontal)
                _first.style.width = newSize;
            else
                _first.style.height = newSize;

            ratioChanged?.Invoke(Ratio);
        }

        void OnDragEnd(MouseUpEvent e)
        {
            if (!_dragging) return;
            _dragging = false;
            _handle.ReleaseMouse();
            _handleBar.style.opacity = 0.5f;
        }

        public void RefreshTheme()
        {
            _theme = ResolveTheme();
            ApplyColors();
        }

        void ApplyColors()
        {
            if (_theme == null) return;
            _handleBar.style.backgroundColor = _theme.OutlineVariant;
            _handleBar.style.opacity = 0.5f;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }

    /// <summary>Declarative content for the first or second panel of an MD3SplitPane.</summary>
    public class MD3Pane : VisualElement
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Pane, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Pane>
        {
            readonly UxmlStringAttributeDescription _slot = new UxmlStringAttributeDescription { name = "pane", defaultValue = "first" };
            public override MD3Pane CreateElement(IUxmlAttributes bag, CreationContext cc) => new MD3Pane();
            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                ((MD3Pane)ve).Slot = _slot.GetValueFromBag(bag, cc);
                base.Init(ve, bag, cc);
            }
        }

        string _slot = "first";

        public string Slot
        {
            get => _slot;
            set
            {
                _slot = value;
                this.GetFirstAncestorOfType<MD3SplitPane>()?.RoutePane(this);
            }
        }

        public MD3Pane()
        {
            AddToClassList("md3-pane");
            style.flexGrow = 1;
            RegisterCallback<AttachToPanelEvent>(evt =>
            {
                if (evt.target == this) this.GetFirstAncestorOfType<MD3SplitPane>()?.RoutePane(this);
            });
        }
    }

}
