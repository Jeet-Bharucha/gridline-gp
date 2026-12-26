using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gridline {
public static class GridlinePhone {
    const string Key="GridlineGP.phone.team.v1";
    const string Bundle="com.jeetbharucha.gridlinegp";
    const string Scene="Assets/Gridline.unity";
    const string Command="Gridline/Run on my iPhone";
    [MenuItem(Command,false,1)]
    static void Run(){
        try{
            if(Application.platform!=RuntimePlatform.OSXEditor)
                throw new Exception("Open this project on your Mac for iPhone builds.");
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS,BuildTarget.iOS))
                throw new Exception("Install iOS Build Support for this Editor in Unity Hub.");
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.iOS){
                if(EditorUtility.DisplayDialog("Gridline GP","Switch to iOS now? After Unity finishes switching, choose Run on my iPhone again.","Switch to iOS","Cancel")){
                    if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS,BuildTarget.iOS))
                        throw new Exception("Switch to iOS in File > Build Profiles and try again.");
                }
                return;
            }
            string team=EditorPrefs.GetString(Key,"");
            if(!Valid(team)){
                if(!ChooseTeam())return;
                team=EditorPrefs.GetString(Key,"");
            }
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!File.Exists(Scene))GridlineSetup.Prepare();
            if(!File.Exists(Scene))throw new Exception("Save your scene, then choose Gridline > Prepare time trial.");
            string app=PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS);
            if(app!=Bundle && !EditorUtility.DisplayDialog("Check app identity","Current iOS bundle ID is "+app+". The original Gridline build used "+Bundle+". Continue with the current ID?","Use current","Cancel"))return;
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../Builds"));
            string output=Path.Combine(root,"iPhone-"+Application.unityVersion);
            string marker=output+".gridline";
            bool reuse=Directory.Exists(output)&&Directory.GetFileSystemEntries(output).Length!=0;
            if(reuse&&((File.GetAttributes(output)&FileAttributes.ReparsePoint)!=0||
                !File.Exists(marker)||File.ReadAllText(marker)!=output))
                throw new Exception("Existing folder left untouched. Rename "+output+" in Finder to preserve it, then try again.");
            Directory.CreateDirectory(root);
            if(!File.Exists(marker))File.WriteAllText(marker,output);
            bool append=reuse&&File.Exists(Path.Combine(output,"Unity-iPhone.xcodeproj/project.pbxproj"));
            if(reuse&&!append)throw new Exception("Incomplete export. Rename "+output+" in Finder, then try again.");
            var options=BuildOptions.AutoRunPlayer;
            if(append)options|=BuildOptions.AcceptExternalModificationsToPlayer;
            string priorTeam=PlayerSettings.iOS.appleDeveloperTeamID;
            bool priorSigning=PlayerSettings.iOS.appleEnableAutomaticSigning;
            try{
                PlayerSettings.bundleVersion="11.0.0";
                PlayerSettings.iOS.appleDeveloperTeamID=team;
                PlayerSettings.iOS.appleEnableAutomaticSigning=true;
                var result=BuildPipeline.BuildPlayer(new[]{Scene},output,BuildTarget.iOS,options);
                if(result.summary.result==BuildResult.Cancelled)return;
                if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Check the first red error in Unity or Xcode. Export folder: "+output);
                Debug.Log("Gridline export complete. Check your iPhone for launch. Xcode project: "+output);
            }finally{
                PlayerSettings.iOS.appleDeveloperTeamID=priorTeam;
                PlayerSettings.iOS.appleEnableAutomaticSigning=priorSigning;
            }
        }catch(Exception e){Debug.LogException(e);EditorUtility.DisplayDialog("Gridline iPhone build",e.Message,"OK");}
    }
    [MenuItem(Command,true)]
    static bool Ready(){return !EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!BuildPipeline.isBuildingPlayer;}
    [MenuItem("Gridline/Select signing project",false,2)]
    static void SelectTeam(){try{ChooseTeam();}catch(Exception e){EditorUtility.DisplayDialog("Signing",e.Message,"OK");}}
    static bool ChooseTeam(){
        var folder=EditorUtility.OpenFolderPanel("Choose the old working folder containing Unity-iPhone.xcodeproj","","");
        if(string.IsNullOrEmpty(folder))return false;
        string path=Path.Combine(folder,"Unity-iPhone.xcodeproj/project.pbxproj");
        if(!File.Exists(path))throw new Exception("Choose the folder containing Unity-iPhone.xcodeproj. The Unity source folder is separate.");
        string team=ReadTeam(File.ReadAllText(path));
        if(!EditorUtility.DisplayDialog("Gridline GP","Use Apple team "+team+" for local iPhone builds? The same bundle ID updates your existing app. Keep a backup of your project.","Use this team","Cancel"))return false;
        EditorPrefs.SetString(Key,team);return true;
    }
    static bool Valid(string id){return id!=null&&Regex.IsMatch(id,"^[A-Z0-9]{10}$");}
    public static string ReadTeam(string pbx){
        var ids=new HashSet<string>();
        foreach(Match m in Regex.Matches(pbx,@"\b(?:DEVELOPMENT_TEAM|DevelopmentTeam)\s*=\s*""?([A-Z0-9]{10})""?\s*;"))ids.Add(m.Groups[1].Value);
        if(ids.Count!=1)throw new Exception("Could not identify one Apple team. Open your previous Xcode export, select your Personal Team under Signing & Capabilities, save and try again.");
        foreach(string id in ids)return id;
        throw new InvalidOperationException();
    }
}
}

