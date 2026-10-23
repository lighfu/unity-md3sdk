using System.Collections.Generic;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    /// <summary>
    /// Vertical scrollable column — the most common EditorWindow content pattern.
    /// Combines ScrollView + Column with optional gap and padding.
    /// </summary>
    public class MD3ScrollColumn : ScrollView
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3ScrollColumn, UxmlTraits> { }
        public new class UxmlTraits : ScrollView.UxmlTraits, IMD3UxmlTraits<MD3ScrollColumn>
        {
            readonly UxmlFloatAttributeDescription _gap = new UxmlFloatAttributeDescription { name = "gap", defaultValue = 0f };
            readonly UxmlFloatAttributeDescription _contentPadding = new UxmlFloatAttributeDescription { name = "content-padding", defaultValue = 0f };

            public MD3ScrollColumn CreateElement(IUxmlAttributes bag, CreationContext cc) => new MD3ScrollColumn();

            public override IEnumerable<UxmlAttributeDescription> uxmlAttributesDescription
            {
                get
                {
                    var seen = new HashSet<string>();
                    foreach (var description in base.uxmlAttributesDescription)
                        if (seen.Add(description.name)) yield return description;
                    foreach (var description in MD3Uxml.LayoutAttributes)
                        if (seen.Add(description.name)) yield return description;
                }
            }

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(ve, bag, cc);
                var el = (MD3ScrollColumn)ve;
                el.contentContainer.Padding(_contentPadding.GetValueFromBag(bag, cc));
                MD3FlexGap.Register(el.contentContainer, _gap.GetValueFromBag(bag, cc));
                MD3Uxml.ApplyLayout(el, bag, cc);
            }
        }

        public MD3ScrollColumn() : this(0f) { }

        public MD3ScrollColumn(float gap = 0f, float padding = 0f)
            : base(ScrollViewMode.Vertical)
        {
            AddToClassList("md3-scroll-column");
            style.flexGrow = 1;

            contentContainer.style.flexDirection = FlexDirection.Column;

            if (padding > 0)
            {
                contentContainer.Padding(padding);
            }

            MD3FlexGap.Register(contentContainer, gap);
        }
    }
}
