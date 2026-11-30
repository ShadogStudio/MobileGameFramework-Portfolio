#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace MobileGameFramework.Editor
{
    // EOS installs its legacy template again during each build. Adapt the generated
    // module after installation, using the host Unity project's Android toolchain.
    public sealed class AccountAndroidBuild : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10000;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string rootGradle = Path.Combine(Path.GetDirectoryName(path), "build.gradle");
            string root = File.ReadAllText(rootGradle);
            if (!root.Contains("com.android.built-in-kotlin")) {
                var version = System.Text.RegularExpressions.Regex.Match(root, @"id 'com.android.library' version '([^']+)' apply false");
                if (!version.Success) throw new UnityEditor.Build.BuildFailedException("Cannot locate host Android Gradle plugin version");
                root = root.Replace(version.Value, version.Value + "\n    id 'com.android.built-in-kotlin' version '" + version.Groups[1].Value + "' apply false");
                File.WriteAllText(rootGradle, root);
            }
            foreach (string gradle in new[] { Path.Combine(path, "build.gradle"), Path.Combine(Path.GetDirectoryName(path), "launcher", "build.gradle") }) {
                string contents = File.ReadAllText(gradle);
                if (!contents.Contains("// MGF EOS desugaring"))
                    File.AppendAllText(gradle, "\n// MGF EOS desugaring\nandroid { compileOptions { coreLibraryDesugaringEnabled true } }\ndependencies { coreLibraryDesugaring 'com.android.tools:desugar_jdk_libs:2.1.5' }\n");
            }
            string module = Path.Combine(path, "eos_dependencies.androidlib", "build.gradle");
            if (!File.Exists(module)) return;
            File.WriteAllText(module, @"apply plugin: 'com.android.library'
android {
    namespace 'com.pew.eos_dependencies'
    compileSdk getProperty('unity.compileSdkVersion') as int
    buildToolsVersion getProperty('unity.buildToolsVersion')
    sourceSets { main {
        manifest.srcFile 'AndroidManifest.xml'
        java.srcDirs = ['src']
        res.srcDirs = ['res']
        assets.srcDirs = ['assets']
        jniLibs.srcDirs = ['libs']
    }}
    defaultConfig { minSdk 25 }
}
dependencies {
    implementation 'androidx.appcompat:appcompat:1.5.1'
    implementation 'androidx.constraintlayout:constraintlayout:2.1.4'
    implementation 'androidx.security:security-crypto:1.0.0'
    implementation 'androidx.browser:browser:1.4.0'
}
");
            // Modern AGP takes namespace from Gradle rather than the manifest.
            string manifest = Path.Combine(Path.GetDirectoryName(module), "AndroidManifest.xml");
            var xml = new System.Xml.XmlDocument();
            xml.Load(manifest);
            xml.DocumentElement.RemoveAttribute("package");
            xml.Save(manifest);
        }
    }
}
#endif
