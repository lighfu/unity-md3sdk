using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    /// <summary>
    /// Horizontal flex layout container with optional gap.
    /// </summary>
    public class MD3Row : VisualElement
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Row, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Row>
        {
            readonly UxmlFloatAttributeDescription _gap = new UxmlFloatAttributeDescription { name = "gap", defaultValue = 0f };
            readonly UxmlEnumAttributeDescription<Align> _align_items = new UxmlEnumAttributeDescription<Align> { name = "align-items", defaultValue = Align.Center };
            readonly UxmlEnumAttributeDescription<Justify> _justify_content = new UxmlEnumAttributeDescription<Justify> { name = "justify-content", defaultValue = Justify.FlexStart };
            readonly UxmlBoolAttributeDescription _wrap = new UxmlBoolAttributeDescription { name = "wrap", defaultValue = false };

            public override MD3Row CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3Row(_gap.GetValueFromBag(bag, cc), _align_items.GetValueFromBag(bag, cc), _justify_content.GetValueFromBag(bag, cc), _wrap.GetValueFromBag(bag, cc));

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var el = (MD3Row)ve;
                el.style.alignItems = _align_items.GetValueFromBag(bag, cc);
                el.style.justifyContent = _justify_content.GetValueFromBag(bag, cc);
                el.style.flexWrap = _wrap.GetValueFromBag(bag, cc) ? Wrap.Wrap : Wrap.NoWrap;
                MD3FlexGap.Register(el, _gap.GetValueFromBag(bag, cc), horizontal: true);
                base.Init(ve, bag, cc);
            }
        }

        public MD3Row() : this(0f) { }

        public MD3Row(float gap = 0f, Align alignItems = Align.Center, Justify justifyContent = Justify.FlexStart, bool wrap = false)
        {
            AddToClassList("md3-row");
            style.flexDirection = FlexDirection.Row;
            style.alignItems = alignItems;
            style.justifyContent = justifyContent;

            if (wrap)
                style.flexWrap = Wrap.Wrap;

            MD3FlexGap.Register(this, gap, horizontal: true);
        }
    }
}
