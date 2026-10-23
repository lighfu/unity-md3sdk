using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    /// <summary>
    /// Flexible spacer that fills remaining space in a Row or Column.
    /// Optionally specify a fixed size instead.
    /// </summary>
    public class MD3Spacer : VisualElement
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Spacer, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Spacer>
        {
            readonly UxmlFloatAttributeDescription _size = new UxmlFloatAttributeDescription { name = "size", defaultValue = 0f };

            public override MD3Spacer CreateElement(IUxmlAttributes bag, CreationContext cc)
                => MD3Uxml.TryGetAttribute(bag, cc, "size", out _) ? new MD3Spacer(_size.GetValueFromBag(bag, cc)) : new MD3Spacer();

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var el = (MD3Spacer)ve;
                bool fixedSize = MD3Uxml.TryGetAttribute(bag, cc, "size", out _);
                el.style.flexGrow = fixedSize ? 0f : 1f;
                el.style.flexShrink = fixedSize ? 0f : 1f;
                el.style.width = fixedSize ? new StyleLength(_size.GetValueFromBag(bag, cc)) : new StyleLength(StyleKeyword.Null);
                el.style.height = fixedSize ? new StyleLength(_size.GetValueFromBag(bag, cc)) : new StyleLength(StyleKeyword.Null);
                base.Init(ve, bag, cc);
            }
        }

        /// <summary>
        /// Flexible spacer (flexGrow = 1). Expands to fill remaining space.
        /// To create a fixed-size spacer, use <see cref="MD3Spacer(float)"/> with a positive value.
        /// Note: <c>new MD3Spacer(0)</c> creates a zero-width fixed spacer, not a flexible one.
        /// </summary>
        public MD3Spacer()
        {
            AddToClassList("md3-spacer");
            style.flexGrow = 1;
        }

        /// <summary>
        /// Fixed-size spacer with the given width and height.
        /// Use <see cref="MD3Spacer()"/> (no arguments) for a flexible spacer that fills remaining space.
        /// </summary>
        /// <param name="size">Fixed size in pixels for both width and height.</param>
        public MD3Spacer(float size)
        {
            AddToClassList("md3-spacer");
            style.flexGrow = 0;
            style.flexShrink = 0;
            style.width = size;
            style.height = size;
        }
    }
}
