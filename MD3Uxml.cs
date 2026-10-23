using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    /// <summary>Constructs a control with its declared configuration before Unity adds UXML children.</summary>
    public interface IMD3UxmlTraits<TElement> where TElement : VisualElement
    {
        TElement CreateElement(IUxmlAttributes bag, CreationContext context);
    }

    /// <summary>Uses the same constructors as the C# API, including constructor-only variants.</summary>
    public class MD3UxmlFactory<TElement, TTraits> : UxmlFactory<TElement, TTraits>
        where TElement : VisualElement, new()
        where TTraits : VisualElement.UxmlTraits, IMD3UxmlTraits<TElement>, new()
    {
        public override VisualElement Create(IUxmlAttributes bag, CreationContext context)
        {
            var traits = new TTraits();
            var element = traits.CreateElement(bag, context);
            traits.Init(element, bag, context);
            return element;
        }
    }

    /// <summary>Standard UI Toolkit attributes plus optional MD3 layout shortcuts.</summary>
    public abstract class MD3UxmlTraits<TElement> : VisualElement.UxmlTraits, IMD3UxmlTraits<TElement>
        where TElement : VisualElement
    {
        protected UxmlFloatAttributeDescription m_Width = MD3Uxml.FloatAttribute("width");
        protected UxmlFloatAttributeDescription m_Height = MD3Uxml.FloatAttribute("height");
        protected UxmlFloatAttributeDescription m_MinWidth = MD3Uxml.FloatAttribute("min-width");
        protected UxmlFloatAttributeDescription m_MinHeight = MD3Uxml.FloatAttribute("min-height");
        protected UxmlFloatAttributeDescription m_MaxWidth = MD3Uxml.FloatAttribute("max-width");
        protected UxmlFloatAttributeDescription m_MaxHeight = MD3Uxml.FloatAttribute("max-height");
        protected UxmlFloatAttributeDescription m_Padding = MD3Uxml.FloatAttribute("padding");
        protected UxmlFloatAttributeDescription m_Margin = MD3Uxml.FloatAttribute("margin");
        protected UxmlFloatAttributeDescription m_Radius = MD3Uxml.FloatAttribute("radius");
        protected UxmlFloatAttributeDescription m_Grow = MD3Uxml.FloatAttribute("grow", 1f);
        protected UxmlFloatAttributeDescription m_Shrink = MD3Uxml.FloatAttribute("shrink", 1f);

        public abstract TElement CreateElement(IUxmlAttributes bag, CreationContext context);

        public override IEnumerable<UxmlAttributeDescription> uxmlAttributesDescription
        {
            get
            {
                var names = new HashSet<string>();
                foreach (var attribute in base.uxmlAttributesDescription)
                    if (attribute.name != null && names.Add(attribute.name)) yield return attribute;
                foreach (var attribute in MD3Uxml.LayoutAttributes)
                    if (names.Add(attribute.name)) yield return attribute;
            }
        }

        public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext context)
        {
            base.Init(element, bag, context);
            MD3Uxml.ApplyLayout(element, bag, context);
        }
    }

    /// <summary>Shared conversions used by MD3 UXML controls and their UI Builder traits.</summary>
    public static class MD3Uxml
    {
        // Remember only the inline values owned by UXML shortcuts. Removing an attribute
        // restores its former value (often StyleKeyword.Null, which reveals the USS rule).
        static readonly ConditionalWeakTable<VisualElement, LayoutState> LayoutStates = new ConditionalWeakTable<VisualElement, LayoutState>();

        sealed class LayoutState
        {
            sealed class Override
            {
                internal object Original, Applied;
                internal Func<object> Read;
                internal Action<object> Write;
            }

            readonly Dictionary<string, Override> _overrides = new Dictionary<string, Override>();
            readonly HashSet<string> _touched = new HashSet<string>();

            internal void Begin() => _touched.Clear();

            internal void Set<T>(string name, T value, Func<T> read, Action<T> write)
            {
                if (!_overrides.TryGetValue(name, out var entry))
                {
                    entry = new Override { Original = read(), Read = () => read(), Write = previous => write((T)previous) };
                    _overrides.Add(name, entry);
                }
                else if (!Equals(entry.Read(), entry.Applied))
                {
                    // A component's Init may have changed its own defaults before this call.
                    entry.Original = entry.Read();
                }
                write(value);
                entry.Applied = value;
                _touched.Add(name);
            }

            internal void End()
            {
                var removed = new List<string>();
                foreach (var pair in _overrides)
                {
                    if (_touched.Contains(pair.Key)) continue;
                    if (Equals(pair.Value.Read(), pair.Value.Applied)) pair.Value.Write(pair.Value.Original);
                    removed.Add(pair.Key);
                }
                foreach (var name in removed) _overrides.Remove(name);
            }
        }

        static readonly string[] LayoutNames =
        {
            "width", "height", "min-width", "min-height", "max-width", "max-height",
            "padding", "padding-horizontal", "padding-vertical", "padding-top", "padding-right", "padding-bottom", "padding-left",
            "margin", "margin-horizontal", "margin-vertical", "margin-top", "margin-right", "margin-bottom", "margin-left",
            "radius", "grow", "shrink", "opacity"
        };

        public static IEnumerable<UxmlAttributeDescription> LayoutAttributes
        {
            get
            {
                foreach (var name in LayoutNames)
                    yield return FloatAttribute(name, name == "grow" || name == "shrink" || name == "opacity" ? 1f : 0f);
            }
        }

        internal static UxmlFloatAttributeDescription FloatAttribute(string name, float defaultValue = 0f)
            => new UxmlFloatAttributeDescription { name = name, defaultValue = defaultValue };

        /// <summary>Reads attributes through Unity's template override machinery, including empty strings.</summary>
        public static bool TryGetAttribute(IUxmlAttributes bag, CreationContext context, string name, out string value)
        {
            value = new UxmlStringAttributeDescription { name = name, defaultValue = null }.GetValueFromBag(bag, context);
            return value != null;
        }

        /// <summary>Only explicitly declared shortcuts override USS or the component's defaults.</summary>
        public static void ApplyLayout(VisualElement element, IUxmlAttributes bag, CreationContext context)
        {
            var state = LayoutStates.GetValue(element, _ => new LayoutState());
            state.Begin();
            foreach (var name in LayoutNames)
            {
                if (!TryGetAttribute(bag, context, name, out _)) continue;
                float value = FloatAttribute(name).GetValueFromBag(bag, context);
                if (float.IsNaN(value) || float.IsInfinity(value)) continue;
                switch (name)
                {
                    case "width": state.Set<StyleLength>("width", value, () => element.style.width, v => element.style.width = v); break;
                    case "height": state.Set<StyleLength>("height", value, () => element.style.height, v => element.style.height = v); break;
                    case "min-width": state.Set<StyleLength>("min-width", value, () => element.style.minWidth, v => element.style.minWidth = v); break;
                    case "min-height": state.Set<StyleLength>("min-height", value, () => element.style.minHeight, v => element.style.minHeight = v); break;
                    case "max-width": state.Set<StyleLength>("max-width", value, () => element.style.maxWidth, v => element.style.maxWidth = v); break;
                    case "max-height": state.Set<StyleLength>("max-height", value, () => element.style.maxHeight, v => element.style.maxHeight = v); break;
                    case "padding": SetPadding(state, element, value, true, true); break;
                    case "padding-horizontal": SetPadding(state, element, value, false, true); break;
                    case "padding-vertical": SetPadding(state, element, value, true, false); break;
                    case "padding-top": state.Set<StyleLength>("padding-top", value, () => element.style.paddingTop, v => element.style.paddingTop = v); break;
                    case "padding-right": state.Set<StyleLength>("padding-right", value, () => element.style.paddingRight, v => element.style.paddingRight = v); break;
                    case "padding-bottom": state.Set<StyleLength>("padding-bottom", value, () => element.style.paddingBottom, v => element.style.paddingBottom = v); break;
                    case "padding-left": state.Set<StyleLength>("padding-left", value, () => element.style.paddingLeft, v => element.style.paddingLeft = v); break;
                    case "margin": SetMargin(state, element, value, true, true); break;
                    case "margin-horizontal": SetMargin(state, element, value, false, true); break;
                    case "margin-vertical": SetMargin(state, element, value, true, false); break;
                    case "margin-top": state.Set<StyleLength>("margin-top", value, () => element.style.marginTop, v => element.style.marginTop = v); break;
                    case "margin-right": state.Set<StyleLength>("margin-right", value, () => element.style.marginRight, v => element.style.marginRight = v); break;
                    case "margin-bottom": state.Set<StyleLength>("margin-bottom", value, () => element.style.marginBottom, v => element.style.marginBottom = v); break;
                    case "margin-left": state.Set<StyleLength>("margin-left", value, () => element.style.marginLeft, v => element.style.marginLeft = v); break;
                    case "radius":
                        state.Set<StyleLength>("radius-top-left", value, () => element.style.borderTopLeftRadius, v => element.style.borderTopLeftRadius = v);
                        state.Set<StyleLength>("radius-top-right", value, () => element.style.borderTopRightRadius, v => element.style.borderTopRightRadius = v);
                        state.Set<StyleLength>("radius-bottom-left", value, () => element.style.borderBottomLeftRadius, v => element.style.borderBottomLeftRadius = v);
                        state.Set<StyleLength>("radius-bottom-right", value, () => element.style.borderBottomRightRadius, v => element.style.borderBottomRightRadius = v);
                        break;
                    case "grow": state.Set<StyleFloat>("grow", value, () => element.style.flexGrow, v => element.style.flexGrow = v); break;
                    case "shrink": state.Set<StyleFloat>("shrink", value, () => element.style.flexShrink, v => element.style.flexShrink = v); break;
                    case "opacity": state.Set<StyleFloat>("opacity", Mathf.Clamp01(value), () => element.style.opacity, v => element.style.opacity = v); break;
                }
            }
            state.End();
        }

        static void SetPadding(LayoutState state, VisualElement element, float value, bool vertical, bool horizontal)
        {
            if (vertical)
            {
                state.Set<StyleLength>("padding-top", value, () => element.style.paddingTop, v => element.style.paddingTop = v);
                state.Set<StyleLength>("padding-bottom", value, () => element.style.paddingBottom, v => element.style.paddingBottom = v);
            }
            if (horizontal)
            {
                state.Set<StyleLength>("padding-left", value, () => element.style.paddingLeft, v => element.style.paddingLeft = v);
                state.Set<StyleLength>("padding-right", value, () => element.style.paddingRight, v => element.style.paddingRight = v);
            }
        }

        static void SetMargin(LayoutState state, VisualElement element, float value, bool vertical, bool horizontal)
        {
            if (vertical)
            {
                state.Set<StyleLength>("margin-top", value, () => element.style.marginTop, v => element.style.marginTop = v);
                state.Set<StyleLength>("margin-bottom", value, () => element.style.marginBottom, v => element.style.marginBottom = v);
            }
            if (horizontal)
            {
                state.Set<StyleLength>("margin-left", value, () => element.style.marginLeft, v => element.style.marginLeft = v);
                state.Set<StyleLength>("margin-right", value, () => element.style.marginRight, v => element.style.marginRight = v);
            }
        }

        /// <summary>Pipe-delimited values; escape a pipe as \| and a backslash as \\.</summary>
        public static string[] ParseList(string value)
        {
            if (string.IsNullOrEmpty(value)) return Array.Empty<string>();
            var result = new List<string>();
            var item = new StringBuilder();
            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                if (character == '\\' && i + 1 < value.Length && (value[i + 1] == '|' || value[i + 1] == '\\'))
                    item.Append(value[++i]);
                else if (character == '|')
                {
                    result.Add(item.ToString());
                    item.Length = 0;
                }
                else item.Append(character);
            }
            result.Add(item.ToString());
            return result.ToArray();
        }

        /// <summary>Accepts a glyph, a symbolic MD3Icon field name, or MD3Icon.FieldName.</summary>
        public static string ResolveIcon(string value)
        {
            if (string.IsNullOrEmpty(value)) return null;
            string name = value.StartsWith("MD3Icon.", StringComparison.Ordinal) ? value.Substring(8) : value;
            var field = typeof(MD3Icon).GetField(name, BindingFlags.Public | BindingFlags.Static);
            return field != null && field.FieldType == typeof(string) ? (string)field.GetValue(null) : value;
        }

        /// <summary>Loads an Editor asset from an Assets/Packages path, GUID, or UI Builder project URI.</summary>
        public static TAsset LoadAsset<TAsset>(string pathOrGuid) where TAsset : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(pathOrGuid)) return null;
            string path = pathOrGuid;
            const string prefix = "project://database/";
            if (path.StartsWith(prefix, StringComparison.Ordinal))
            {
                path = path.Substring(prefix.Length);
                int query = path.IndexOf('?');
                if (query >= 0) path = path.Substring(0, query);
                path = Uri.UnescapeDataString(path);
            }
            if (!path.StartsWith("Assets/", StringComparison.Ordinal) && !path.StartsWith("Packages/", StringComparison.Ordinal))
                path = AssetDatabase.GUIDToAssetPath(path);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<TAsset>(path);
        }
    }
}
