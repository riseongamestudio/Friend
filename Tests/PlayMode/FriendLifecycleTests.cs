using Cysharp.Threading.Tasks;
using System.Collections;
using NUnit.Framework;
using RiseOn.Auth;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.TestTools;

namespace RiseOn.Friend.PlayTests {
    internal sealed class FriendLifecycleTests {
        [UnityTest] public IEnumerator BootAndEditorPaginationUseAuthGeneration() {
            FriendSdk.Shutdown();
            var auth = AuthSdk.Boot.ExecuteAsync(null, System.Threading.CancellationToken.None).AsTask(); while (!auth.IsCompleted) yield return null;
            Assert.That((AuthSdk.State.Status is AuthStatus.SignedIn), Is.True); Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.SignedIn));
            FriendSdk.Initialize(); Assert.That(FriendSdk.State.Generation, Is.EqualTo(AuthSdk.State.Generation));
            Assert.That(FriendSdk.State.Access, Is.EqualTo(FriendAccess.Unknown));
            var first = FriendSdk.LoadFriendsAsync(2).AsTask(); while (!first.IsCompleted) yield return null;
            Assert.That(first.Result.IsSuccess, Is.True); Assert.That(first.Result.Value.Next, Is.Not.Null);
            var next = FriendSdk.LoadFriendsAsync(2, first.Result.Value.Next).AsTask(); while (!next.IsCompleted) yield return null;
            Assert.That(next.Result.IsSuccess, Is.True); Assert.That(next.Result.Value.Players[0].Id, Is.Not.EqualTo(first.Result.Value.Players[0].Id));
            Assert.That(GameObject.Find("Social simulation dock (Editor only)")?.GetComponent<UnityEngine.UIElements.UIDocument>(), Is.Not.Null);
            FriendSdk.Shutdown(); yield return null;
            Assert.That(GameObject.Find("RiseOn Friend"), Is.Null);
            Assert.That(GameObject.Find("Social simulation dock (Editor only)")?.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement.Query<UnityEngine.UIElements.Button>().ToList().Exists(button => button.text is "Friend"), Is.False);
        }
    }
}