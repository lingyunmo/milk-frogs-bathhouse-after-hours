using System;
using UnityEngine;

namespace AfterHours
{
    internal sealed partial class NightGame
    {
        void BuildObjectives()
        {
            BuildBrineTargets();
            Vector3 torchBench = new(-2,4.12f,21);
            Target(torchBench,"拿起手电",0,()=>
            {
                State.torch=true;
                State.charge=NightState.FullTorchCharge;
                Player.SetTorch(true);
                world.Refresh();
                PickupFeedback(torchBench, $"手电筒 · {TorchKey} 开关", art: "torch");
                SaveProgress();
            },()=>!State.torch, motion: NightHandAction.Take, item: NightItemId.Torch);

            Supply(LostPhotoId, LostPhotoPosition + Vector3.up * .025f, "取前台招领照", "招领照 · 小布鞋", sound: "paper", item: NightItemId.LostPair);
            Supply(FaultNoteId, new(9,1.00f,3.74f), "读夜班故障单", "故障单 · B 查看", sound: "paper", item: NightItemId.Receipt);
            Supply("motor", new(-14,-2.30f,4.46f), "取发电机启动件", "发电机启动件", () => State.motorPart = true, item: NightItemId.Starter);
            Supply("seal", new(8,4.72f,4.20f), "取回水接头密封圈", "回水密封圈", () => State.seal = true, item: NightItemId.Seal);
            Cell("cell-reception", new(10,1.015f,3.71f), "前台");
            Cell("cell-storage", new(-2,-2.53f,4.67f), "备品库");
            Cell("cell-staff", new(-9,8.15f,18), "值班室");
            Cell("cell-parking", new(49,.17f,4.8f), "停车棚");
            foreach (var supply in NightMainRing.Batteries)
                Cell(supply.Id, supply.Target, supply.Place);
            foreach (var supply in NightWorld.StreetSupplies)
                Cell(supply.Id, supply.Position, supply.Location);
            foreach (var supply in NightWorld.StreetRoomSupplies)
                Cell(supply.Id, supply.Position, supply.Location);
            BuildDispatchObjectives();
            BuildStreetRelayObjectives();
            BuildNightEventObjectives();
            BuildAnnexObjectives();
            Supply("stones", new(24,.13f,-10), "捡三颗石子", "石子 × 3", () => State.stones += 3, item: NightItemId.Stone);

            Vector3 motor=new(-10,-2.57f,18.92f);
            Target(motor,"安装启动件",3.2f,()=>Repair(motor,.48f,()=>{State.motorStage++;State.motorPart=false;}),()=>State.motorStage==0&&State.motorPart, motion: NightHandAction.Insert, item: NightItemId.Starter);
            Target(motor,"对准飞轮刻线",0,()=>OpenFlywheel(motor,()=>Repair(motor,.30f,()=>State.motorStage++)),()=>State.motorStage==1, motion: NightHandAction.Turn);
            Target(motor,"点动发电机",4.6f,()=>Repair(motor,1.25f,()=>State.motorStage++,"switch"),()=>State.motorStage==2, motion: NightHandAction.Repair);
            Vector3 breaker=new(8,-2.45f,3.38f);
            Target(breaker,"给前台和弱电间送电",2.2f,()=>Repair(breaker,.70f,()=>
            {
                State.power=true;
                world.StartPowerRestoration();
            },"switch"),()=>State.motorStage==3&&!State.power, motion: NightHandAction.Turn);

            Vector3 sink=new(1,4.36f,2.46f);
            Target(sink,"关掉水槽进水阀",2.5f,()=>Repair(sink,.44f,()=>State.sinkStage++),()=>CanService(FieldOrder.Drain)&&State.sinkStage==0, motion: NightHandAction.Turn);
            Target(sink,"换密封圈，拧紧回水接头",4.5f,()=>Repair(sink,.65f,()=>{State.sinkStage++;State.seal=false;}),()=>CanService(FieldOrder.Drain)&&State.sinkStage==1&&State.seal, motion: NightHandAction.Insert, item: NightItemId.Seal);
            Vector3 pump=new(1,-2.54f,20.08f);
            Target(pump,"排空后场积水",3,()=>Repair(pump,1.0f,()=>State.pump=true,"switch"),()=>CanService(FieldOrder.Drain)&&State.power&&State.sinkStage==2&&!State.pump, motion: NightHandAction.Turn);

            Vector3 network=new(12,8.38f,19.47f);
            Target(network,"检查标签，接好浴场上行线",0,()=>OpenRepair(RepairActivity.Wire, "弱电间接线",network,
                new[]{"前台","外线","监控"},new[]{"粗线套着防雨胶皮，穿墙通向街上的电杆。","细线顺着楼板往下走。轻轻一牵，楼下登记台的电话响了半声。"},
                new[]{1,0},()=>Repair(network,.36f,()=>State.networkStage=1)),()=>CanService(FieldOrder.Radio)&&State.networkStage==0, motion: NightHandAction.Insert);
            Target(network,"打开路由器，确认链路灯",3.6f,()=>Repair(network,.42f,()=>State.uplink=true,"signal"),()=>CanService(FieldOrder.Radio)&&State.power&&State.networkStage==1&&!State.uplink, motion: NightHandAction.Touch);
            Vector3 terminal=new(9,1.12f,3.94f);
            Target(terminal,"检查终端线路",0,()=>Notify("拨号声到了副楼就断了。",6),
                ()=>CanService(FieldOrder.Radio)&&State.power&&State.uplink&&!State.annexRelay&&!State.circuit.Has(CallPath.FrontDesk), motion: NightHandAction.Read);
            Target(terminal,"发送街名与站牌编号",3.1f,()=>Repair(terminal,.73f,()=>
            {
                State.circuit.LogCall(CallPath.FrontDesk);
                State.contacted=true;
                Notify("听筒里传来人声：「街尾那块反光板，翻起来我才看得见你。」",7);
            },"signal"),()=>CanService(FieldOrder.Radio)&&State.power&&State.uplink&&State.annexRelay&&!State.circuit.Has(CallPath.FrontDesk), motion: NightHandAction.Radio);
            Target(terminal,"请求一次补给",1.7f,()=>
            {
                State.dropTime=NightEvents.DropDescentTime;
                State.rearDrop=State.pump;
                Emit(NightWorld.DropPoint(State)+Vector3.up*6,.92f,"drone");
                Notify(State.rearDrop?"投递点 · 后场货门":"投递点 · 东侧停车棚",6);
                SaveProgress();
            },()=>State.contacted&&State.dropTime<0,1.9f, motion: NightHandAction.Radio);

            foreach(bool rear in new[]{false,true})
            {
                var point=NightWorld.DropPoint(new NightState{rearDrop=rear});
                Target(point,"打开补给箱",1.2f,()=>
                {
                    State.dropTaken=true;
                    State.cells+=2;
                    State.stones+=2;
                    world.Refresh();
                    PickupFeedback(point, "电池 × 2　石子 × 2", art: "cell");
                    SaveProgress();
                },()=>State.dropTime==0&&!State.dropTaken&&State.rearDrop==rear, motion: NightHandAction.Push);
            }

            Vector3 pole=NightDispatch.StopSign;
            Target(pole,"阅读站牌背面的应急说明",0,()=>Notify("站牌背面的小字：「夜班车凭反光接应板停车。未收到值守回话，请勿翻板。」",7),()=>!State.contacted,2.3f, motion: NightHandAction.Read);
            Target(pole,"校正接应板朝向",0,()=>OpenRepair(RepairActivity.Board, "旧站牌 · 接应方向",pole,
                new[]{"面向水塔","面向浴场","面向下游"},new[]{"底座松了。八七年合影里，反光板正对什么？"},
                new[]{0},()=>Repair(pole,.44f,()=>State.story.boardAligned=true)),
                ()=>State.RoadSurveyComplete && !State.story.boardAligned && !State.detained,2.3f, motion: NightHandAction.Turn);
            Target(pole,"听接应频道",0,()=>Notify("「水尺和旧接应板都认准了再叫我。有两处都叫石桥，夜里我可分不清。」"),()=>State.contacted&&!State.beacon&&!State.RoadSurveyComplete,2.3f, motion: NightHandAction.Radio);
            Target(pole,"翻起反光接应板",1.25f,()=>Repair(pole,.95f,()=>
            {
                State.circuit.mainSignal=true;
                if (State.beacon) { Notify("司机回了两下灯。车还在。"); return; }
                State.beacon=true;
                State.rescueTime=NightEvents.BusArrivalTime;
                Notify("街的另一头，有人回了两下远光。",6);
            },"tool"),()=>!State.detained&&State.contacted&&State.RescueAccess&&(!State.beacon || !State.circuit.mainSignal),2.3f, motion: NightHandAction.Push);
            Target(NightDispatch.BusDoor,"登上救援车",1.15f,()=>
            {
                State.escaped=true;
                SaveProgress();
                SetScreen(NightScreen.Escaped);
            },()=>State.CanBoard,2.3f, motion: NightHandAction.Push);

            Vault("翻出弱电间北窗",new Vector3(10,8.46f,23.9f),new Vector3(10,5.47f,25.3f),.68f);
            Vault("踩到二楼露台",new Vector3(10,6.08f,25.5f),new Vector3(10,3.67f,26.5f),.51f);
            Vault("翻出沙发厅西窗",new Vector3(-19.9f,4.82f,5),new Vector3(-21.21f,1.87f,5),.23f);
            Vault("沿雨棚下到西通道",new Vector3(-21.7f,2.55f,5),new Vector3(-23,0.07f,5),.39f);
            Vault("翻过折叠间北窗",new Vector3(-11.5f,4.82f,23.9f),new Vector3(-11.5f,1.87f,25.2f),.70f);
            Vault("下到卸货区",new Vector3(-11.5f,2.64f,26.35f),new Vector3(-11.5f,.07f,27.6f),.54f);
            Vault("翻出淋浴间东窗",new Vector3(15.91f,1.34f,19),new Vector3(16.90f,.07f,19),.43f, () => Player.Feet.x < 16);
            Vault("翻进淋浴间",new Vector3(16.09f,1.34f,19),new Vector3(15.01f,.07f,19),.29f, () => Player.Feet.x >= 16);
        }

        void OpenFlywheel(Vector3 at, Action onAligned) => OpenRepair(RepairActivity.Flywheel, "飞轮校准", at,
            new[]{"Ⅰ","Ⅱ","Ⅲ"}, new[]{
                "盘缘的刻线从小到大。起动时指针应贴住一道油痕，两旁各留一格。",
                "第一齿扣住了。弹簧把指针往小号端推了一格。",
                "只剩最后一道齿还没咬上。前两道刻线的油泥都蹭掉了。"
            }, new[]{1,0,2}, onAligned);

        void Vault(string label, Vector3 from, Vector3 to, float sound, Func<bool> available = null)
        {
            Target(from,label,0,()=>
            {
                if (Player.Vault(to)) LandingNoise = sound;
                else Notify("落脚处被挡住了。");
            }, () => !State.detained && (available == null || available()), 1.48f, motion: NightHandAction.Push);
        }

        void Repair(Vector3 point,float noise,Action advance,string sound="tool")
        {
            advance();
            world.Refresh();
            Emit(point,noise,sound);
            SaveProgress();
        }

        void Cell(string id, Vector3 position, string location) =>
            Supply(id, position, "取电池 · " + location, "备用电池 × 1", () => State.cells++, item: NightItemId.Battery);

        void Supply(string id, Vector3 position, string label, string feedback, Action collect = null, string sound = "pickup", NightItemId? item = null)
        {
            Target(position, label, 0, () =>
            {
                State.collected.Add(id);
                collect?.Invoke();
                world.Refresh();
                PickupFeedback(position, feedback, sound, SupplyArt(id));
                SaveProgress();
            }, () => !State.collected.Contains(id), motion: NightHandAction.Take, item: item);
        }

        void PickupFeedback(Vector3 position, string feedback, string sound = "pickup", string art = "")
        {
            soundscape.Play(position, sound, .58f);
            if (string.IsNullOrEmpty(art)) Notify(feedback, 2.75f);
            else LastPickup = (art, feedback, LastPickup.Serial + 1);
        }

        static string SupplyArt(string id) => id switch
        {
            LostPhotoId => "LostPair",
            FaultNoteId or AnnexDiagramId => "receipt",
            "motor" or NightStreetRelay.FuseId => "starter",
            "seal" => "seal",
            "stones" => "stone",
            _ => id.StartsWith("cell", StringComparison.Ordinal) ? "cell" : ""
        };
    }
}
