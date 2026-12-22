using System;
using RiseOn.Auth.Editor;
using System.Collections.Generic;
using UnityEditor;
using LitMotion;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Friend.Editor {
    internal sealed class FriendSimulationOverlay : IDisposable {
        private static readonly List<FriendSimulationOverlay> instances = new();
        private static FriendSimulationOverlay active;
        private Action<FriendState> subscription;
        private FriendCursor next;
        private long invalidation = -1;
        private SocialSimulationDock dock;
        private Label state;
        private bool disposed;
        private float opacity;
        private MotionHandle fade;
        internal static void Show() {
            if (!Application.isPlaying) return;
            if (active != null) { active.dock.Activate(); return; }
            active = new FriendSimulationOverlay(); instances.Add(active); Build(active);

            static void Build(FriendSimulationOverlay context) {
                context.dock = SocialSimulationDock.Open("Friend", FriendSimulationSettings.instance.sortingOrder);
                var root = context.dock.Root;
                root.style.opacity = 0;
                root.Add(new Label("FRIENDS SIMULATION · Editor only"));
                context.state = new Label(); context.state.style.whiteSpace = WhiteSpace.Normal; root.Add(context.state);
                Add(root, "Load friends", async () => { var result = await FriendSdk.LoadFriendsAsync(FriendSimulationSettings.instance.count); context.next = result.IsSuccess ? result.Value.Next : null; });
                Add(root, "Next page", async () => { if (context.next != null) { var result = await FriendSdk.LoadFriendsAsync(FriendSimulationSettings.instance.count, context.next); context.next = result.IsSuccess ? result.Value.Next : null; } });
                Add(root, "Refresh friends", async () => { var result = await FriendSdk.LoadFriendsAsync(FriendSimulationSettings.instance.count, forceReload: true); context.next = result.IsSuccess ? result.Value.Next : null; });
                Add(root, "Request friends access", async () => { await FriendSdk.RequestFriendsAccessAsync(); });
                Add(root, "Show add friend (search / Messages)", async () => { await FriendSdk.ShowAddFriendAsync(); });
                Add(root, "Complete pending callback", () => FriendSimulation.Current?.Complete());
                Add(root, "Recheck permission on resume", FriendSdk.Resume);
                Add(root, "Hide simulation controls", Close);
                context.subscription = value => { if (context.invalidation != value.InvalidationVersion) { context.invalidation = value.InvalidationVersion; context.next = null; } context.state.text = $"{RiseOn.Auth.AuthSdk.State.Platform} · {value.Access}\nGeneration {value.Generation} · Version {value.Version} · Invalidated {value.InvalidationVersion}\n{value.Error}"; };
                FriendSdk.StateChanged += context.subscription; context.subscription(FriendSdk.State);
                context.fade = LMotion.Create(0f, 1f, .2f).Bind(value => { if (!context.disposed) { context.opacity = value; context.dock.Root.style.opacity = value; } });
                EditorApplication.update += context.Update;
                static void Add(VisualElement root, string text, Action action) { root.Add(new Button(() => { try { action(); } catch (Exception error) { UnityEngine.Debug.LogException(error); } }) { text = text }); }
            }
        }
        internal static void Close() {
            if (active == null) return;
            FriendSdk.StateChanged -= active.subscription; active.subscription = null;
            active.dock?.Root.SetEnabled(false);
            var closing = active; active = null;
            if (closing.fade.IsActive()) closing.fade.Cancel();
            closing.fade = LMotion.Create(closing.opacity, 0f, .2f).WithOnComplete(closing.Dispose).Bind(value => { if (!closing.disposed) closing.dock.Root.style.opacity = value; });
        }
        internal static void Stop() { foreach (var overlay in instances.ToArray()) overlay.Dispose(); }
        private void Update() {
            if (!dock.IsAlive || !Application.isPlaying) { Dispose(); return; }
        }
        public void Dispose() {
            if (disposed) return;
            disposed = true; if (fade.IsActive()) fade.Cancel(); EditorApplication.update -= Update; FriendSdk.StateChanged -= subscription; instances.Remove(this);
            if (active == this) active = null;
            dock.Dispose();
        }
    }
}