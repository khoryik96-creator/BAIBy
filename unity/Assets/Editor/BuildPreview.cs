using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BAIby.Editor
{
    public static class BuildPreview
    {
        [MenuItem("BAIby/Build Browser Preview")]
        public static void BuildWeb()
        {
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new BuildFailedException("Enable the Nursery scene in Build Profiles before building.");

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new BuildFailedException("Install Web Build Support for this Unity editor.");

            using var splash = new CreamSplash();
            var output = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "build", "Web"));
            var previousCompression = PlayerSettings.WebGL.compressionFormat;
            var previousTemplate = PlayerSettings.WebGL.template;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.template = "PROJECT:BAIby";
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.WebGL,
                });

                if (report.summary.result != BuildResult.Succeeded || !File.Exists(Path.Combine(output, "index.html")))
                    throw new BuildFailedException($"Browser preview build failed: {report.summary.result}.");

                Debug.Log($"BAIby browser preview written to {output}");
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = previousCompression;
                PlayerSettings.WebGL.template = previousTemplate;
            }
        }

        // The test site (Vercel): the same game, gzipped, with the loader unzipping it itself when the host does not say the
        // files are compressed, so any static host can serve it. Every build workflow first leaves the pet layers the game no
        // longer loads out of its own checkout (tools/build/leave_out_composed_pets.py).
        public static void BuildWebTest()
        {
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new BuildFailedException("Enable the Nursery scene in Build Profiles before building.");

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new BuildFailedException("Install Web Build Support for this Unity editor.");

            using var splash = new CreamSplash();
            var output = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "build", "WebTest"));
            var previousCompression = PlayerSettings.WebGL.compressionFormat;
            var previousFallback = PlayerSettings.WebGL.decompressionFallback;
            var previousTemplate = PlayerSettings.WebGL.template;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.template = "PROJECT:BAIby";
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.WebGL,
                });

                if (report.summary.result != BuildResult.Succeeded || !File.Exists(Path.Combine(output, "index.html")))
                    throw new BuildFailedException($"Test site build failed: {report.summary.result}.");

                Debug.Log($"BAIby test site written to {output}");
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = previousCompression;
                PlayerSettings.WebGL.decompressionFallback = previousFallback;
                PlayerSettings.WebGL.template = previousTemplate;
            }
        }

        // A test APK for phones: debug-signed (no keystore needed), portrait, IL2CPP ARM64 (64-bit only phones run it), with
        // the playtest tools (BAIBY_PLAYTEST: developer mode and test unlocks in Grown-ups).
        // The store build will add a release keystore, an app bundle and the icons (docs/store-release.md).
        [MenuItem("BAIby/Build Android Test APK")]
        public static void BuildAndroid()
        {
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new BuildFailedException("Enable the Nursery scene in Build Profiles before building.");

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Install Android Build Support for this Unity editor.");

            PlayerSettings.productName = "BAIby";
            PlayerSettings.companyName = "BAIby";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.baiby.preview");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.useCustomKeystore = false;
            // Test APKs keep the playtest tools (developer mode, test unlocks); a store build leaves this define out.
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, "BAIBY_PLAYTEST");
            EditorUserBuildSettings.buildAppBundle = false;

            using var splash = new CreamSplash();
            var output = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "build", "Android", "BAIby.apk"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
            });

            if (report.summary.result != BuildResult.Succeeded || !File.Exists(output))
                throw new BuildFailedException($"Android test build failed: {report.summary.result}.");

            Debug.Log($"BAIby Android test APK written to {output}");
        }

        // Unity's start screen in the game's colours: its logo dark on cream, between the cream loading page
        // (WebGLTemplates/BAIby) and the game. Once the build is done, the project gets its own settings back.
        private sealed class CreamSplash : IDisposable
        {
            private readonly Color ground = PlayerSettings.SplashScreen.backgroundColor;
            private readonly PlayerSettings.SplashScreen.UnityLogoStyle logo = PlayerSettings.SplashScreen.unityLogoStyle;

            public CreamSplash()
            {
                PlayerSettings.SplashScreen.backgroundColor = new Color32(255, 241, 220, 255);
                PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.DarkOnLight;
            }

            public void Dispose()
            {
                PlayerSettings.SplashScreen.backgroundColor = ground;
                PlayerSettings.SplashScreen.unityLogoStyle = logo;
            }
        }
    }
}
