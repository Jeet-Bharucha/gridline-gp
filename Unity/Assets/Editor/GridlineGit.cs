using System;
using System.IO;
using System.Diagnostics;

namespace Gridline {
public static class GridlineGit {
    public static string Pull(string root){
        string Git(string args){
            var start=new ProcessStartInfo(File.Exists("/usr/bin/git")?"/usr/bin/git":"git",args){
                WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardOutput=true,RedirectStandardError=true
            };
            start.EnvironmentVariables["GIT_TERMINAL_PROMPT"]="0";
            using(var p=Process.Start(start)){
                var output=p.StandardOutput.ReadToEndAsync();
                var errors=p.StandardError.ReadToEndAsync();
                if(!p.WaitForExit(90000)){
                    p.Kill();
                    throw new Exception("Git timed out. Check your connection and Git status.");
                }
                if(p.ExitCode!=0)throw new Exception(errors.Result+" "+output.Result+" Check git status before retrying.");
                return output.Result.Trim();
            }
        }
        if(Git("rev-parse --show-prefix")!="" || Git("branch --show-current")!="unity-v8" ||
           Git("config --get remote.origin.url")!="https://github.com/Jeet-Bharucha/gridline-gp.git")
            throw new Exception("Open the Unity folder of your Gridline GP unity-v8 clone.");
        if(Git("diff --cached --name-only")!="" ||
           Git("diff --name-only -- . :(exclude)Unity/ProjectSettings/ProjectVersion.txt")!="")
            throw new Exception("Local edits found. Commit or stash them before updating.");
        Git("fetch --no-tags origin refs/heads/unity-v8");
        string target=Git("rev-parse FETCH_HEAD");
        if(Git("rev-list --count "+target+"..HEAD")!="0")
            throw new Exception("Local commits found. Review your branch in Git.");
        Git("merge --ff-only --no-overwrite-ignore "+target);
        return Git("log -1 --oneline");
    }
}
}
