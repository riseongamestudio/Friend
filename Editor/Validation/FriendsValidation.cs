using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace RiseOn.Friend.Editor {
    internal sealed class FriendsValidation : IPreprocessBuildWithReport, IPostprocessBuildWithReport {
        internal const string Key = "NSGKFriendListUsageDescription";
        internal static string Export => SessionState.GetString("RiseOn.Friend.Export", "");
        public int callbackOrder => 10000;
        internal static List<SettingsIssue> Issues() {
            var issues = new List<SettingsIssue>();
            var loadedSettings = FriendsSettings.Load();
            if (loadedSettings != null && AssetDatabase.Contains(loadedSettings) && AssetDatabase.GetAssetPath(loadedSettings) != "Assets/RiseOn/Friend/Resources/RiseOnFriendsSettings.asset")
                issues.Add(SettingsIssue.Info("Move the settings asset in the Project window to Assets/RiseOn/Friend/Resources, keeping its .meta. Opening settings never moves assets.", "Select settings asset", () => EditorGUIUtility.PingObject(loadedSettings)).WithIdentity("settings-location", "settings", "Move Friend settings to the canonical Resources folder, preserving its meta file."));

            if (string.IsNullOrWhiteSpace(FriendsSettings.Load()?.appliedReason)) issues.Add(SettingsIssue.Info("Before building iOS, choose " + FriendsActions.ApplyReason + " to save your game's localized reason. Friend adds NSGKFriendListUsageDescription.", "Edit access reason", FriendsSettingsProvider.Open).WithIdentity("access-reason-missing", "settings", "Before building iOS, apply a game-specific Friend access reason in Friend settings.", BuildTarget.iOS));
            if (File.Exists(Export)) {
                try { var value = Read(Export); if (value != null && value != FriendsSettings.Load()?.appliedReason) issues.Add(new SettingsIssue(BuildTarget.iOS, true, "The exported Info.plist has a different friends reason. Choose the export or the applied value on the Friend settings page.", "Review reason", FriendsSettingsProvider.Open).WithIdentity("export-reason-conflict", "last-export", "The last iOS export has a different Friend access reason. Review Friend settings locally.")); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Xml.XmlException or InvalidOperationException) { issues.Add(new SettingsIssue(BuildTarget.iOS, true, "Cannot inspect exported Info.plist: " + error.Message, "Review export", FriendsSettingsProvider.Open).WithIdentity("export-unreadable", "last-export", "The last iOS export could not be inspected. Review the export locally.")); }
            }
            return issues;
        }
        public void OnPreprocessBuild(BuildReport report) {
            if (report.summary.platform is BuildTarget.iOS) ValidateReason(FriendsSettings.Load()?.appliedReason);
        }
        internal static void ValidateReason(string reason) { if (string.IsNullOrWhiteSpace(reason)) throw new BuildFailedException("RiseOn Friend: Enter a game-specific friends access reason and choose " + FriendsActions.ApplyReason + " in Project Settings > RiseOn > Friend."); }
        public void OnPostprocessBuild(BuildReport report) {
            if (report.summary.platform is not BuildTarget.iOS) return;
            var path = Path.Combine(report.summary.outputPath, "Info.plist"); SessionState.SetString("RiseOn.Friend.Export", path);
            Write(path, FriendsSettings.Load()?.appliedReason, false);
#if UNITY_IOS
            var projectPath = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(report.summary.outputPath);
            var project = new UnityEditor.iOS.Xcode.PBXProject(); project.ReadFromFile(projectPath);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "GameKit.framework", false); project.WriteToFile(projectPath);
#endif
        }
        internal static string Read(string path) {
            var document = XDocument.Load(path); var values = Entries(document).ToArray();
            if (values.Length > 1) throw new InvalidOperationException("Info.plist contains duplicate friends usage keys.");
            if (values.Length is 0) return null;
            var value = values[0].ElementsAfterSelf().FirstOrDefault();
            if (value == null || value.Name.LocalName is not "string") throw new InvalidOperationException("The friends usage reason must be a plist string.");
            return value.Value;
        }
        internal static void Write(string path, string reason, bool overwrite) {
            ValidateReason(reason); var current = Read(path);
            if (current != null && current != reason && !overwrite) throw new BuildFailedException("RiseOn Friend: Info.plist has a conflicting NSGKFriendListUsageDescription. Review the exported file in Friend settings; no value was overwritten.");
            var document = XDocument.Load(path); var key = Entries(document).SingleOrDefault();
            if (key == null) document.Root.Element("dict").Add(new XElement("key", Key), new XElement("string", reason));
            else key.ElementsAfterSelf().First().Value = reason;
            // Mono reads an absent DTD subset as empty; Apple rejects the serialized empty brackets.
            var doctype = document.DocumentType;
            if (doctype != null && string.IsNullOrEmpty(doctype.InternalSubset))
                doctype.ReplaceWith(new XDocumentType(doctype.Name, doctype.PublicId, doctype.SystemId, null));
            // Serialize before opening the output so malformed XML never truncates the file.
            var text = document.ToString(); var temporary = path + ".friends-" + Guid.NewGuid().ToString("N");
            try { File.WriteAllText(temporary, text, new System.Text.UTF8Encoding(false)); File.Replace(temporary, path, null); }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        private static IEnumerable<XElement> Entries(XDocument document) { return document.Root?.Element("dict")?.Elements("key").Where(element => element.Value is Key) ?? throw new InvalidOperationException("The export is not an XML plist dictionary."); }
    }
}