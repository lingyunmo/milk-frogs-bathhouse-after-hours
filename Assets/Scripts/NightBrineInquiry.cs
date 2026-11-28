using UnityEngine;

namespace AfterHours
{
    internal enum BrineInquiryStep { Sealed, Key, Open, Fault, Card, Online, BoardSeated }

    internal static class BrineInquiry
    {
        internal static readonly Rect Room = Rect.MinMaxRect(175, -8.5f, 182, -1.5f);
        internal static readonly Vector3 Keyway = new(177.73f, 1.075f, -8.665f);
        internal static readonly Vector3 Door = new(177, 1.24f, -8.62f);
        internal static readonly Vector3 Key = new(194.55f, 1.47f, 7.66f);
        internal static readonly Vector3 Computer = new(179.5f, 1.08f, -2.39f);
        internal static readonly Vector3 Recorder = new(175.75f, 1.08f, -4.68f);
        internal static readonly Vector3 Display = new(179.40f, 1.94f, -2.43f);
        internal static readonly Vector3 LiveKey = new(179.15f, 1.01f, -2.63f), TapeKey = new(179.85f, 1.01f, -2.63f);
        internal static readonly Vector3 CrewPicture = new(181.14f, 1.71f, -1.663f);
        internal static bool CanCross(BrineRun run, Vector3 from, Vector3 to)
        {
            if (run.inquiry >= BrineInquiryStep.Open || Mathf.Min(from.y, to.y) > 2.4f ||
                Mathf.Max(from.x, to.x) < Door.x - 1.27f || Mathf.Min(from.x, to.x) > Door.x + 1.27f) return true;
            float a = from.z - Room.yMin, b = to.z - Room.yMin;
            if (Mathf.Min(a, b) > .31f || Mathf.Max(a, b) < -.31f) return true;
            float t = Mathf.Abs(b - a) < .0001f ? 0 : Mathf.Clamp01(-a / (b - a));
            return Mathf.Abs(Mathf.Lerp(from.x, to.x, t) - Door.x) > 1.27f;
        }

        internal const string LockNotice = "冷样封存。旧线交运号存根已移交堤口防疫监测哨。";
        internal const string DoorNote = "去水文站量水。钥匙挂正门黄板，晚班记得带回来。——许";
        internal const string DisplayTitle = "巡检回放   /   87·07·17";
        internal const string DisplayWarning = "样芯严禁接入南堤隔离闸";
        internal static (string action, string place)? NearbyLead(NightState state, Vector3 feet, Transform eyes)
        {
            var run = state.brine;
            if (state.detained || run.stage != BrineStage.Quiet) return null;
            bool LookingAt(Vector3 p, float range)
            {
                Vector3 delta = p - eyes.position;
                return delta.sqrMagnitude < range * range && Vector3.Dot(delta.normalized, eyes.forward) > .52f;
            }
            if (run.inquiry == BrineInquiryStep.Sealed && LookingAt(Key, 3.4f))
                return ("取下黄板上的值班匙", "水文站正门   /   防疫监测哨");
            if (!Room.Contains(new Vector2(feet.x, feet.z)) && !LookingAt(Door, 8.1f))
            {
                if (run.CanRecordMarks)
                    for (int i = 0; i < BrineRoute.Marks.Length; i++)
                        if ((run.rubbings & (1 << i)) == 0 && LookingAt(BrineRoute.Marks[i].Point, 4.1f))
                            return (BrineRoute.MarkAction, BrineRoute.Marks[i].Place);
                return null;
            }
            return run.inquiry switch
            {
                BrineInquiryStep.Sealed => ("看看门边的借匙牌", "堤口   /   防疫监测哨"),
                BrineInquiryStep.Key => ("打开监测哨", "手里的黄签钥匙"),
                BrineInquiryStep.Open => ("检查巡检终端", "巡检机   /   台面"),
                BrineInquiryStep.Fault => ("寻找备用回放板", "监测哨   /   旧设备架"),
                BrineInquiryStep.Card => ("插回回放板", "巡检机   /   蓝漆卡槽"),
                BrineInquiryStep.BoardSeated => ("播放巡堤 B 带", "录像机   /   放像键"),
                _ when run.rubbings == 15 => ("核对保管间的门锁", "照相馆东侧   /   冷样保管间"),
                _ => ("记录墙上的交运号", "背包   /   巡检机抄页")
            };
        }

        internal static string Transcript(BrineRun run)
        {
            string page = DisplayTitle + "\n「以后来取样的，沿堤找这四面墙。交运号都在，漆褪了就拿纸拓。」";
            for (int i = 0; i < BrineRoute.Marks.Length; i++)
                page += "\n" + BrineRoute.Marks[i].Place + "   " + ((run.rubbings & (1 << i)) == 0 ? "待勘" : BrineRoute.FieldRecord(i, run.wheel));
            return page + "\n\n收存处：照相馆以东，冷样保管间。\n" + DisplayWarning + "。合闸后，桥上不再放行。";
        }
    }

    internal sealed partial class NightGame
    {
        void BuildBrineInquiryTargets()
        {
            bool At(BrineInquiryStep step) => !State.detained && State.brine.stage == BrineStage.Quiet && State.brine.inquiry == step;
            void Advance(BrineInquiryStep next, Vector3 source, string sound, string line)
            {
                State.brine.inquiry = next;
                Emit(source, .43f, sound);
                world.Refresh();
                SaveProgress();
                if (!string.IsNullOrEmpty(line)) Notify(line, 4);
            }
            Target(BrineInquiry.Door, "翻看借匙牌", .18f, () => Notify(BrineInquiry.DoorNote, 8),
                () => At(BrineInquiryStep.Sealed), motion: NightHandAction.Read);
            Target(BrineInquiry.Key, "摘下监测哨铜匙", .38f, () =>
                Advance(BrineInquiryStep.Key, BrineInquiry.Key, "pickup", "黄签背面刻着「堤口」。"),
                () => At(BrineInquiryStep.Sealed), motion: NightHandAction.Take, item: NightItemId.MonitorKey);
            Target(BrineInquiry.Keyway, "拧开监测哨门锁", .65f, () =>
                Advance(BrineInquiryStep.Open, BrineInquiry.Door, "tool", null),
                () => At(BrineInquiryStep.Key), motion: NightHandAction.Unlock, item: NightItemId.MonitorKey);
            Target(BrineInquiry.Computer, "掀开终端检修盖", .50f, () =>
                Advance(BrineInquiryStep.Fault, BrineInquiry.Computer, "tool", "盖里贴着便条：「西墙那台还能拆件。——许」"),
                () => At(BrineInquiryStep.Open), motion: NightHandAction.Push);
            Target(BrineInquiry.Recorder, "抽出备用回放板", .65f, () =>
                Advance(BrineInquiryStep.Card, BrineInquiry.Recorder, "tool", null),
                () => At(BrineInquiryStep.Fault), motion: NightHandAction.Take, item: NightItemId.PlaybackCard);
            Target(BrineInquiry.Computer, "推入回放板", .66f, () =>
                Advance(BrineInquiryStep.BoardSeated, BrineInquiry.Computer, "tool", null),
                () => At(BrineInquiryStep.Card), motion: NightHandAction.Insert, item: NightItemId.PlaybackCard);
            Target(BrineInquiry.LiveKey, "接通现场镜头", .16f, () =>
            {
                Emit(BrineInquiry.LiveKey, .23f, "switch");
                world.TestMonitorLine();
            }, () => At(BrineInquiryStep.BoardSeated), motion: NightHandAction.Touch);
            Target(BrineInquiry.TapeKey, "按下放像键", .18f, () =>
            {
                Advance(BrineInquiryStep.Online, BrineInquiry.TapeKey, "switch", null);
                world.StartMonitorTape();
            }, () => At(BrineInquiryStep.BoardSeated), motion: NightHandAction.Touch);
            Target(BrineInquiry.CrewPicture, "翻看交班照", .25f, () =>
            {
                soundscape.Play(BrineInquiry.CrewPicture, "paper", .50f);
                world.FlipMonitorPhoto();
            }, () => !State.detained && State.brine.stage==BrineStage.Quiet && State.brine.inquiry>=BrineInquiryStep.Open, motion: NightHandAction.Read);
            Target(BrineInquiry.Display, "翻到下一段巡检带", .18f, () =>
            {
                soundscape.Play(BrineInquiry.Computer, "torch-click", .43f);
                world.NextMonitorShot();
            }, () => At(BrineInquiryStep.Online), 3.4f, motion: NightHandAction.Touch);
        }
    }
}
