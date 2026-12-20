using System;
using System.IO;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gridline {
public static class GridlineUpdate {
    [MenuItem("Gridline/Update Game Files",false,0)]
    static void UpdateFiles(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || BuildPipeline.isBuildingPlayer){
            EditorUtility.DisplayDialog("Gridline GP","Exit Play mode and wait for any build or compilation to finish.","OK");
            return;
        }
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        AssetDatabase.SaveAssets();
        AssetDatabase.DisallowAutoRefresh();
        try{
            EditorUtility.DisplayProgressBar("Gridline GP","Checking unity-v8 on GitHub...",0.5f);
            string log=GridlineGit.Pull(Directory.GetParent(Application.dataPath).Parent.FullName);
            EditorUtility.ClearProgressBar();
            EditorUtility.DisplayDialog("Gridline GP","Current version "+log+"\nWait for Unity to finish importing before running on your iPhone.","OK");
        }catch(Exception ex){
            EditorUtility.DisplayDialog("Update stopped",ex.Message,"OK");
        }finally{
            EditorUtility.ClearProgressBar();
            AssetDatabase.AllowAutoRefresh();
            AssetDatabase.Refresh();
        }
    }
}
}
