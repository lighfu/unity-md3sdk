using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    /// <summary>
    /// Vertical flex layout container with optional gap.
    /// </summary>
    public class MD3Column : VisualElement
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Column, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Column>
        {
            readonly UxmlFloatAttributeDescription _gap = new UxmlFloatAttributeDescription { name = "gap", defaultValue = 0f };
            readonly UxmlEnumAttributeDescription<Align> _align_items = new UxmlEnumAttributeDescription<Align> { name = "align-items", defaultValue = Align.Stretch };
            readonly UxmlEnumAttributeDescription<Justify> _justify_content = new UxmlEnumAttributeDescription<Justify> { name = "justify-content", defaultValue = Justify.FlexStart };

            public override MD3Column CreateElement(IUxmlAttributes bag, CreationContext cc)
                => new MD3Column(_gap.GetValueFromBag(bag, cc), _align_items.GetValueFromBag(bag, cc), _justify_content.GetValueFromBag(bag, cc));

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var el = (MD3Column)ve;
                el.style.alignItems = _align_items.GetValueFromBag(bag, cc);
                el.style.justifyContent = _justify_content.GetValueFromBag(bag, cc);
                MD3FlexGap.Register(el, _gap.GetValueFromBag(bag, cc));
                base.Init(ve, bag, cc);
            }
        }

        public MD3Column() : this(0f) { }

        public MD3Column(float gap = 0f, Align alignItems = Align.Stretch, Justify justifyContent = Justify.FlexStart)
        {
            AddToClassList("md3-column");
            style.flexDirection = FlexDirection.Column;
            style.alignItems = alignItems;
            style.justifyContent = justifyContent;

            MD3FlexGap.Register(this, gap);
        }
    }
}
