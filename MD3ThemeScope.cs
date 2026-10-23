using UnityEngine;
using UnityEngine.UIElements;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace AjisaiFlow.MD3SDK.Editor
{
    public enum MD3ThemeMode { Auto, Dark, Light }

    /// <summary>A declarative theme boundary that installs the SDK's styles for its subtree.</summary>
    public class MD3ThemeScope : VisualElement
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3ThemeScope, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3ThemeScope>
        {
            readonly UxmlEnumAttributeDescription<MD3ThemeMode> _mode = new UxmlEnumAttributeDescription<MD3ThemeMode> { name = "mode", defaultValue = MD3ThemeMode.Auto };
            readonly UxmlColorAttributeDescription _seed = new UxmlColorAttributeDescription { name = "seed-color", defaultValue = Color.white };
            readonly UxmlStringAttributeDescription _font = new UxmlStringAttributeDescription { name = "text-font", defaultValue = null };
            readonly UxmlStringAttributeDescription _fontAsset = new UxmlStringAttributeDescription { name = "text-font-asset", defaultValue = null };

            public override MD3ThemeScope CreateElement(IUxmlAttributes bag, CreationContext context) => new MD3ThemeScope();

            public override void Init(VisualElement element, IUxmlAttributes bag, CreationContext context)
            {
                var scope = (MD3ThemeScope)element;
                scope.Configure(_mode.GetValueFromBag(bag, context),
                    MD3Uxml.TryGetAttribute(bag, context, "seed-color", out _) ? _seed.GetValueFromBag(bag, context) : (Color?)null,
                    MD3Uxml.LoadAsset<Font>(_font.GetValueFromBag(bag, context)),
                    MD3Uxml.LoadAsset<FontAsset>(_fontAsset.GetValueFromBag(bag, context)));
                base.Init(element, bag, context);
            }
        }

        public MD3Theme Theme { get; private set; }

        public MD3ThemeScope()
        {
            AddToClassList("md3-theme-scope");
            Configure(MD3ThemeMode.Auto);
        }

        public void Configure(MD3ThemeMode mode, Color? seedColor = null, Font textFont = null, FontAsset textFontAsset = null)
        {
            var defaults = mode == MD3ThemeMode.Dark ? MD3Theme.Dark()
                : mode == MD3ThemeMode.Light ? MD3Theme.Light() : MD3Theme.Default ?? MD3Theme.Auto();
            Theme = seedColor.HasValue ? MD3Theme.FromSeedColor(seedColor.Value, defaults.IsDark) : defaults.Clone();
            if (textFont != null || textFontAsset != null)
            {
                Theme.TextFont = textFont;
                Theme.TextFontAsset = textFontAsset;
            }
            Theme.ApplyTo(this, System.Array.Empty<StyleSheet>());
        }
    }
}
