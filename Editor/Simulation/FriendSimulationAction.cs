using System;
using System.Collections.Generic;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Friend.Editor {
    internal enum FriendSimulationOperation { Set, Reset, Complete, Resume }
    [Serializable]
    internal sealed class FriendSimulationInput {
        public FriendScenario? scenario;
        public FriendSimulationOperation operation;
    }

    internal sealed class FriendSimulationAction : ICoreAction {
        internal const string Id = "friend.simulation.set";
        public ActionDescriptor Descriptor { get; } = new() {
            id = Id, kind = ActionKind.Mutation, headless = true, undo = true,
            description = "Set the Editor scenario, or run a Play mode simulation operation: Set, Reset, Complete, Resume",
            sideEffects = "Changes this user's simulated device or the running simulated session"
        };
        internal static void Register(List<ICoreAction> actions) {
            Revision.RegisterContext("friend.simulation", () => FriendSimulationSettings.instance.scenario.ToString());
            ProviderRegistry.Register<FriendSimulationInput>(new FriendSimulationAction(), actions);
        }
        private static FriendSimulationInput Parse(string json) {
            var input = ActionInput.Parse<FriendSimulationInput>(json);
            if (input.operation is not FriendSimulationOperation.Set && input.scenario != null) throw new ArgumentException("scenario requires operation Set.");
            return input;
        }
        public ActionPlan Preview(string inputJson) {
            Parse(inputJson);
            return new ActionPlan { actionId = Id, inputJson = inputJson ?? "{}", revision = Revision.Current() };
        }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            IssueService.RequireMutation();
            if (plan == null || plan.actionId != Id || plan.revision != expectedRevision || expectedRevision != Revision.Current()) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            var input = Parse(plan.inputJson);
            if (input.operation is FriendSimulationOperation.Set) {
                var device = FriendSimulationSettings.instance;
                if (input.scenario == null || input.scenario == device.scenario) return new ActionResult { status = "noOp", message = device.scenario.ToString() };
                Undo.RecordObject(device, "Change Friend simulation");
                device.scenario = input.scenario.Value;
                device.Store();
                return new ActionResult { status = "applied", changed = true, undo = true };
            }
            if (!Application.isPlaying) return new ActionResult { status = "unsupportedMode", errorCode = "unsupportedMode", message = "This operation requires Play mode." };
            if (FriendSimulation.Current == null) return new ActionResult { status = "noOp" };
            switch (input.operation) {
                    case FriendSimulationOperation.Reset: FriendSimulation.Reset(); break;
                    case FriendSimulationOperation.Complete: FriendSimulation.Current?.Complete(); break;
                    case FriendSimulationOperation.Resume: FriendSdk.Resume(); break;
            }
            return new ActionResult { status = "applied", changed = true };
        }
    }
}