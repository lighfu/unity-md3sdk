using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    // Unity 2022 USS has no gap property. Keep margin-based spacing consistent
    // for rows, columns and ScrollView content containers.
    internal static class MD3FlexGap
    {
        sealed class GapState
        {
            internal float Gap;
            internal bool Horizontal;
            internal readonly Dictionary<VisualElement, Margins> Original = new Dictionary<VisualElement, Margins>();
        }

        struct Margins
        {
            internal StyleLength Before;
            internal StyleLength After;
        }

        static readonly ConditionalWeakTable<VisualElement, GapState> States = new ConditionalWeakTable<VisualElement, GapState>();

        internal static void Register(VisualElement container, float gap, bool horizontal = false)
        {
            if (!States.TryGetValue(container, out var state))
            {
                if (!(gap > 0f)) return;
                state = new GapState();
                States.Add(container, state);
                var captured = state;
                container.RegisterCallback<GeometryChangedEvent>(_ => Apply(container, captured));
                container.RegisterCallback<AttachToPanelEvent>(_ => Apply(container, captured));
            }

            if (state.Horizontal != horizontal || !(gap > 0f)) Restore(state);
            state.Gap = gap;
            state.Horizontal = horizontal;
            Apply(container, state);
        }

        static void Restore(GapState state)
        {
            foreach (var entry in state.Original)
            {
                if (state.Horizontal)
                {
                    entry.Key.style.marginLeft = entry.Value.Before;
                    entry.Key.style.marginRight = entry.Value.After;
                }
                else
                {
                    entry.Key.style.marginTop = entry.Value.Before;
                    entry.Key.style.marginBottom = entry.Value.After;
                }
            }
            state.Original.Clear();
        }

        static void Apply(VisualElement container, GapState state)
        {
            if (!(state.Gap > 0f)) return;
            float half = state.Gap * 0.5f;
            for (int i = 0; i < container.childCount; i++)
            {
                var child = container.ElementAt(i);
                if (child.style.display == DisplayStyle.None) continue;
                if (!state.Original.ContainsKey(child))
                    state.Original.Add(child, new Margins
                    {
                        Before = state.Horizontal ? child.style.marginLeft : child.style.marginTop,
                        After = state.Horizontal ? child.style.marginRight : child.style.marginBottom
                    });
                float before = i == 0 ? 0f : half;
                float after = i == container.childCount - 1 ? 0f : half;
                if (state.Horizontal)
                {
                    child.style.marginLeft = before;
                    child.style.marginRight = after;
                }
                else
                {
                    child.style.marginTop = before;
                    child.style.marginBottom = after;
                }
            }
        }
    }
}
