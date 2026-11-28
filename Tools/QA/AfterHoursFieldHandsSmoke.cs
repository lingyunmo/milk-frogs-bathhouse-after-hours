using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AfterHours
{
    internal sealed partial class AfterHoursBrineSmoke
    {
        IEnumerator ReviewFieldHands(string folder, NightInterface ui)
        {
            Directory.CreateDirectory(folder);
            game.NewNight();
            var state = game.State;
            var world = (NightWorld)typeof(NightGame).GetField("world", Flags).GetValue(game);
            void Stand(Vector3 feet, Vector3 at)
            {
                Aim(feet, at);
                state.torch = true;
                state.charge = 260;
                game.Player.SetTorch(true);
                game.Player.SetTorchVisible(true);
                game.Player.AdvanceTorch(game, .1f);
                typeof(NightInterface).GetField("arrival", Flags).SetValue(ui, Time.unscaledTime - 30);
                game.Atlas.Track(state, feet);
                ui.Tick();
            }
            void Step(NightTarget target, bool press, bool down, float dt)
                => Call("AdvanceContact", target, press, down, dt);
            IEnumerator Shot(string name, bool hands = true)
                => CaptureField(Path.Combine(folder, name + ".jpg"), ui, hands);

            var door = world.KeyDoors.First(d => d.Name == "毛巾库");
            var key = targets.First(t => t.Motion == NightHandAction.Unlock && t.Item == NightItemId.LinenKey &&
                                          Vector3.Distance(t.Position, door.Position) < 2);
            state.collected.Add("key-linen");
            Stand(door.Position - door.Inward * 1.30f + Vector3.up * .07f, key.HandPoint.Value);
            Need(key.Available(), "Chosen key does not fit this side of the door");
            Call("FocusTarget", .016f);
            Need(game.Focus == key, "Keyhole cannot be acquired through the reticle");
            Step(key, true, true, .15f);
            var frame = Shot("key-reach"); while (frame.MoveNext()) yield return frame.Current;
            Step(key, false, false, .34f);
            Need(!state.collected.Contains("key-linen-used"), "Tap unlocked before the key turned");
            frame = Shot("key-turn"); while (frame.MoveNext()) yield return frame.Current;
            Step(key, false, false, .26f);
            Need(state.collected.Contains("key-linen-used"), "A single tap failed to turn the key");

            var job = targets.Single(t => t.Immediate && Vector3.Distance(t.Position, NightShiftTrail.Stations.First(x => x.Order == FieldOrder.Drain).At) < .05f && t.Available());
            Stand(new Vector3(job.Position.x - .60f, 3.65f, job.Position.z - .92f), job.Position);
            Call("FocusTarget", .016f);
            Need(game.Focus == job, "Order cannot be read from the front of the shelf");
            Step(job, true, true, .016f);
            for (int i = 0; i < 15; i++) game.AdvanceOrderOffer(true, .08f);
            Need(game.OrderOffer == FieldOrder.Drain && !state.dispatch.orderHeld, "Opening F also signed the order");
            frame = Shot("order-read", false); while (frame.MoveNext()) yield return frame.Current;
            game.AdvanceOrderOffer(false, .016f);
            for (int i = 0; i < 6; i++) game.AdvanceOrderOffer(true, .08f);
            frame = Shot("order-sign"); while (frame.MoveNext()) yield return frame.Current;
            game.AdvanceOrderOffer(false, .016f);
            Need(game.OrderSignature == 0 && !state.dispatch.orderHeld, "Released signature accepted");
            for (int i = 0; i < 12; i++) game.AdvanceOrderOffer(true, .08f);
            Need(state.dispatch.orderHeld && game.OrderOffer == null, "Completed signature did not register");
            game.NewNight(); state = game.State;
            state.brine.stage = BrineStage.Unsealed; world.Refresh();
            var sample = Target("提起试验核聚变样芯");
            Stand(BrineRoute.Sample + new Vector3(.6f, -.95f, -.78f), BrineRoute.Sample);
            Step(sample, true, true, .3f);
            Need(!world.HeavyPickup(sample.Item).activeSelf, "Two copies of the case during the lift");
            Step(sample, false, false, .4f);
            Need(world.HeavyPickup(sample.Item).activeSelf, "Interrupted lift left an empty shelf");
            Need(state.brine.stage == BrineStage.Unsealed, "Releasing the case still took it");
            Step(sample, true, true, .35f);
            Step(sample, false, true, .42f);
            Need(state.brine.stage == BrineStage.Carrying, "Case never reached the player's hands");
            var socket = Target("部署样芯 · 封锁车道");
            Stand(new Vector3(274.1f, .07f, -30.5f), BrineRoute.Socket);
            void ReadSocket()
            {
                Need(socket.Available() && game.RepairView == null, "Socket was not available");
                Step(socket, true, true, .5f);
                Step(socket, false, true, .62f);
                Need(game.RepairView != null && !game.HandlingItem, "Socket skipped its confirmation");
                Enter(1);
            }
            ReadSocket();
            Call("AdvancePlacement", .40f);
            Call("CancelPlacement");
            Need(state.brine.stage == BrineStage.Carrying && !state.brine.arming, "Interrupted placement consumed the case");
            ReadSocket();
            Need(game.HandlingItem && !state.brine.arming, "Confirming instantly sealed the road");
            Call("AdvancePlacement", .34f);
            frame = Shot("sample-lift"); while (frame.MoveNext()) yield return frame.Current;
            Call("AdvancePlacement", .60f);
            frame = Shot("sample-seat"); while (frame.MoveNext()) yield return frame.Current;
            Call("AdvancePlacement", .36f);
            Need(state.brine.arming && !game.HandlingItem && GameObject.Find("接入底座的交运匣"), "No case installed at the socket");
            frame = Shot("sample-installed",false); while (frame.MoveNext()) yield return frame.Current;
            Debug.Log("FIELD HANDS PASS key tap, release, physical order, signature, sample and socket");
        }
    }
}
