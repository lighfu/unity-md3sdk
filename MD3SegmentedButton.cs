using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public class MD3SegmentedButton : VisualElement, IMD3Themeable
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3SegmentedButton, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3SegmentedButton>
        {
            readonly UxmlStringAttributeDescription _labels = new UxmlStringAttributeDescription { name = "labels", defaultValue = "A|B|C" };
            readonly UxmlIntAttributeDescription _selected = new UxmlIntAttributeDescription { name = "selected-index", defaultValue = 0 };

            public override MD3SegmentedButton CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3SegmentedButton(MD3Uxml.ParseList(_labels.GetValueFromBag(bag, cc)), _selected.GetValueFromBag(bag, cc));

            public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(element, bag, cc);
                var el = (MD3SegmentedButton)element;
                el.SetUxmlLabels(MD3Uxml.ParseList(_labels.GetValueFromBag(bag, cc)), _selected.GetValueFromBag(bag, cc));
                el.EnableUxmlChildren();
            }
        }

        public event Action<int> changed;

        readonly List<VisualElement> _segments = new List<VisualElement>();
        readonly List<Label> _checkLabels = new List<Label>();
        readonly List<Label> _textLabels = new List<Label>();
        readonly List<VisualElement> _dividers = new List<VisualElement>();
        readonly Dictionary<VisualElement, SegmentCallbacks> _segmentCallbacks = new Dictionary<VisualElement, SegmentCallbacks>();
        string[] _labels;
        MD3Theme _theme;
        int _hoveredIndex = -1;
        int _pressedIndex = -1;

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                if (_selectedIndex == value) return;
                _selectedIndex = value;
                ApplyColors();
                changed?.Invoke(_selectedIndex);
            }
        }
        int _selectedIndex;

        public MD3SegmentedButton() : this(new[] { "A", "B", "C" }) { }

        public MD3SegmentedButton(string[] labels, int selectedIndex = 0, Action<int> onChanged = null)
        {
            _labels = labels;
            _selectedIndex = selectedIndex;
            if (onChanged != null) changed += onChanged;

            AddToClassList("md3-segmented");

            BuildUxmlItems(labels);

            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        string[] _uxmlFallbackLabels;
        bool _uxmlChildrenEnabled;
        bool _uxmlHasAuthoredChildren;
        MD3Segment[] _uxmlAuthoredItems = Array.Empty<MD3Segment>();

        void BuildUxmlItems(string[] labels, MD3Segment[] authored = null)
        {
            foreach (var entry in _segmentCallbacks) entry.Value.Unregister(entry.Key);
            _segmentCallbacks.Clear();
            foreach (var item in _segments) item.RemoveFromHierarchy();
            foreach (var item in _dividers) item.RemoveFromHierarchy();
            _segments.Clear();
            _checkLabels.Clear();
            _textLabels.Clear();
            _dividers.Clear();
            _labels = labels;
            for (int i = 0; i < labels.Length; i++)
            {
                // Divider between segments
                if (i > 0)
                {
                    var div = new VisualElement();
                    div.AddToClassList("md3-segmented__divider");
                    div.pickingMode = PickingMode.Ignore;
                    _dividers.Add(div);
                    Add(div);
                }

                var seg = authored != null ? authored[i] : new VisualElement();
                seg.Clear();
                seg.AddToClassList("md3-segmented__item");

                var check = new Label(MD3Icon.Check);
                check.AddToClassList("md3-segmented__check");
                check.pickingMode = PickingMode.Ignore;
                MD3Icon.Apply(check, 14f);
                seg.Add(check);
                _checkLabels.Add(check);

                var lbl = new Label(labels[i]);
                lbl.AddToClassList("md3-segmented__label");
                lbl.pickingMode = PickingMode.Ignore;
                // labels[i][0] >= '\uE000' という素朴な判定は、BMP 外のアイコンだと
                // 先頭が上位サロゲート (0xD800-0xDBFF) になるため false になり、
                // Plane 15 のアイコンを取りこぼす。逆に全角記号や CJK 互換漢字を
                // アイコン扱いしてしまう。MD3Icon.IsIcon が両方を正しく判定する。
                if (MD3Icon.IsIcon(labels[i]))
                    MD3Icon.Apply(lbl, 18f);
                seg.Add(lbl);
                _textLabels.Add(lbl);

                RegisterSegmentCallbacks(seg, i);

                _segments.Add(seg);
                Add(seg);
            }
        }

        sealed class SegmentCallbacks
        {
            internal EventCallback<MouseEnterEvent> Enter;
            internal EventCallback<MouseLeaveEvent> Leave;
            internal EventCallback<MouseDownEvent> Down;
            internal EventCallback<MouseUpEvent> Up;
            internal EventCallback<ClickEvent> Click;

            internal void Unregister(VisualElement element)
            {
                element.UnregisterCallback(Enter);
                element.UnregisterCallback(Leave);
                element.UnregisterCallback(Down);
                element.UnregisterCallback(Up);
                element.UnregisterCallback(Click);
            }
        }

        void RegisterSegmentCallbacks(VisualElement segment, int index)
        {
            var callbacks = new SegmentCallbacks
            {
                Enter = _ => { _hoveredIndex = index; ApplyColors(); },
                Leave = _ => { _hoveredIndex = -1; _pressedIndex = -1; ApplyColors(); },
                Down = evt =>
                {
                    _pressedIndex = index;
                    ApplyColors();
                    MD3Ripple.Spawn(segment, evt, _theme != null ? _theme.OnSecondaryContainer : Color.white);
                },
                Up = _ => { _pressedIndex = -1; ApplyColors(); },
                Click = _ => SelectedIndex = index
            };
            _segmentCallbacks.Add(segment, callbacks);
            segment.RegisterCallback(callbacks.Enter);
            segment.RegisterCallback(callbacks.Leave);
            segment.RegisterCallback(callbacks.Down);
            segment.RegisterCallback(callbacks.Up);
            segment.RegisterCallback(callbacks.Click);
        }

        void SetUxmlLabels(string[] labels, int selected)
        {
            _uxmlFallbackLabels = labels;
            _selectedIndex = selected;
            if (!_uxmlHasAuthoredChildren)
            {
                bool same = _labels.Length == labels.Length;
                for (int i = 0; same && i < labels.Length; i++) same = _labels[i] == labels[i];
                if (!same) BuildUxmlItems(labels);
            }
            ApplyColors();
        }

        void EnableUxmlChildren()
        {
            if (_uxmlChildrenEnabled) return;
            _uxmlChildrenEnabled = true;
            RegisterCallback<AttachToPanelEvent>(_ => AdoptUxmlChildren());
            RegisterCallback<GeometryChangedEvent>(_ => AdoptUxmlChildren());
            schedule.Execute(AdoptUxmlChildren);
        }

        internal void AdoptUxmlChildren()
        {
            var children = new System.Collections.Generic.List<MD3Segment>();
            foreach (var child in Children())
                if (child is MD3Segment item) children.Add(item);
            if (!_uxmlHasAuthoredChildren && children.Count == 0) return;
            bool same = children.Count == _uxmlAuthoredItems.Length;
            for (int i = 0; same && i < children.Count; i++)
                same = children[i] == _uxmlAuthoredItems[i] && children[i].Text == _labels[i];
            if (same) return;
            _uxmlHasAuthoredChildren = true;
            _uxmlAuthoredItems = children.ToArray();
            var labels = new string[children.Count];
            for (int i = 0; i < children.Count; i++) labels[i] = children[i].Text;
            BuildUxmlItems(labels, _uxmlAuthoredItems);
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

            // Outer border
            style.borderTopColor = _theme.Outline;
            style.borderBottomColor = _theme.Outline;
            style.borderLeftColor = _theme.Outline;
            style.borderRightColor = _theme.Outline;

            for (int i = 0; i < _segments.Count; i++)
            {
                bool selected = i == _selectedIndex;
                var seg = _segments[i];

                Color bg, fg;
                if (selected)
                {
                    bg = _theme.SecondaryContainer;
                    fg = _theme.OnSecondaryContainer;
                }
                else
                {
                    bg = Color.clear;
                    fg = _theme.OnSurface;
                }

                if (i == _pressedIndex)
                    bg = _theme.PressOverlay(bg, fg);
                else if (i == _hoveredIndex)
                    bg = _theme.HoverOverlay(bg, fg);

                seg.style.backgroundColor = bg;
                _textLabels[i].style.color = fg;
                _checkLabels[i].style.color = fg;
                _checkLabels[i].style.display = selected ? DisplayStyle.Flex : DisplayStyle.None;
            }

            // Divider colors
            foreach (var div in _dividers)
                div.style.backgroundColor = _theme.Outline;
        }

        MD3Theme ResolveTheme() => MD3Theme.Resolve(this);
    }
    /// <summary>A declarative entry in a MD3SegmentedButton.</summary>
    public class MD3Segment : VisualElement
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Segment, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Segment>
        {
            readonly UxmlStringAttributeDescription _label = new UxmlStringAttributeDescription { name = "label", defaultValue = "" };
            public override MD3Segment CreateElement(IUxmlAttributes bag, CreationContext cc) => new MD3Segment();
            public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(element, bag, cc);
                ((MD3Segment)element).Text = _label.GetValueFromBag(bag, cc);
            }
        }

        string _text = "";
        public string Text
        {
            get => _text;
            set
            {
                _text = value ?? "";
                if (parent is MD3SegmentedButton group) group.AdoptUxmlChildren();
            }
        }
    }

}
