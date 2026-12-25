using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
namespace Selene.CityLab {
public static class CityLabEditor {
    [MenuItem("SELENE/Play City Lab")]
    static void Play()
    {
        if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Scenes/CityLab.unity");EditorApplication.isPlaying=true;
    }
    [MenuItem("SELENE/Build Windows prototype")]
    static void Build()
    {
        Directory.CreateDirectory("Builds/Windows");
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/CityLab.unity"},"Builds/Windows/SELENE City Lab.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("Build result: "+report.summary.result);
    }
}}
