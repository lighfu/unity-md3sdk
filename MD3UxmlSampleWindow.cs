using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    /// <summary>A complete window whose visual tree and initial values are authored in UXML.</summary>
    public class MD3UxmlSampleWindow : EditorWindow
    {
        public const string LayoutPath = "Packages/net.ajisaiflow.md3sdk/Samples/Uxml/Settings.uxml";

        [MenuItem(MD3Menu.Root + "UXML Sample", false, MD3Menu.SamplePriority + 1)]
        static void Open()
        {
            var window = GetWindow<MD3UxmlSampleWindow>("MD3 UXML Sample");
            window.minSize = new Vector2(400, 500);
        }

        public void CreateGUI()
        {
            rootVisualElement.Clear();
            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath);
            if (layout == null)
            {
                rootVisualElement.Add(new Label("UXML sample not found: " + LayoutPath));
                return;
            }
            layout.CloneTree(rootVisualElement);
            var status = rootVisualElement.Q<MD3Text>("status");
            var displayName = rootVisualElement.Q<MD3TextField>("display-name");
            rootVisualElement.Q<MD3Button>("save").clicked += () =>
                status.Text = displayName.Value + " の設定を保存しました。";
            rootVisualElement.Q<MD3Button>("reset").clicked += () =>
            {
                displayName.Value = "Ajisai";
                rootVisualElement.Q<MD3Dropdown>("language").SelectedIndex = 0;
                rootVisualElement.Q<MD3Switch>("notifications").Value = true;
                rootVisualElement.Q<MD3SegmentedButton>("quality").SelectedIndex = 1;
                rootVisualElement.Q<MD3Slider>("volume").Value = 60;
                rootVisualElement.Q<MD3Checkbox>("updates").Value = true;
                status.Text = "初期値に戻しました。";
            };
        }
    }
}
