#if UNITY_EDITOR
using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace BallBlastMania.Editor
{
    /// <summary>
    /// Ensures MediaProjection recorder service & permissions are injected ONLY into Development/Debug
    /// Android builds, and stripped completely from Release AAB/APK builds.
    /// </summary>
    public class DebugAndroidPostProcessor : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 999;

        private const string AndroidNs = "http://schemas.android.com/apk/res/android";

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            if (!EditorUserBuildSettings.development)
            {
                // Strip debug recorder Java files from Release builds
                string javaDir = Path.Combine(unityLibraryPath, "src", "main", "java", "com", "royals", "cannonballcrusher", "debugrec");
                if (Directory.Exists(javaDir))
                {
                    Directory.Delete(javaDir, true);
                    Debug.Log("[DebugAndroidPostProcessor] Stripped debugrec plugin from Release Gradle project.");
                }
                return;
            }

            string manifestPath = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning($"[DebugAndroidPostProcessor] AndroidManifest.xml not found at {manifestPath}");
                return;
            }

            var doc = new XmlDocument();
            doc.Load(manifestPath);

            var manifestNode = doc.SelectSingleNode("/manifest") as XmlElement;
            var appNode = doc.SelectSingleNode("/manifest/application") as XmlElement;
            if (manifestNode == null || appNode == null) return;

            EnsurePermission(doc, manifestNode, "android.permission.FOREGROUND_SERVICE");
            EnsurePermission(doc, manifestNode, "android.permission.FOREGROUND_SERVICE_MEDIA_PROJECTION");
            EnsurePermission(doc, manifestNode, "android.permission.POST_NOTIFICATIONS");

            EnsureActivity(doc, appNode);
            EnsureService(doc, appNode);

            doc.Save(manifestPath);
            Debug.Log("[DebugAndroidPostProcessor] Injected debug MediaProjection permissions & service into Debug AndroidManifest.xml.");
        }

        private static void EnsurePermission(XmlDocument doc, XmlElement manifest, string permName)
        {
            foreach (XmlNode child in manifest.ChildNodes)
            {
                if (child is XmlElement el && el.Name == "uses-permission" &&
                    el.GetAttribute("name", AndroidNs) == permName)
                {
                    return;
                }
            }
            var node = doc.CreateElement("uses-permission");
            node.SetAttribute("name", AndroidNs, permName);
            manifest.PrependChild(node);
        }

        private static void EnsureActivity(XmlDocument doc, XmlElement app)
        {
            const string actName = "com.royals.cannonballcrusher.debugrec.DebugProjectionActivity";
            foreach (XmlNode child in app.ChildNodes)
            {
                if (child is XmlElement el && el.Name == "activity" &&
                    el.GetAttribute("name", AndroidNs) == actName)
                {
                    return;
                }
            }
            var act = doc.CreateElement("activity");
            act.SetAttribute("name", AndroidNs, actName);
            act.SetAttribute("theme", AndroidNs, "@android:style/Theme.Translucent.NoTitleBar");
            act.SetAttribute("exported", AndroidNs, "false");
            app.AppendChild(act);
        }

        private static void EnsureService(XmlDocument doc, XmlElement app)
        {
            const string svcName = "com.royals.cannonballcrusher.debugrec.DebugScreenRecordService";
            foreach (XmlNode child in app.ChildNodes)
            {
                if (child is XmlElement el && el.Name == "service" &&
                    el.GetAttribute("name", AndroidNs) == svcName)
                {
                    return;
                }
            }
            var svc = doc.CreateElement("service");
            svc.SetAttribute("name", AndroidNs, svcName);
            svc.SetAttribute("foregroundServiceType", AndroidNs, "mediaProjection");
            svc.SetAttribute("exported", AndroidNs, "false");
            app.AppendChild(svc);
        }
    }
}
#endif
