using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;

namespace Tactical
{
    public static class UiRuntime
    {
        public static VisualElement Create(Transform owner, string template, int order = 0)
        {
            var tree=Resources.Load<VisualTreeAsset>("UI/"+template);
            var stylesheet=Resources.Load<StyleSheet>("UI/Game");
            var theme=Resources.Load<ThemeStyleSheet>("UI/GameTheme");
            if (tree==null || stylesheet==null || theme==null)
            {
                Debug.LogError("UI Toolkit resources missing for "+template);
                return null;
            }
            if (Object.FindFirstObjectByType<EventSystem>()==null)
            {
                var events=new GameObject("UI Event System");
                events.transform.SetParent(owner, false);
                events.AddComponent<EventSystem>();
                var input=events.AddComponent<InputSystemUIInputModule>();
                input.AssignDefaultActions();
            }
            var settings=ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet=theme;
            settings.scaleMode=PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution=new Vector2Int(1920,1080);
            settings.sortingOrder=order;
            var go=new GameObject("UI "+template);
            go.transform.SetParent(owner,false);
            var document=go.AddComponent<UIDocument>();
            document.enabled=false;
            document.panelSettings=settings;
            go.AddComponent<UiPanelLifetime>().settings=settings;
            document.visualTreeAsset=tree;
            document.enabled=true;
            var root=document.rootVisualElement;
            root.styleSheets.Add(stylesheet);
            root.pickingMode=PickingMode.Ignore;
            return root;
        }
        public static void IgnoreBackground(VisualElement root, VisualElement element)
        {
            for (var node=element; node!=null && node!=root; node=node.parent)
                node.pickingMode=PickingMode.Ignore;
        }
        public static VisualElement Template(string name)
        {
            var asset=Resources.Load<VisualTreeAsset>("UI/"+name);
            return asset==null ? null : asset.CloneTree();
        }
        public static Texture2D Art(string name) => Resources.Load<Texture2D>("Art/TacticalUI/"+name);
        public static void Show(VisualElement element, bool visible)
        {
            if (element!=null) element.style.display=visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
        public static bool PointerOverUI(VisualElement root, Vector2 screenPosition)
        {
            if (root==null || root.panel==null) return false;
            var panelPosition=RuntimePanelUtils.ScreenToPanel(root.panel, screenPosition);
            var element=root.panel.Pick(panelPosition);
            return element!=null && element!=root;
        }
    }
    public sealed class UiPanelLifetime : MonoBehaviour
    {
        public PanelSettings settings;
        void OnDestroy() { if (settings!=null) Destroy(settings); }
    }
}
