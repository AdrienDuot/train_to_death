using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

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
        Resolution[] resolutions;
        VisualElement root;
        readonly Button[] keyButtons = new Button[Actions.Length];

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
            root=UiRuntime.Create(transform,"Options",10);
            if (root==null) return;
            root.Q<Button>("resume").clicked+=Toggle;
            root.Q<Button>("open-options").clicked+=()=>{ options=true; Refresh(); };
            root.Q<Button>("main-menu").clicked+=()=> { Time.timeScale=1; IsOpen=false; SceneManager.LoadScene("Bootstrap"); };
            root.Q<Button>("back").clicked+=()=>{ options=false; rebinding=-1; Refresh(); };
            root.Q<Button>("quality").clicked+=ChangeQuality;
            root.Q<Button>("fps").clicked+=ChangeFps;
            root.Q<Button>("resolution").clicked+=ChangeResolution;
            root.Q<Button>("reset").clicked+=()=> {
                for (int i=0;i<Actions.Length;i++) PlayerPrefs.DeleteKey("ttd.key."+i);
                PlayerPrefs.Save(); rebinding=-1; message=null; Refresh(); };
            for (int i=0;i<Actions.Length;i++)
            {
                int action=i;
                var item=UiRuntime.Template("Action");
                var button=item.Q<Button>("button");
                button.clicked+=()=>{ rebinding=action; captureAfter=Time.frameCount; message=null; Refresh(); };
                root.Q("bindings").Add(item);
                keyButtons[i]=button;
            }
            Refresh();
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
                Refresh();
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
            Refresh();
        }

        public void Toggle()
        {
            IsOpen=!IsOpen;
            options=false;
            rebinding=-1;
            Time.timeScale=IsOpen ? 0 : 1;
            BlockedFrame=Time.frameCount;
            Refresh();
        }

        void Refresh()
        {
            if (root==null) return;
            UiRuntime.Show(root.Q("overlay"),IsOpen);
            UiRuntime.Show(root.Q("pause"),!options);
            UiRuntime.Show(root.Q("settings"),options);
            root.Q<Label>("heading").text=options ? "OPTIONS" : "PAUSE";
            UiRuntime.Show(root.Q<Button>("main-menu"),SceneManager.GetActiveScene().name!="Bootstrap");
            var names=QualitySettings.names;
            int quality=Mathf.Clamp(PlayerPrefs.GetInt("ttd.quality",QualitySettings.GetQualityLevel()),0,names.Length-1);
            root.Q<Button>("quality").text="Qualité : "+names[quality];
            int fps=PlayerPrefs.GetInt("ttd.fps",-1);
            root.Q<Button>("fps").text="FPS maximum : "+(fps<0 ? "Illimité" : fps.ToString());
            root.Q<Button>("resolution").text=$"Résolution : {Screen.width} × {Screen.height}";
            for (int i=0;i<Actions.Length;i++)
            {
                var key=Control(Keyboard.current,i);
                keyButtons[i].text=Actions[i]+" : "+(rebinding==i ? "Appuyer sur une touche…" : key?.displayName ?? "Non disponible");
            }
            root.Q<Label>("message").text=message ?? "";
        }
        void ChangeQuality()
        {
            int count=QualitySettings.names.Length;
            int quality=(Mathf.Clamp(PlayerPrefs.GetInt("ttd.quality",QualitySettings.GetQualityLevel()),0,count-1)+1)%count;
            PlayerPrefs.SetInt("ttd.quality",quality);
            QualitySettings.SetQualityLevel(quality,true); QualitySettings.vSyncCount=0; PlayerPrefs.Save(); Refresh();
        }
        void ChangeFps()
        {
            int index=Array.IndexOf(FrameRates,PlayerPrefs.GetInt("ttd.fps",-1));
            int fps=FrameRates[(index+1)%FrameRates.Length];
            Application.targetFrameRate=fps; QualitySettings.vSyncCount=0;
            PlayerPrefs.SetInt("ttd.fps",fps); PlayerPrefs.Save(); Refresh();
        }
        void ChangeResolution()
        {
            if (resolutions.Length==0) return;
            int index=Array.FindIndex(resolutions,r=>r.width==Screen.width && r.height==Screen.height);
            var next=resolutions[(index+1)%resolutions.Length];
            Screen.SetResolution(next.width,next.height,Screen.fullScreenMode);
            PlayerPrefs.SetInt("ttd.width",next.width); PlayerPrefs.SetInt("ttd.height",next.height);
            PlayerPrefs.Save(); Refresh();
        }
    }
}
