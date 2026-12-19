using System;
using System.IO;
using RiseOn.Auth;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Friends.Editor {
    internal sealed class FriendsSettingsProvider : SettingsProvider {
        private Vector2 scroll;
        private string draft, preview, message;
        private bool edited;
        internal string Draft { get => draft; set { draft = value; edited = true; preview = message = null; } }
        internal string Error => message;
        internal bool ShowReasonError => edited && string.IsNullOrWhiteSpace(draft);
        internal FriendsSettingsProvider() : base("Project/RiseOn/Friends", SettingsScope.Project) { label = "Friends"; }
        [SettingsProvider] private static SettingsProvider Create() { return new FriendsSettingsProvider(); }
        [MenuItem("RiseOn/Friends/Settings")] internal static void Open() { SettingsService.OpenProjectSettings("Project/RiseOn/Friends"); }
        public override void OnActivate(string searchContext, UnityEngine.UIElements.VisualElement rootElement) { draft ??= FriendsSettings.Load()?.appliedReason ?? ""; Undo.undoRedoPerformed += Changed; }
        internal bool HasUnapplied => draft != null && draft != (FriendsSettings.Load()?.appliedReason ?? "");
        public override void OnDeactivate() {
            Undo.undoRedoPerformed -= Changed;
            if (!HasUnapplied) { ClearDraft(); return; }
            if (string.IsNullOrWhiteSpace(draft)) {
                if (!EditorUtility.DisplayDialog("Invalid Friends access reason", "The access reason cannot be empty or whitespace. Keep the draft to correct it when you return, or discard it. Nothing will be applied.", "Keep draft", FriendsActions.DiscardReason)) ClearDraft();
                return;
            }
            if (EditorUtility.DisplayDialog("Unapplied Friends access reason", "Choose " + FriendsActions.ApplyReason + " to save the text, or " + FriendsActions.DiscardReason + " to drop it? Exported Info.plist files are separate.", FriendsActions.ApplyReason, FriendsActions.DiscardReason)) ApplyDraft(draft);
            else ClearDraft();
        }
        private void Changed() { preview = message = null; }
        internal void ClearDraft() { draft = preview = message = null; edited = false; }
        internal void ApplyDraft(string value) { edited = true; if (Run(() => Apply(value))) ClearDraft(); }
        public override void OnGUI(string searchContext) {
            draft ??= FriendsSettings.Load()?.appliedReason ?? "";
            var width = EditorGUIUtility.labelWidth; EditorGUIUtility.labelWidth = Mathf.Clamp(EditorGUIUtility.currentViewWidth * .38f, 96, 130);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            try {
                SettingsIssue.Draw(FriendsValidation.Issues());
                using (var section = Section.Foldout("Friends.Reason", "Access reason", "Only games installing Friends declare this iOS permission.")) {
                    if (section.Open) {
                        EditorGUILayout.HelpBox("Write the reason players see in the iOS friends permission prompt. Localize InfoPlist.strings in your game. Android uses the platform consent screen.", MessageType.Info);
                        EditorGUI.BeginChangeCheck(); var next = EditorGUILayout.TextArea(draft, GUILayout.MinHeight(54)); if (EditorGUI.EndChangeCheck()) Draft = next;
                        if (ShowReasonError) EditorGUILayout.HelpBox("The access reason cannot be empty or whitespace. Enter a game-specific reason before choosing " + FriendsActions.ApplyReason + ".", MessageType.Error);
                        else if (string.IsNullOrWhiteSpace(draft)) EditorGUILayout.HelpBox("Enter a game-specific access reason, then choose " + FriendsActions.PreviewReason + " before " + FriendsActions.ApplyReason + ".", MessageType.Info);
                        if (message != null) EditorGUILayout.HelpBox(message, MessageType.Error);
                        EditorGUILayout.LabelField("Applied reason", EditorStyles.boldLabel);
                        EditorGUILayout.LabelField(FriendsSettings.Load()?.appliedReason ?? "No reason applied", EditorStyles.wordWrappedLabel);
                        if (GUILayout.Button(FriendsActions.PreviewReason)) { preview = draft; message = null; }
                        if (HasUnapplied && GUILayout.Button(FriendsActions.DiscardReason)) { ClearDraft(); draft = FriendsSettings.Load()?.appliedReason ?? ""; }
                        if (preview != null) {
                            EditorGUILayout.HelpBox(FriendsActions.ApplyReason + " writes Assets/RiseOn/Friends/Resources/RiseOnFriendsSettings.asset. iOS builds add NSGKFriendListUsageDescription to the exported Info.plist with exactly this value:\n" + preview, MessageType.Info);
                        }
                        using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(preview))) {
                            if (GUILayout.Button(FriendsActions.ApplyReason)) ApplyDraft(preview);
                        }
                        var path = FriendsValidation.Export;
                        if (File.Exists(path)) {
                            EditorGUILayout.HelpBox("Last export: " + path + "\nChoose its value as your draft, or explicitly replace its friends reason with the applied value. Other keys stay untouched.", MessageType.Info);
                            if (GUILayout.Button("Use export as draft")) Run(() => { Draft = FriendsValidation.Read(path) ?? ""; });
                            if (GUILayout.Button("Replace access reason in export")) Run(() => FriendsValidation.Write(path, FriendsSettings.Load()?.appliedReason, true));
                        }
                    }
                }
                using (var section = Section.Foldout("Friends.Boot", "Boot", "Add FriendsSdk.Boot after AuthSdk.Boot.")) {
                    if (section.Open) { EditorGUILayout.HelpBox("Friends boot prepares the adapter and observes Auth. It never loads friends or opens consent. LocalOnly keeps local play available.", MessageType.Info); if (GUILayout.Button("Open boot plan")) SettingsService.OpenProjectSettings("Project/RiseOn/Bootstrapper"); }
                }
                using (var section = Section.Foldout("Friends.Simulation", "Editor simulation", "Fixtures use the current AuthSdk simulation session.")) {
                    if (section.Open) {
                        var fixture = FriendsSimulationSettings.instance;
                        ChoiceFieldUtils.Value(new GUIContent("Platform"), new[] { ("Android", AuthPlatform.Android), ("iOS", AuthPlatform.IOS) }, fixture.platform, value => Change(fixture, () => fixture.platform = value));
                        ChoiceFieldUtils.Enum(new GUIContent("Scenario"), fixture.scenario, value => Change(fixture, () => fixture.scenario = value));
                        EditorGUI.BeginChangeCheck(); var count = EditorGUILayout.IntField(new GUIContent("Page count", "Overlay actions only; the SDK has no default page size."), fixture.count); var order = EditorGUILayout.IntField(new GUIContent("Overlay order", "Native simulation range: 30000–32767."), fixture.sortingOrder);
                        if (EditorGUI.EndChangeCheck()) Change(fixture, () => { fixture.count = Math.Max(1, count); fixture.sortingOrder = Mathf.Clamp(order, 30000, 32767); });
                        EditorGUILayout.HelpBox("Library/RiseOn/FriendsSimulation stores fixtures. Match Auth's simulation platform. Changes affect the next operation. Pending holds a callback until Complete pending is pressed.", MessageType.Info);
                        if (EditorApplication.isPlaying && GUILayout.Button("Show simulation controls")) FriendsSimulationOverlay.Show();
                    }
                }
            } finally { EditorGUILayout.EndScrollView(); EditorGUIUtility.labelWidth = width; }
            static void Change(FriendsSimulationSettings settings, Action action) { Undo.RecordObject(settings, "Change Friends simulation"); action(); settings.Store(); }
        }
        internal bool Run(Action action) { try { action(); message = null; return true; } catch (Exception error) { message = error.Message; return false; } }
        internal static void Apply(string value) {
            FriendsValidation.ValidateReason(value); var settings = FriendsSettings.Load();
            if (settings == null) {
                Directory.CreateDirectory("Assets/RiseOn/Friends/Resources"); AssetDatabase.Refresh();
                const string path = "Assets/RiseOn/Friends/Resources/RiseOnFriendsSettings.asset";
                if (File.Exists(path)) throw new IOException("A different asset already occupies " + path + ". Move it before applying Friends settings.");
                settings = ScriptableObject.CreateInstance<FriendsSettings>(); settings.appliedReason = value;
                try {
                    AssetDatabase.CreateAsset(settings, path);
                    if (!AssetDatabase.Contains(settings)) throw new IOException("Unity could not create Friends settings. Your draft is preserved.");
                    Undo.RegisterCreatedObjectUndo(settings, FriendsActions.ApplyReason);
                } catch { if (!AssetDatabase.Contains(settings)) UnityEngine.Object.DestroyImmediate(settings); throw; }
            } else {
                using (File.Open(AssetDatabase.GetAssetPath(settings), FileMode.Open, FileAccess.Write, FileShare.ReadWrite)) { }
                Undo.RecordObject(settings, FriendsActions.ApplyReason); settings.appliedReason = value;
            }
            DeferredSave.Request(settings); Undo.SetCurrentGroupName(FriendsActions.ApplyReason);
        }
    }
}