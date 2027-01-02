using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace Tactical
{
    public class OptionsMenu : MonoBehaviour
    {
        static readonly string[] Actions = { "Carte", "Recentrer", "Tourner gauche", "Tourner droite",
            "Fin du tour", "Danger", "Déplacer haut", "Déplacer bas", "Déplacer gauche", "Déplacer droite" };
        static readonly string[] Defaults = { "layout:m", "layout:c", "layout:q", "layout:e",
            "Space", "LeftShift", "UpArrow", "DownArrow", "LeftArrow", "RightArrow" };
        static readonly int[] FrameRates = { -1, 30, 60, 90, 120, 144, 240 };
        public static bool IsOpen { get; private set; }
        public static int BlockedFrame { get; private set; }
        bool options;
        int rebinding=-1;
        int captureAfter;
        string message;
        Vector2 scroll;
        Resolution[] resolutions;

        public static KeyControl Control(Keyboard keyboard, int action)
        {
            if (keyboard==null) return null;
            string binding=PlayerPrefs.GetString("ttd.key."+action,Defaults[action]);
            if (binding.StartsWith("layout:"))
                return keyboard.FindKeyOnCurrentKeyboardLayout(binding.Substring(7));
            return Enum.TryParse(binding,out Key key) && key!=Key.None ? keyboard[key] : null;
        }

        public static bool Pressed(Keyboard keyboard, int action) => Control(keyboard,action)?.wasPressedThisFrame ?? false;
        public static bool Held(Keyboard keyboard, int action) => Control(keyboard,action)?.isPressed ?? false;
        public static float Value(Keyboard keyboard, int action) => Control(keyboard,action)?.ReadValue() ?? 0f;

        void Awake()
        {
            IsOpen=false;
            Time.timeScale=1;
            QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt("ttd.quality",QualitySettings.GetQualityLevel()),0,QualitySettings.names.Length-1),true);
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=PlayerPrefs.GetInt("ttd.fps",-1);
            int width=PlayerPrefs.GetInt("ttd.width",0);
            int height=PlayerPrefs.GetInt("ttd.height",0);
            if (width>0 && height>0) Screen.SetResolution(width,height,Screen.fullScreenMode);
            resolutions=Screen.resolutions.GroupBy(r=>new {r.width,r.height}).Select(g=>g.First())
                .OrderBy(r=>r.width).ThenBy(r=>r.height).ToArray();
        }

        void OnDestroy()
        {
            if (IsOpen) Time.timeScale=1;
            IsOpen=false;
        }

        void Update()
        {
            var keyboard=Keyboard.current;
            if (keyboard==null) return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (rebinding>=0) rebinding=-1;
                else if (options) options=false;
                else Toggle();
                BlockedFrame=Time.frameCount;
                return;
            }
            if (!IsOpen || rebinding<0 || Time.frameCount<=captureAfter) return;
            foreach (var key in keyboard.allKeys)
            {
                if (!key.wasPressedThisFrame || key.keyCode==Key.Escape || key.keyCode==Key.None) continue;
                bool duplicate=Enumerable.Range(0,Actions.Length).Any(i=>i!=rebinding && Control(keyboard,i)==key);
                if (duplicate) { message="Cette touche est déjà utilisée."; rebinding=-1; break; }
                PlayerPrefs.SetString("ttd.key."+rebinding,key.keyCode.ToString());
                PlayerPrefs.Save();
                message=null;
                rebinding=-1;
                break;
            }
        }

        public void Toggle()
        {
            IsOpen=!IsOpen;
            options=false;
            rebinding=-1;
            Time.timeScale=IsOpen ? 0 : 1;
            BlockedFrame=Time.frameCount;
        }

        void OnGUI()
        {
            if (!IsOpen) return;
            TacticalUI.Apply();
            GUI.matrix=Matrix4x4.identity;
            float scale=Mathf.Min(Screen.width/800f,Screen.height/740f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUI.Box(new Rect(150,25,500,690),options ? "OPTIONS" : "PAUSE");
            GUILayout.BeginArea(new Rect(180,60,440,620));
            if (!options)
            {
                if (GUILayout.Button("Reprendre",GUILayout.Height(42))) Toggle();
                if (GUILayout.Button("Options",GUILayout.Height(42))) options=true;
                if (SceneManager.GetActiveScene().name!="Bootstrap" &&
                    GUILayout.Button("Retour au menu principal",GUILayout.Height(42)))
                {
                    Time.timeScale=1;
                    IsOpen=false;
                    SceneManager.LoadScene("Bootstrap");
                    return;
                }
            }
            else
            {
                scroll=GUILayout.BeginScrollView(scroll,GUILayout.Height(540));
                GUILayout.Label("Graphismes");
                var names=QualitySettings.names;
                int quality=Mathf.Clamp(PlayerPrefs.GetInt("ttd.quality",QualitySettings.GetQualityLevel()),0,names.Length-1);
                if (GUILayout.Button("Qualité : "+names[quality]))
                {
                    quality=(quality+1)%names.Length;
                    PlayerPrefs.SetInt("ttd.quality",quality);
                    QualitySettings.SetQualityLevel(quality,true);
                    QualitySettings.vSyncCount=0;
                    PlayerPrefs.Save();
                }
                int fps=PlayerPrefs.GetInt("ttd.fps",-1);
                if (GUILayout.Button("FPS maximum : "+(fps<0 ? "Illimité" : fps.ToString())))
                {
                    int index=Array.IndexOf(FrameRates,fps);
                    fps=FrameRates[(index+1)%FrameRates.Length];
                    Application.targetFrameRate=fps;
                    QualitySettings.vSyncCount=0;
                    PlayerPrefs.SetInt("ttd.fps",fps);
                    PlayerPrefs.Save();
                }
                if (GUILayout.Button($"Résolution : {Screen.width} × {Screen.height}") && resolutions.Length>0)
                {
                    int index=Array.FindIndex(resolutions,r=>r.width==Screen.width && r.height==Screen.height);
                    var next=resolutions[(index+1)%resolutions.Length];
                    Screen.SetResolution(next.width,next.height,Screen.fullScreenMode);
                    PlayerPrefs.SetInt("ttd.width",next.width);
                    PlayerPrefs.SetInt("ttd.height",next.height);
                    PlayerPrefs.Save();
                }
                GUILayout.Space(8);
                GUILayout.Label("Touches · cliquer puis appuyer sur une touche · Échap annule");
                for (int i=0;i<Actions.Length;i++)
                {
                    var key=Control(Keyboard.current,i);
                    string label=rebinding==i ? "Appuyer sur une touche…" : key?.displayName ?? "Non disponible";
                    if (GUILayout.Button(Actions[i]+" : "+label))
                    {
                        rebinding=i;
                        captureAfter=Time.frameCount;
                        message=null;
                    }
                }
                if (!string.IsNullOrEmpty(message)) GUILayout.Label(message);
                if (GUILayout.Button("Rétablir les touches par défaut"))
                {
                    for (int i=0;i<Actions.Length;i++) PlayerPrefs.DeleteKey("ttd.key."+i);
                    PlayerPrefs.Save();
                    rebinding=-1;
                    message=null;
                }
                GUILayout.EndScrollView();
                if (GUILayout.Button("Retour")) { options=false; rebinding=-1; }
            }
            GUILayout.EndArea();
        }
    }
}
