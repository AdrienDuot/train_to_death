using UnityEngine;

namespace Tactical
{
    // Shared IMGUI components for the existing menus and tactical interface.
    public static class TacticalUI
    {
        static GUISkin skin;
        static readonly Color Bone = new Color(1f, .85f, .70f);
        public static readonly Color Selected = new Color(1f, .72f, .33f);

        static Texture2D Panel(Color fill, Color edge, int cut)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Tactical UI panel";
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    bool inside = dx + dy >= cut;
                    bool border = inside && (dx < 2 || dy < 2 || dx + dy < cut + 2);
                    texture.SetPixel(x, y, !inside ? Color.clear : border ? edge : fill);
                }
            texture.Apply();
            return texture;
        }

        static void Configure(GUIStyle style, Texture2D normal, Texture2D hover, Texture2D active)
        {
            style.normal.background = normal;
            style.hover.background = hover;
            style.active.background = active;
            style.focused.background = hover;
            style.onNormal.background = active;
            style.onHover.background = active;
            style.onActive.background = active;
            style.onFocused.background = active;
            style.normal.textColor = Bone;
            style.hover.textColor = Color.white;
            style.active.textColor = Color.white;
            style.focused.textColor = Bone;
            style.onNormal.textColor = Bone;
            style.onHover.textColor = Color.white;
            style.onActive.textColor = Color.white;
            style.onFocused.textColor = Bone;
            style.border = new RectOffset(12, 12, 12, 12);
        }

        public static void Apply()
        {
            if (skin == null)
            {
                skin = Object.Instantiate(GUI.skin);
                skin.name = "Train to Death UI";
                skin.hideFlags = HideFlags.HideAndDontSave;
                var panel = Panel(new Color(.13f, .055f, .085f, .96f), new Color(.47f, .25f, .25f), 7);
                var normal = Panel(new Color(.19f, .09f, .11f, .98f), new Color(.52f, .32f, .29f), 8);
                var hover = Panel(new Color(.29f, .12f, .10f, 1), new Color(1f, .63f, .22f), 8);
                var active = Panel(new Color(.38f, .16f, .08f, 1), new Color(1f, .78f, .36f), 8);
                Configure(skin.box, panel, panel, panel);
                skin.box.alignment = TextAnchor.UpperCenter;
                skin.box.fontStyle = FontStyle.Bold;
                skin.box.padding = new RectOffset(10, 10, 12, 10);
                Configure(skin.button, normal, hover, active);
                skin.button.padding = new RectOffset(8, 8, 4, 4);
                skin.button.margin = new RectOffset(2, 2, 3, 3);
                skin.button.wordWrap = true;
                skin.label.normal.textColor = Bone;
                skin.label.wordWrap = true;
                skin.label.richText = true;
            }
            GUI.skin = skin;
        }
    }
}
