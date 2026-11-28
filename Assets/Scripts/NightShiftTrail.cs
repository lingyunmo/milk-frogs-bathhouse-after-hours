using System;
using UnityEngine;

namespace AfterHours
{
    internal enum WitnessChoice { Undecided, Broadcast, Seal }

    [Serializable]
    internal sealed class ShiftEvidence
    {
        public bool exchanged, receipt, ledger, boardAligned;
        public WitnessChoice choice;
    }

    internal static class NightShiftTrail
    {
        internal static readonly Vector3 Cabinet = new(194, .94f, 23);
        internal static Vector3 ReturnKeyway => Cabinet + new Vector3(-.25f, .052f, -.18f);
        internal static Vector3 StaffKey => Cabinet + new Vector3(.21f, .008f, -.17f);
        internal static readonly Vector3 UplinkKey = new(-9.30f, 8.10f, 18.03f);
        internal static readonly Vector3 Laundry = new(33.95f, 1.04f, 38.64f);
        internal static readonly Vector3 StaffDesk = new(-8.46f, 8.12f, 18);
        internal static readonly Vector3 VoiceDesk = new(12.57f, 8.37f, 19.47f);
        internal static readonly Vector3 SealDesk = new(294.85f, .86f, -5.53f);
        internal static readonly (FieldOrder Order, Vector3 At)[] Stations =
        {
            (FieldOrder.Drain, new(8.66f, 5.042f, 4.10f)),
            (FieldOrder.Lights, NightDispatch.Receiver),
            (FieldOrder.Barrier, NightDispatch.LoadDepot + new Vector3(.74f, .90f, 0)),
            (FieldOrder.Ledger, StaffDesk),
            (FieldOrder.Radio, new(7.8f, 8.23f, 22)),
            (FieldOrder.Survey, new(195.16f, .88f, 19.8f)),
            (FieldOrder.Archive, new(254.87f, .91f, 18.8f))
        };
        internal static readonly NightInventoryItem[] Papers =
        {
            new(NightItemId.WashSlip, "收洗联 · 七月十七", "证物",
                "安置点送洗　大浴巾十二条。\n另收小巾一条，右角有结。别拆，人家凭这个来认。\n\n合计那格洇开了。经手人一栏，只剩半枚湿指印。", status:"后巷洗衣店"),
            new(NightItemId.Founding, "浴票第一号", "记录",
                "一九八九年，开张头一天。\n十二家凑的钱，只够把避水的旧洗衣棚翻一遍。\n\n头池热水别卖票。谁当年在棚里捱过一宿，今天都回来洗。", status:"街边洗衣店"),
            new(NightItemId.Names, "借衣簿 · 末页", "证物",
                "借出　庙会黄布头一只，黑手套一双。哄刚上岸的孩子用。\n领用人　袁素琴（临工）　归还　＿＿\n\n别拿床位簿找她，临工不占床。电台来问，照上头的名字念。底片原件归早班保管。", status:"守闸宿舍"),
            new(NightItemId.Tape, "关门试音记录", "证物",
                "白班试水，喇叭没响。闭店拉闸，管子震了一下，喇叭笑了三声。线我亲手剪了。　许\n\n隔晚补记：门外那小孩问我，昨天是谁在里面逗他。",status:"东堤闸井房")
        };

        internal static bool DoorUsed(NightState s, string key) =>
            s.collected.Contains(key) && s.collected.Contains(key + "-used");
        internal static bool CabinetOpen(NightState s) => DoorUsed(s, "key-linen") && s.Drained &&
            (s.dispatch.AllRunning || s.dispatch.teeth >= NightDispatch.Teeth);
        internal static bool KeyAvailable(NightState s, string id) => id switch
        {
            "key-staff" => s.story.exchanged,
            "key-uplink" => s.story.ledger,
            _ => true
        };
        internal static bool Offered(NightState s, FieldOrder order) => order switch
        {
            FieldOrder.Drain => DoorUsed(s,"key-linen"),
            FieldOrder.Lights or FieldOrder.Barrier => DoorUsed(s,"key-linen") && s.Drained,
            FieldOrder.Ledger => s.story.exchanged && DoorUsed(s,"key-staff"),
            FieldOrder.Radio => s.story.ledger && DoorUsed(s,"key-uplink"),
            FieldOrder.Survey => s.story.ledger && s.contacted && DoorUsed(s,"key-uplink"),
            FieldOrder.Archive => s.story.ledger && s.survey.ReportReady && s.contacted && DoorUsed(s,"key-uplink"),
            _ => false
        };
        internal static (string action, string place) Next(NightState s)
        {
            if (!DoorUsed(s,"key-linen"))
                return ("找找今晚留下的东西", "更衣室的长凳　／　库房门上的布条　／　前台招领处");
            if (!s.Drained)
                return ("水从哪儿漫上来的？", "毛巾库　／　二楼水槽　／　地下泵房");
            if (!CabinetOpen(s))
                return ("交接柜等一张抢修回执", "街灯、桥杆任选一项 · 前台和街边都有动静");
            if (!s.story.exchanged || !s.story.ledger)
                return ("谁接过这一班？", "东堤的钥匙柜　／　三楼值班室　／　后巷洗衣店");
            if (!s.contacted)
                return ("浴场外还有人值夜吗？", "弱电间　／　街外值守点　／　维修站");
            if (!s.survey.ReportReady)
                return ("司机认不准今晚的水位", "水文站的测艇　／　沿堤的洪痕　／　照相馆");
            if (!s.survey.archive)
                return ("哪块才是当年的站牌？", "旧照相馆　／　守闸宿舍　／　闸井房的值班记录");
            if (!s.dispatch.RoadReady)
                return ("车要过桥，灯和桥杆都得好", s.dispatch.AllRunning ? "街边泵房　／　桥头" : "前台的电台　／　街区四角");
            return ("老照片里的站牌还在吗？", "石桥路的站牌　／　照相馆　／　守闸宿舍");
        }

        internal static bool Has(NightState s, NightItemId id) => s.collected.Contains(id.ToString());
        internal static bool CanReadArchive(NightState s) => s.survey.archive && Offered(s,FieldOrder.Archive);
        internal static bool CanTestify(NightState s) => CanReadArchive(s) && s.story.choice == WitnessChoice.Undecided && Has(s,NightItemId.Names);
        internal static (string title, string caption) Ending(NightState s) => s.circuit.Solved ? (NightTickets.TrueTitle, ReturnCircuit.FinalCaption(s)) : s.story.choice switch
        {
            WitnessChoice.Broadcast => ("有人应名","车载电台念出了袁素琴。司机把车停了片刻。最后一排响起三下敲窗声，像有人终于答了到。"),
            WitnessChoice.Seal => ("请日班亲启","早班邮袋搁在副座。司机摸到那封硬硬的底片，没拆，只在交接栏里端正地签了自己的名字。"),
            _ when Has(s,NightItemId.Names) => ("未寄出的名字","你把借衣簿夹在车票里。窗外的招牌慢慢退远。那个名字一直留在你口袋里。"),
            _ => ("末班乘客","车票背面沾了一块水印。你数了两遍，照片上总比名单多一个人。司机已经关了广播。")
        };
    }

    internal sealed partial class NightGame
    {
        void BuildShiftTrail()
        {
            BuildReturnWingTargets();
            foreach (var station in NightShiftTrail.Stations)
            {
                var order = station.Order;
                var sheet = Target(station.At, "查看" + NightFieldOrders.Name(order), 0,
                    () => OpenOrderOffer(order, station.At), () => OrderAvailable(order), motion: NightHandAction.Read);
                sheet.Immediate = true;
                Target(station.At, "当前不可接取", 0, () => Notify("先办完手里的" + NightFieldOrders.Name(State.dispatch.tracked)),
                    () => !State.detained && State.dispatch.orderHeld && State.dispatch.tracked != order && !NightFieldOrders.Done(order, State));
            }

            Target(NightShiftTrail.ReturnKeyway, "插回毛巾库钥匙", .85f, () =>
            {
                State.story.exchanged = true;
                Emit(NightShiftTrail.Cabinet,.55f,"switch");
                world.Refresh();
                Notify("旧匙卡在锁芯里。旁边那把刻着「三楼早班」。");
                SaveProgress();
            }, () => !State.detained && NightShiftTrail.CabinetOpen(State) && !State.story.exchanged, motion: NightHandAction.Insert, item: NightItemId.LinenKey);
            Target(NightShiftTrail.StaffDesk,"核对交班簿",0,()=>OpenRepair(RepairActivity.Ledger, "收洗数 · 七月十七",NightShiftTrail.StaffDesk,
                new[]{"十二条","十三条","十四条"},new[]{"入册十二人。后巷的实收联上，当夜过秤几条？"},new[]{1},
                ()=>{ State.story.ledger=true; SaveProgress(); }),()=>WorkingOn(FieldOrder.Ledger) && State.story.receipt, motion: NightHandAction.Read);
            for (int i=0; i<NightShiftTrail.Papers.Length; i++)
            {
                int index=i;
                var paper=NightShiftTrail.Papers[i];
                Target(PaperPosition(i),"翻阅"+paper.Name,.28f,()=>
                {
                    State.collected.Add(paper.Id.ToString());
                    if(index==0) State.story.receipt=true;
                    soundscape.Play(PaperPosition(index),"paper",.45f);
                    Notify(paper.Name + "　·　B 翻阅", 2.5f);
                    world.Refresh();
                    SaveProgress();
                },()=>!State.detained && !NightShiftTrail.Has(State,paper.Id) && (index switch
                {
                    0 => WorkingOn(FieldOrder.Ledger),
                    1 => State.Drained,
                    2 or 3 => State.survey.ReportReady,
                    _ => false
                }), motion: NightHandAction.Read);
            }
            void Choice(Vector3 at,string label,WitnessChoice choice) => Target(at,label,1.5f,()=>
            {
                State.story.choice=choice;
                Emit(at,.7f,choice==WitnessChoice.Broadcast?"signal":"paper");
                Notify(choice==WitnessChoice.Broadcast ? "频道里，有人把她的名字又念了一遍。" : "封口的火漆凝住了。");
                SaveProgress();
            },()=>!State.detained && NightShiftTrail.CanTestify(State),
                motion: choice == WitnessChoice.Broadcast ? NightHandAction.Radio : NightHandAction.Place,
                item: choice == WitnessChoice.Seal ? NightItemId.Print : null);
            Choice(NightShiftTrail.VoiceDesk,"播出原名 · 袁素琴",WitnessChoice.Broadcast);
            Choice(NightShiftTrail.SealDesk,"封存原片 · 交给早班",WitnessChoice.Seal);
        }

        internal static Vector3 PaperPosition(int i) => i switch
        {
            0 => NightShiftTrail.Laundry, 1 => new(35.20f,.88f,38.64f),
            2 => new(284.55f,.97f,.80f), _ => new(315.32f,.89f,24.5f)
        };

        void FinishShiftOrder()
        {
            var s=State;
            var job=s.dispatch;
            if (!job.orderHeld || !NightFieldOrders.Done(job.tracked,s)) return;
            job.orderHeld=false;
            world.Refresh();
            string next = job.tracked switch
            {
                FieldOrder.Drain => "前台响了铃，泵房的交班灯也亮了。街灯和桥杆，先修好一项就能开交接柜。",
                FieldOrder.Barrier or FieldOrder.Lights when !s.story.exchanged => "水文站回话：「收到一张了，柜门开了。」",
                FieldOrder.Ledger => "纸页滑开，一把缠胶布的钥匙掉在桌上。",
                FieldOrder.Radio => "司机：「桥墩上有道黑水印。底下到底有多深，岸上可看不出来。」",
                FieldOrder.Survey => "司机：「水深够了。可堤上两块牌子都写着石桥，哪块才是老站？」",
                FieldOrder.Archive => "相片显出人影，纸角留着一行铅笔字。",
                _ => ""
            };
            Notify("办结"+NightFieldOrders.Name(job.tracked)+(next.Length == 0 ? "" : "　"+next),7);
        }
    }
    internal sealed partial class NightWorld
    {
        Transform shiftCabinetHinge;
        GameObject surrenderedKey;
        void DressShiftTrail()
        {
            var at = NightShiftTrail.Cabinet;
            var basePoint = new Vector3(at.x, 0, at.z);
            Box("钥匙交接柜底座",basePoint+Vector3.up*.45f,new(.98f,.90f,.55f),paintedIron);
            Box("交接柜钥匙托盘",at-Vector3.up*.025f,new(.99f,.065f,.59f),steel);
            Box("交接柜后板",at+new Vector3(0,.24f,.25f),new(.99f,.54f,.06f),paintedIron);
            foreach(int side in new[]{-1,1})
                Box("柜侧",at+new Vector3(side*.48f,.24f,0),new(.045f,.54f,.56f),paintedIron);
            Box("柜顶",at+Vector3.up*.50f,new(.99f,.045f,.57f),steel);
            shiftCabinetHinge = new GameObject("交接柜合页").transform;
            shiftCabinetHinge.SetParent(root,false);
            shiftCabinetHinge.position=at+new Vector3(-.48f,.245f,-.292f);
            Box("交接柜门",shiftCabinetHinge.position+Vector3.right*.476f,new(.95f,.51f,.037f),paintedIron,shiftCabinetHinge);
            Box("柜门铜拉手",shiftCabinetHinge.position+new Vector3(.83f,0,-.035f),new(.055f,.13f,.06f),brass,shiftCabinetHinge);
            var lockAt = NightShiftTrail.ReturnKeyway - Vector3.up * .025f;
            var barrel=Shape("还匙锁芯",PrimitiveType.Cylinder,lockAt,new(.12f,.025f,.12f),brass,Vector3.zero);
            barrel.GetComponent<Collider>().enabled=false;
            Box("锁芯匙槽",lockAt+Vector3.up*.026f,new(.037f,.003f,.009f),steel);
            surrenderedKey=MakeRoomKey("锁芯里的毛巾库原匙",lockAt+Vector3.up*.113f,Quaternion.Euler(0,12,-90));
            WallSign("交接　／　原匙归位",new(at.x,.72f,at.z-.285f),0,new(.72f,.17f),.073f);
            var paperMat=Material(new Color(.85f,.77f,.61f));
            paperMat.mainTexture=Resources.Load<Texture2D>("Interface/PreviewMeshes/FaultPaper");
            foreach(var station in NightShiftTrail.Stations)
            {
                if(station.Order==FieldOrder.Lights) continue;
                if(station.Order==FieldOrder.Barrier)
                    Box("绞盘交接箱",station.At-Vector3.up*.47f,new(.67f,.89f,.52f),paintedIron);
                Folio(station.At, NightFieldOrders.Name(station.Order),paperMat);
            }
            for(int i=0;i<NightShiftTrail.Papers.Length;i++)
            {
                var paper=NightShiftTrail.Papers[i];
                var note=Folio(NightGame.PaperPosition(i),paper.Name,paperMat);
                pickups.Add((paper.Id.ToString(),note));
            }
        }

        GameObject Folio(Vector3 top,string title,Material paper)
        {
            var cover=Box(title,top-Vector3.up*.022f,new(.34f,.04f,.245f),wood);
            var sheet=Box("夹页",top+Vector3.up*.003f,new(.317f,.008f,.225f),paper);
            sheet.transform.SetParent(cover.transform,true);
            sheet.GetComponent<Collider>().enabled=false;
            cover.GetComponent<Collider>().enabled=false;
            return cover;
        }

        void RefreshShiftCabinet(NightState s)
        {
            if(surrenderedKey) surrenderedKey.SetActive(s.story.exchanged);
            if(shiftCabinetHinge) shiftCabinetHinge.localRotation=Quaternion.Euler(0,NightShiftTrail.CabinetOpen(s)?102:0,0);
        }
    }
}
