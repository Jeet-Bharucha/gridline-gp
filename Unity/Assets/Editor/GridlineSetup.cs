using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Gridline {
[InitializeOnLoad]
public static class GridlineSetup {
    const string ScenePath="Assets/Gridline.unity";
    static GridlineSetup(){
        if(!Application.isBatchMode && !File.Exists(ScenePath))EditorApplication.delayCall+=Prepare;
    }

    [MenuItem("Gridline/Prepare time trial")]
    public static void Prepare(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/GridlineRenderer.asset");
        if(renderer==null){
            renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer,"Assets/GridlineRenderer.asset");
        }
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/GridlinePipeline.asset");
        if(pipeline==null){
            pipeline=UniversalRenderPipelineAsset.Create(renderer);
            pipeline.msaaSampleCount=2;
            pipeline.shadowDistance=55;
            pipeline.renderScale=1f;
            AssetDatabase.CreateAsset(pipeline,"Assets/GridlinePipeline.asset");
        }
        GraphicsSettings.defaultRenderPipeline=pipeline;
        QualitySettings.renderPipeline=pipeline;
        // Keep the runtime-generated car and track material shader in player builds.
        if(!File.Exists("Assets/Resources/RaceSurface.mat")){
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)throw new Exception("Wait for the Universal RP package to finish importing.");
            AssetDatabase.CreateAsset(new Material(shader){enableInstancing=true},"Assets/Resources/RaceSurface.mat");
        }
        PlayerSettings.companyName="Gridline";
        PlayerSettings.bundleVersion="11.0.0";
        PlayerSettings.productName="Gridline GP";
        PlayerSettings.Android.forceInternetPermission=true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.gridlinegp.racing");
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.gridlinegp.racing");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS,"com.jeetbharucha.gridlinegp");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        if(!File.Exists(ScenePath)){
            var original=SceneManager.GetActiveScene();
            bool fresh=SceneManager.sceneCount==1&&string.IsNullOrEmpty(original.path);
            for(int i=0;i<SceneManager.sceneCount;i++){
                var open=SceneManager.GetSceneAt(i);
                if(string.IsNullOrEmpty(open.path)&&(open.isDirty||!fresh)){
                    Debug.LogWarning("Save the untitled scene, then choose Gridline > Prepare time trial.");
                    return;
                }
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,fresh?NewSceneMode.Single:NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var game=new GameObject("Gridline GP");
            game.tag="MainCamera";
            game.AddComponent<GridlineGame>();
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new Exception("Cannot save Gridline scene.");
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Gridline/Export iPhone Xcode project")]
    public static void ExportIPhone(){
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS,BuildTarget.iOS)){
            EditorUtility.DisplayDialog("iOS Build Support","Add iOS Build Support to this Editor in Unity Hub.","OK");
            return;
        }
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.iOS){
            EditorUtility.DisplayDialog("Select iOS","Open File > Build Profiles, select iOS, switch platform, then export again.","OK");
            return;
        }
        string folder=EditorUtility.SaveFolderPanel("Choose an empty folder for Xcode",Application.dataPath+"/..","Gridline-iOS");
        if(string.IsNullOrEmpty(folder))return;
        if(Directory.GetFileSystemEntries(folder).Length!=0){
            EditorUtility.DisplayDialog("Choose an empty folder","Existing files were left untouched.","OK");
            return;
        }
        Build(BuildTarget.iOS,folder);
    }
    [MenuItem("Gridline/Build Mac")]
    public static void Mac(){Build(BuildTarget.StandaloneOSX,"Builds/Mac/GridlineGP.app");}
    [UnityEditor.Callbacks.PostProcessBuild(100)]
    public static void LanPermission(BuildTarget platform,string path){
        if(platform!=BuildTarget.iOS)return;
        UpdatePlist(Path.Combine(path,"Info.plist"),false);
#if UNITY_IOS && UNITY_EDITOR_OSX
        string file=UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(path);
        var proj=new UnityEditor.iOS.Xcode.PBXProject();
        proj.ReadFromFile(file);
        string assembly=proj.TargetGuidByName("GameAssembly");
        if(!string.IsNullOrEmpty(assembly))proj.SetBuildProperty(assembly,"ENABLE_USER_SCRIPT_SANDBOXING","NO");
        proj.SetBuildProperty(proj.GetUnityFrameworkTargetGuid(),"ENABLE_MODULE_VERIFIER","NO");
        proj.WriteToFile(file);
#endif
    }

    [MenuItem("Gridline/Check and repair iPhone export")]
    public static void CheckExport(){
        string folder=EditorUtility.OpenFolderPanel("Select the folder containing Unity-iPhone.xcodeproj","","");
        if(string.IsNullOrEmpty(folder))return;
        try{
            if(!Directory.Exists(Path.Combine(folder,"Unity-iPhone.xcodeproj")))
                throw new Exception("Select the exported folder containing Unity-iPhone.xcodeproj.");
            string main=Path.Combine(folder,"Info.plist");
            string result=UpdatePlist(main,true);
            int count=0;
            foreach(string f in Directory.GetFiles(folder,"*.plist",SearchOption.AllDirectories)){
                if(++count>500)break;
                string issue=Lint(f);
                if(issue!=""){result+="\nCheck failed for "+f+"\n"+issue;break;}
            }
            EditorUtility.DisplayDialog("Gridline iOS check",result,"OK");
        }catch(Exception e){EditorUtility.DisplayDialog("Gridline iOS check",e.Message,"OK");}
    }

    static string Lint(string file){
        if(!File.Exists("/usr/bin/plutil"))throw new Exception("Run this check on your Mac.");
        var info=new System.Diagnostics.ProcessStartInfo("/usr/bin/plutil"){
            UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,
            Arguments="-lint -- \""+file.Replace("\\","\\\\").Replace("\"","\\\"")+"\""
        };
        using(var process=System.Diagnostics.Process.Start(info)){
            string output=process.StandardOutput.ReadToEnd()+process.StandardError.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode==0?"":(output.Trim()==""?"plutil failed":output.Trim());
        }
    }

    // Preserve the original file unless a complete replacement passes Apple's parser.
    public static string NormalizedPlist(string source){
        var xml=new System.Xml.XmlDocument{XmlResolver=null};
        var settings=new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Ignore,XmlResolver=null};
        using(var input=new StringReader(source.TrimStart((char)0xfeff)))
        using(var reader=System.Xml.XmlReader.Create(input,settings))xml.Load(reader);
        var dict=xml.SelectSingleNode("/plist/dict");
        if(dict==null)throw new Exception("Expected a dictionary in the app property list.");
        if(dict.SelectSingleNode("key[text()='NSLocalNetworkUsageDescription']")==null){
            dict.AppendChild(xml.CreateElement("key")).InnerText="NSLocalNetworkUsageDescription";
            dict.AppendChild(xml.CreateElement("string")).InnerText="Race other Gridline drivers on your Wi-Fi network.";
        }
        return "<?xml version='1.0' encoding='UTF-8'?>\n<!DOCTYPE plist PUBLIC '-//Apple//DTD PLIST 1.0//EN' 'http://www.apple.com/DTDs/PropertyList-1.0.dtd'>\n".Replace((char)39,(char)34)+System.Text.RegularExpressions.Regex.Replace(xml.DocumentElement.OuterXml,@"<(true|false|string|data|dict|array)\s+/>","<$1/>")+"\n";
    }

    static string UpdatePlist(string file,bool manual){
        if(!File.Exists(file))throw new Exception("Missing "+file+". Choose a new empty folder and export again.");
        string prior=Lint(file);
        byte[] original=File.ReadAllBytes(file);
        string text=File.ReadAllText(file);
        bool bom=original.Length>=3&&original[0]==239&&original[1]==187&&original[2]==191;
        if(!manual&&prior==""&&!bom&&!text.Contains("[]>")&&text.Contains("<key>NSLocalNetworkUsageDescription</key>"))
            return "Info.plist passed. No changes made. If Xcode still fails, expand its red error to see the exact path.";
        string next;
        try{next=NormalizedPlist(text);}
        catch(Exception e){throw new Exception("Info.plist unchanged. "+prior+"\n"+e.Message);}
        if(prior==""&&!bom&&next==text)return "Info.plist already passed the check. Expand the Xcode error for the exact path.";
        string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        string backup=manual?temp+".backup":null;
        try{
            File.WriteAllText(temp,next,new System.Text.UTF8Encoding(false));
            string issue=Lint(temp);
            if(issue!="")throw new Exception("Original unchanged. "+issue);
            File.Replace(temp,file,backup);
            return "Info.plist updated and validated. Try Run in Xcode."+(manual?"\nBackup: "+backup:"");
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    [MenuItem("Gridline/Build Windows")]
    public static void Windows(){Build(BuildTarget.StandaloneWindows64,"Builds/Windows/GridlineGP.exe");}
    [MenuItem("Gridline/Build Android test APK")]
    public static void Android(){
        EditorUserBuildSettings.buildAppBundle=false;
        Build(BuildTarget.Android,"Builds/Android/GridlineGP.apk");
    }
    static void Build(BuildTarget target,string path){
        Prepare();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var result=BuildPipeline.BuildPlayer(new[]{ScenePath},path,target,BuildOptions.None);
        if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed. Check the Unity console.");
        Debug.Log("Built "+path);
        if(!Application.isBatchMode)EditorUtility.RevealInFinder(Path.GetFullPath(path));
    }
}
}
