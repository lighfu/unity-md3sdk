using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3ContextMenu : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3ContextMenu, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3ContextMenu>
        {
            readonly UxmlStringAttributeDescription _items = new UxmlStringAttributeDescription { name = "items", defaultValue = "" };

            public override MD3ContextMenu CreateElement(IUxmlAttributes bag, CreationContext cc)
            {
                var items = _items.GetValueFromBag(bag, cc);
                var element = new MD3ContextMenu(CreateItems(items));
                return element;
            }

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var element = (MD3ContextMenu)ve;
                element.SetItems(CreateItems(_items.GetValueFromBag(bag, cc)));
                base.Init(ve, bag, cc);
            }
        }

        public event Action<int> selected;

        readonly VisualElement _menu;
        readonly List<MD3MenuItem> _generatedItems = new List<MD3MenuItem>();
        readonly HashSet<MD3MenuItem> _wiredItems = new HashSet<MD3MenuItem>();

        public override VisualElement contentContainer => _menu ?? this;

        public MD3ContextMenu() : this(new (string label, Action action)[0]) { }

        static (string label, Action action)[] CreateItems(string value)
        {
            var labels = MD3Uxml.ParseList(value);
            var items = new (string label, Action action)[labels.Length];
            for (int i = 0; i < labels.Length; i++) items[i] = (labels[i], null);
            return items;
        }
        MD3Theme _theme;
        VisualElement _scrim;
        MD3AnimationHandle _menuAnim;
        VisualElement _shadowAmbient, _shadowKey;

        public MD3ContextMenu((string label, Action action)[] items)
        {
            _menu = new VisualElement();
            _menu.AddToClassList("md3-context-menu");
            _menu.style.position = Position.Absolute;
            hierarchy.Add(_menu);
            style.display = DisplayStyle.None;
            SetItems(items);
            RegisterCallback<AttachToPanelEvent>(_ => WireDeclarativeItems());
            _menu.RegisterCallback<GeometryChangedEvent>(_ => WireDeclarativeItems());
        }

        void SetItems((string label, Action action)[] items)
        {
            foreach (var item in _generatedItems)
            {
                _wiredItems.Remove(item);
                item.RemoveFromHierarchy();
            }
            _generatedItems.Clear();
            if (items == null) return;
            foreach (var entry in items)
            {
                var item = new MD3MenuItem(entry.label);
                _generatedItems.Add(item);
                _menu.Add(item);
                WireItem(item, entry.action);
            }
        }

        void WireDeclarativeItems()
        {
            foreach (var child in _menu.Children())
                if (child is MD3MenuItem item) WireItem(item, null);
        }

        void WireItem(MD3MenuItem item, Action action)
        {
            if (!_wiredItems.Add(item)) return;
            item.clicked += () =>
            {
                action?.Invoke();
                int index = 0;
                foreach (var child in _menu.Children())
                {
                    if (!(child is MD3MenuItem candidate)) continue;
                    if (candidate == item) break;
                    index++;
                }
                selected?.Invoke(index);
                Close();
            };
        }

        public void ShowAt(VisualElement anchor)
        {
            var themedRoot = MD3Overlay.FindThemedRoot(anchor);
            if (themedRoot == null) themedRoot = anchor.parent ?? anchor;

            AddMenu(themedRoot, anchor);

            MD3Overlay.OnNextGeometry(_menu, () =>
            {
                var anchorWorld = anchor.worldBound;
                var rootWorld = themedRoot.worldBound;
                float x = anchorWorld.xMin - rootWorld.x;
                float y = anchorWorld.yMax - rootWorld.y + 2f;
                ClampPosition(themedRoot, x, y);
            });

            AnimateOpen();
        }

        public void ShowAtPosition(VisualElement parent, float x, float y)
        {
            var themedRoot = MD3Overlay.FindThemedRoot(parent);
            if (themedRoot == null) themedRoot = parent;

            AddMenu(themedRoot, parent);

            MD3Overlay.OnNextGeometry(_menu, () => ClampPosition(themedRoot, x, y));

            AnimateOpen();
        }

        public void Close()
        {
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
        }

        void AddMenu(VisualElement themedRoot, VisualElement anchor)
        {
            WireDeclarativeItems();
            MD3Overlay.InheritScope(_menu, anchor);
            _theme = ResolveTheme();
            _scrim = MD3Overlay.AddScrim(themedRoot, Color.clear, Close);
            _menu.style.opacity = 0f;
            _menu.style.scale = new Scale(new Vector3(0.95f, 0.95f, 1f));
            themedRoot.Add(_menu);
            (_shadowAmbient, _shadowKey) = MD3Elevation.AddSiblingShadow(themedRoot, _menu, 4f, 2);
        }

        void ClampPosition(VisualElement root, float x, float y)
        {
            var rootWorld = root.worldBound;
            float menuW = _menu.resolvedStyle.width;
            float menuH = _menu.resolvedStyle.height;
            float maxX = rootWorld.width - menuW;
            float maxY = rootWorld.height - menuH;
            if (maxX < 0) maxX = 0;
            if (maxY < 0) maxY = 0;
            _menu.style.left = Mathf.Clamp(x, 0, maxX);
            _menu.style.top = Mathf.Clamp(y, 0, maxY);
        }

        void AnimateOpen()
        {
            _menuAnim?.Cancel();
            _menuAnim = MD3Animate.FadeScale(_menu, 0f, 1f, 0.95f, 1f, 100f, MD3Easing.EaseOut);
            ApplyColors();
        }

        public void RefreshTheme()
        {
            _theme = ResolveTheme();
            ApplyColors();
        }

        void ApplyColors()
        {
            if (_theme == null) _theme = ResolveTheme();
            if (_theme == null) return;

            _menu.style.backgroundColor = _theme.SurfaceContainerHigh;
            _menu.style.borderBottomWidth = 1;
            _menu.style.borderBottomColor = _theme.Outline;

            MD3Elevation.UpdateShadowColor(_shadowAmbient, _shadowKey, _theme.IsDark, 2);
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(_menu);
    }
}
