using UnityEngine;

namespace Tactical
{
    // Shared IMGUI components for the existing menus and tactical interface.
    public static class TacticalUI
    {
        static GUISkin skin;
        static Texture2D engineIcon, ballistaIcon, gastricIcon, healthTrack, healthFill, actionOn, actionOff;
        static GUIStyle rowLabel, iconButtonLabel, rewardCardStyle, rewardTitleStyle, rewardDetailStyle;
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> icons = new System.Collections.Generic.Dictionary<string, Texture2D>();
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


        static Texture2D Load(string name) => Resources.Load<Texture2D>("TacticalUI/" + name);

        // The row is one button: icons and meters never intercept wagon selection.
        public static bool UnitRow(string title, int health, int maximumHealth, int actions, int maximumActions,
            bool selected, bool engine, bool gastric)
        {
            Rect rect = GUILayoutUtility.GetRect(1, 48, GUILayout.ExpandWidth(true));
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = selected ? Selected : Color.white;
            bool clicked = GUI.Button(rect, GUIContent.none);
            GUI.backgroundColor = previous;
            if (Event.current.type != EventType.Repaint) return clicked;

            Texture2D icon = engine ? engineIcon : gastric ? gastricIcon : ballistaIcon;
            if (icon != null) GUI.DrawTexture(new Rect(rect.x + 3, rect.y + 4, 38, 38), icon, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(rect.x + 43, rect.y + 3, rect.width - 47, 14), title, rowLabel);
            GUI.Label(new Rect(rect.x + 43, rect.y + 16, rect.width - 47, 13),
                $"PV {health}/{maximumHealth}", rowLabel);
            float barWidth = Mathf.Max(0, rect.width - 53);
            Rect bar = new Rect(rect.x + 43, rect.y + 30, barWidth, 7);
            if (healthTrack != null) GUI.DrawTexture(bar, healthTrack);
            float ratio = maximumHealth > 0 ? Mathf.Clamp01((float)health / maximumHealth) : 0;
            if (healthFill != null && ratio > 0 && barWidth > 4)
                GUI.DrawTexture(new Rect(bar.x + 2, bar.y + 2, (bar.width - 4) * ratio, 3), healthFill);
            if (!engine)
            {
                GUI.Label(new Rect(rect.x + 43, rect.y + 37, 55, 11), $"PA {actions}/{maximumActions}", rowLabel);
                int count = Mathf.Min(maximumActions, 5);
                for (int i = 0; i < count; i++)
                {
                    var symbol = i < actions ? actionOn : actionOff;
                    if (symbol != null) GUI.DrawTexture(new Rect(rect.x + 99 + i * 11, rect.y + 38, 10, 7), symbol);
                }
            }
            return clicked;
        }

        static bool IconButton(string label, string iconName)
        {
            Rect rect = GUILayoutUtility.GetRect(1, 38, GUILayout.ExpandWidth(true));
            bool clicked = GUI.Button(rect, GUIContent.none);
            if (Event.current.type != EventType.Repaint) return clicked;
            if (!icons.TryGetValue(iconName, out Texture2D icon))
            {
                icon = Load("reward_" + iconName);
                icons[iconName] = icon;
            }
            if (icon != null) GUI.DrawTexture(new Rect(rect.x + 5, rect.y + 3, 32, 32), icon, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(rect.x + 41, rect.y + 2, rect.width - 46, rect.height - 4), label, iconButtonLabel);
            return clicked;
        }

        public static bool SkillButton(BallistaSkill skill, int cost)
        {
            string icon = skill == BallistaSkill.Trait ? "arrow" : skill == BallistaSkill.Triple ? "triple" :
                skill == BallistaSkill.Explosif ? "explosion" : skill == BallistaSkill.Crachat ? "acid" : "puddle";
            return IconButton($"{skill} · {cost} PA", icon);
        }

        static string UpgradeIcon(Upgrade upgrade) =>
            upgrade == Upgrade.Triple ? "triple" : upgrade == Upgrade.Explosif ? "explosion" :
            upgrade == Upgrade.Flaque ? "puddle" : upgrade == Upgrade.WagonActions ? "tendons" :
            upgrade == Upgrade.Repair || upgrade == Upgrade.WagonRepair ? "repair" :
            upgrade == Upgrade.Vitality ? "heart" : "shield";

        public static bool RewardCard(Rect rect, Upgrade upgrade, string title, string detail, bool selected)
        {
            Color oldColor = GUI.color;
            GUI.color = selected ? new Color(1f, .77f, .43f, 1f) : Color.white;
            bool clicked = GUI.Button(rect, GUIContent.none, rewardCardStyle);
            GUI.color = oldColor;
            if (Event.current.type != EventType.Repaint) return clicked;
            string iconName = UpgradeIcon(upgrade);
            if (!icons.TryGetValue(iconName, out Texture2D icon))
            {
                icon = Load("reward_" + iconName);
                icons[iconName] = icon;
            }
            float size = Mathf.Min(rect.width - 30, rect.height * .52f);
            if (icon != null) GUI.DrawTexture(new Rect(rect.center.x-size/2, rect.y+20, size, size), icon, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(rect.x+8, rect.y+rect.height*.62f, rect.width-16, 48), title, rewardTitleStyle);
            GUI.Label(new Rect(rect.x+8, rect.y+rect.height*.80f, rect.width-16, 38), detail, rewardDetailStyle);
            return clicked;
        }

        public static void Apply()
        {
            if (skin == null)
            {
                skin = Object.Instantiate(GUI.skin);
                skin.name = "Train to Death UI";
                skin.hideFlags = HideFlags.HideAndDontSave;
                var panel = Load("panel") ?? Panel(new Color(.13f, .055f, .085f, .96f), new Color(.47f, .25f, .25f), 7);
                var normal = Load("button") ?? Panel(new Color(.19f, .09f, .11f, .98f), new Color(.52f, .32f, .29f), 8);
                var hover = Load("button_hover") ?? Panel(new Color(.29f, .12f, .10f, 1), new Color(1f, .63f, .22f), 8);
                var active = Load("button_active") ?? Panel(new Color(.38f, .16f, .08f, 1), new Color(1f, .78f, .36f), 8);
                Configure(skin.box, panel, panel, panel);
                skin.box.border = new RectOffset(48, 48, 35, 35);
                skin.box.alignment = TextAnchor.UpperCenter;
                skin.box.fontStyle = FontStyle.Bold;
                skin.box.padding = new RectOffset(10, 10, 12, 10);
                Configure(skin.button, normal, hover, active);
                skin.button.border = new RectOffset(50, 50, 18, 18);
                skin.button.padding = new RectOffset(12, 12, 4, 4);
                skin.button.margin = new RectOffset(2, 2, 3, 3);
                skin.button.wordWrap = true;
                skin.label.normal.textColor = Bone;
                skin.label.wordWrap = true;
                skin.label.richText = true;
                rowLabel = new GUIStyle(skin.label) { fontSize = 11, wordWrap = false,
                    alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0) };
                iconButtonLabel = new GUIStyle(rowLabel) { wordWrap = true };
                rewardCardStyle = new GUIStyle(skin.button);
                var card = Load("reward_card");
                if (card != null)
                {
                    rewardCardStyle.normal.background = card;
                    rewardCardStyle.hover.background = card;
                    rewardCardStyle.active.background = card;
                    rewardCardStyle.focused.background = card;
                    rewardCardStyle.border = new RectOffset(42, 42, 48, 48);
                }
                rewardTitleStyle = new GUIStyle(skin.label) { fontSize = 15, fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter, wordWrap = true };
                rewardDetailStyle = new GUIStyle(skin.label) { fontSize = 12,
                    alignment = TextAnchor.MiddleCenter, wordWrap = true };
                engineIcon = Load("icon_engine");
                ballistaIcon = Load("icon_ballista");
                gastricIcon = Load("icon_gastric");
                healthTrack = Load("health_track");
                healthFill = Load("health_fill");
                actionOn = Load("pa_on");
                actionOff = Load("pa_off");
            }
            GUI.skin = skin;
        }
    }
}
