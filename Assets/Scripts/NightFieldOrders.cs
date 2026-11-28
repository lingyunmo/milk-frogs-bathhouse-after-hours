namespace AfterHours
{
    internal enum FieldOrder { Lights, Drain, Barrier, Radio, Survey, Archive, Ledger }

    // One source of directions for the field HUD, map docket and pause screen.
    internal static class NightFieldOrders
    {
        internal static readonly FieldOrder[] List = { FieldOrder.Lights, FieldOrder.Drain, FieldOrder.Barrier, FieldOrder.Radio, FieldOrder.Survey, FieldOrder.Archive, FieldOrder.Ledger };

        internal static string Name(FieldOrder order) => order switch
        {
            FieldOrder.Ledger => "「七月收洗账」",
            FieldOrder.Survey => "「水线为证」",
            FieldOrder.Archive => "「底片上的人」",
            FieldOrder.Lights => "「街灯次第亮」",
            FieldOrder.Drain => "「积水退去」",
            FieldOrder.Barrier => "「放车过桥」",
            _ => "「听见回话」"
        };

        internal static string Terms(FieldOrder order) => order switch
        {
            FieldOrder.Drain => "封住三路漏水，或修好水槽后开地下泵。任选一路就能排水。",
            FieldOrder.Radio => "前台、街外转接机、维修站天线，任一处收到司机回话即可。",
            FieldOrder.Lights or FieldOrder.Barrier => "街灯和桥杆，先修好一项就能开交接柜。要让车进街，两项都得修好。",
            FieldOrder.Survey => "船上测深和岸上洪痕都要留档，先查哪边都行。",
            FieldOrder.Archive => "三处旧址各留一张底片，次序不限。拼成一张合影才算交件。",
            FieldOrder.Ledger => "值班室和洗衣店各留了一联。两边的数要能对上。",
            _ => throw new System.ArgumentOutOfRangeException(nameof(order))
        };

        internal static bool Done(FieldOrder order, NightState state) => order switch
        {
            FieldOrder.Ledger => state.story.ledger,
            FieldOrder.Survey => state.survey.ReportReady,
            FieldOrder.Archive => state.survey.archive,
            FieldOrder.Lights => state.dispatch.AllRunning,
            FieldOrder.Drain => state.Drained,
            FieldOrder.Barrier => state.dispatch.teeth >= NightDispatch.Teeth,
            _ => state.contacted
        };

        internal static FieldOrder Tracking(NightState state) => state.dispatch.tracked;

        internal static (string action, string place) Direction(FieldOrder order, NightState state)
        {
            var job = state.dispatch;
            switch (order)
            {
                case FieldOrder.Ledger: return state.story.receipt
                    ? ("把收洗数填回缺页", "主楼三层 · 值班室")
                    : ("查找洗衣店的实收联", "后巷洗衣店 · 收付台");
                case FieldOrder.Survey: return RiverSurvey.Lead(state);
                case FieldOrder.Archive:
                    if (!state.survey.camera) return RiverSurvey.Lead(state);
                    for (int i=3;i<6;i++)
                        if (!RiverSurvey.Recorded(state,i)) return ("按铜钉的位置复拍旧址", RiverSurvey.Plates[i].Name + "　·　V 取景");
                    if (!state.survey.spliced) return ("拼好玻璃底片", "守闸宿舍 · 看片灯台");
                    return ("印出夜班合影", "旧照相馆 · 印相台");
                case FieldOrder.Lights:
                    return ("启动街区的四台机组", "街区四角 · M 查看机位");
                case FieldOrder.Drain:
                    return state.power && state.sinkStage == 2
                        ? ("回水阀还有漏点，地下泵也能用了", "地下设备层、一楼浴区、副楼二层各有一路回水")
                        : ("回水管有漏点，水槽也待修", "回水阀分三路；地下泵要先送电、修好二楼水槽");
                case FieldOrder.Barrier:
                    if (job.delivered) return ("摇绞盘，抬起路障", "石桥路 · 站牌前的桥杆");
                    if (job.carrying) return ("把配重挂上绞盘", "沿石桥路往东 · 站牌前的桥杆");
                    return job.loadFeet == NightDispatch.LoadDepot ? ("取绞盘配重", "街边泵房") : ("取回放下的配重", "M 查看落点");
                default:
                    if (!state.power)
                    {
                        if (state.motorStage == 0 && !state.motorPart) return ("取发电机启动件", "地下室 · 检修工坊");
                        if (state.motorStage == 3) return ("合上配电开关", "地下室 · 配电间");
                        string action = state.motorStage == 0 ? "装上启动件" : state.motorStage == 1 ? "校准飞轮" : "启动发电机";
                        return (action, "地下室 · 发电机房");
                    }
                    return ("找一条能通话的线路", "前台和街外转接机共用外线旁路，维修站有独立天线");
            }
        }

        // The radio strip reports the job's condition. Opening the map docket is a deliberate request for detail.
        static (string action, string place) Overview(FieldOrder order, NightState state) => order switch
        {
            FieldOrder.Drain => ("把街沟的水位降下来", state.power && state.sinkStage == 2
                ? "任选一路 · 关回水阀，或开地下泵" : "任选一路 · 查漏止水，或修槽开泵"),
            FieldOrder.Radio => ("等一声司机的回话", "任选一路 · 前台、转接机或天线"),
            FieldOrder.Lights => ("四角街灯都要亮", "四台机组 · 顺序不限"),
            FieldOrder.Barrier => (state.dispatch.carrying ? "把配重送到桥杆" : "给夜班车让出桥面", "石桥路 · 桥杆绞盘"),
            FieldOrder.Ledger => ("核对七月十七日的两联收洗账", "值班簿　／　洗衣店收洗联"),
            FieldOrder.Survey => ("给司机留一份水情记录", "三段测深和三处洪痕 · 两样都要"),
            FieldOrder.Archive => ("认出合影里的老站牌", "旧址底片　／　看片灯台"),
            _ => throw new System.ArgumentOutOfRangeException(nameof(order))
        };

        internal static (string name, UnityEngine.Vector3 at)? StreetWaypoint(NightState s)
        {
            if (s.detained || s.ended || s.escaped || s.brine.Committed || s.circuit.room is >= 1 and <= 5) return null;
            var job = s.dispatch;
            if (job.orderHeld && job.tracked == FieldOrder.Barrier && job.carrying && !job.delivered)
                return ("桥杆绞盘", NightDispatch.Winch);
            return null;
        }

        internal static (string action, string place) Current(NightState state)
        {
            if (state.brine.arming) return state.brine.eastSupply ? ("旧线反送电", "东堤 · 看向西侧旧厂房") : ("恢复东闸应急供电", "顺着琥珀灯，到东侧的转接箱");
            if (state.brine.Live) return BrineRoute.Lead(state.brine);
            if (state.detained) return ("拨开门上的卡簧锁", "地下室 · 门边的橙灯");
            if (state.circuit.room is >= 1 and <= 5) return ReturnCircuit.Lead(state);
            if (state.dispatch.orderHeld) return Overview(Tracking(state), state);
            if (state.CanBoard) return ("车到了。要现在走吗？", "街尾可上车，宿舍和东堤还可以再看看。");
            if (state.beacon) return ("街口亮了两下车灯", "石桥路");
            if (state.RescueAccess && state.contacted)
                return ("接应信号，两处任选一处", "站牌的反光板　／　街边备用灯");
            return NightShiftTrail.Next(state);
        }
    }
}
