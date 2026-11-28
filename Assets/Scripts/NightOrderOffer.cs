using UnityEngine;
using UnityEngine.UIElements;

namespace AfterHours
{
    internal sealed partial class NightGame
    {
        internal FieldOrder? OrderOffer { get; private set; }
        internal float OrderSignature { get; private set; }
        internal bool OrderKeyReleased { get; private set; }
        const float SignSeconds = .85f;
        Vector3 offerAt;
        float openingReach;

        bool OrderAvailable(FieldOrder order) => !State.detained && !State.beacon && !State.brine.Committed
            && !State.dispatch.orderHeld && NightShiftTrail.Offered(State, order) && !NightFieldOrders.Done(order, State);

        void OpenOrderOffer(FieldOrder order, Vector3 at)
        {
            if (ScreenState != NightScreen.Play || WorkingDispatch || !OrderAvailable(order)) return;
            OrderOffer = order;
            offerAt = at;
            OrderSignature = 0;
            OrderKeyReleased = false;
            openingReach = 0f;
            Player.BeginHandAction(order == FieldOrder.Lights ? NightHandAction.Radio : NightHandAction.Read, at);
            soundscape.Play(at, order == FieldOrder.Lights ? "signal" : "paper", .4f);
        }

        internal void AdvanceOrderOffer(bool keyHeld, float dt)
        {
            if (OrderOffer is not { } order) return;
            if (!OrderAvailable(order) || Vector3.SqrMagnitude(Player.Eyes.position - offerAt) > 2.6f * 2.6f)
            {
                CloseOrderOffer();
                return;
            }

            if (openingReach >= 0f)
            {
                openingReach = Mathf.Clamp01(openingReach + dt / .36f);
                Player.PoseHandAction(openingReach);
                if (openingReach >= 1f)
                {
                    Player.FinishHandAction();
                    openingReach = -1f;
                }
            }

            if (!keyHeld)
            {
                OrderKeyReleased = true;
                if (OrderSignature > 0) Player.CancelHandAction();
                OrderSignature = 0;
                return;
            }
            if (!OrderKeyReleased || dt <= 0) return;

            if (OrderSignature == 0)
            {
                openingReach = -1f;
                Player.BeginHandAction(order == FieldOrder.Lights ? NightHandAction.Radio : NightHandAction.Sign, offerAt);
            }
            OrderSignature = Mathf.Min(1f, OrderSignature + Mathf.Min(dt, .1f) / SignSeconds);
            Player.PoseHandAction(OrderSignature);
            if (OrderSignature < 1f) return;

            Player.FinishHandAction();
            OrderOffer = null;
            OrderSignature = 0;
            OrderKeyReleased = false;
            var job = State.dispatch;
            if (!job.accepted) job.leakPattern = Random.Range(0, 8);
            job.accepted = job.orderHeld = true;
            job.tracked = order;
            job.docket |= 1 << (int)order;
            Emit(offerAt, .32f, order == FieldOrder.Lights ? "signal" : "paper");
            hud.ReceiveDispatch();
            world.Refresh();
            SaveProgress();
        }

        void CloseOrderOffer()
        {
            if (!OrderOffer.HasValue) return;
            if (OrderSignature > 0 || openingReach >= 0f) Player.CancelHandAction();
            openingReach = -1f;
            OrderOffer = null;
            OrderSignature = 0;
            OrderKeyReleased = false;
        }
    }

    internal sealed partial class NightInterface
    {
        VisualElement orderSheet;
        FieldOrder? drawnOffer;
        Label signatureHint;
        Meter signatureInk;

        void TickOrderOffer()
        {
            var order = game.OrderOffer;
            if (drawnOffer != order)
            {
                orderSheet?.RemoveFromHierarchy();
                orderSheet = null;
                drawnOffer = order;
                if (order.HasValue) BuildOrderSheet(order.Value);
            }
            if (!order.HasValue) return;
            Copy(signatureHint, !game.OrderKeyReleased ? "松开，再长按签收" : game.OrderSignature > 0 ? "正在签收" : "长按签收");
            signatureInk.Set(game.OrderSignature);
        }

        void BuildOrderSheet(FieldOrder order)
        {
            var (issuer, request) = order switch
            {
                FieldOrder.Drain => ("毛巾库 · 夜班交接簿", "水从地下室倒灌上来了。管班留了两种排水法，哪种先通就用哪种。"),
                FieldOrder.Lights => ("前台 · 车队来电", "「前挡一片黑，连桥栏都看不见。街区四角的机组，劳驾一台台把它们带起来。」"),
                FieldOrder.Barrier => ("街边泵房 · 桥工交接牌", "配重卸下来就没挂回去。得有人把它送到路口的绞盘上，把桥杆升起来。"),
                FieldOrder.Ledger => ("值班室 · 早班交接簿", "七月那晚的收洗账少了个数。店里还压着一张实收联，麻烦替我把账对上。"),
                FieldOrder.Radio => ("弱电间 · 值班电工留条", "「司机一直守着接应频道。本楼和街外都能送话，替我试通一路，问他桥上怎么样。」"),
                FieldOrder.Survey => ("水文站 · 出艇单", "「河湾的水涨得快。帮我量三段水深，再拍岸上三处水痕。照片洗清楚了，我才敢放车。」"),
                _ => ("旧照相馆 · 印相委托", "旧站名留下两处。请找齐三张旧址底片，把那夜的接应照印出来。")
            };
            orderSheet = Area(root, "order-leaf");
            orderSheet.name = "order-offer";
            Type(orderSheet, issuer, "order-issuer serif");
            Type(orderSheet, OrderName(order), "order-title serif");
            Area(orderSheet, "order-rule");
            Type(orderSheet, request, "order-request serif");
            Type(orderSheet, NightFieldOrders.Terms(order), "order-terms");
            var line = Area(orderSheet, "order-signature");
            Type(line, NightGame.InteractKey.ToString(), "order-keycap");
            signatureHint = Type(line, "", "order-key-label");
            Type(line, "Esc", "order-keycap");
            Type(line, "放回", "order-key-label");
            signatureInk = new Meter(orderSheet, "signature-track", "signature-ink");
        }
    }
}
