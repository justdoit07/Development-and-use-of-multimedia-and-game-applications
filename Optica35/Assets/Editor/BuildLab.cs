using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FocusUnity
{
    public static class BuildLab
    {
        [MenuItem("Focus/Build Windows x64")]
        public static void BuildWindows()
        {
            const string scene="Assets/Scenes/OpticsLab.unity";
            string folder=Path.GetFullPath("Build/Windows");
            Directory.CreateDirectory(folder);
            PlayerSettings.companyName="Focus Lab";
            PlayerSettings.productName="Фокус";
            PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=760;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true;
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{scene},locationPathName=Path.Combine(folder,"Focus.exe"),
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            if(result.summary.result!=BuildResult.Succeeded)throw new System.Exception("Unity build: "+result.summary.result);
            Debug.Log("Windows Player: "+folder);
        }
    }
}
