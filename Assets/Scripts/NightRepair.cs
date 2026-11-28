using System;
using UnityEngine;

namespace AfterHours
{
    internal sealed partial class NightGame
    {
        internal enum RepairActivity { Flywheel, Wire, RelayWiring, Tuner, Board, Ledger, LightTable, Ticket, Call, Wheels, IsolationGate }

        internal sealed class RepairPanel
        {
            internal string title;
            internal string[] options, prompts;
            internal int[] answer, wholeCode;
            internal int row, selected;
            internal Vector3 source;
            internal Action Complete;
            internal RepairActivity activity;

            (string heading, string confirm, string exit, string retry) Labels => activity switch
            {
                RepairActivity.Flywheel => ("机修", "对准", "松手", "齿没咬上。再看盘缘的磨痕。"),
                RepairActivity.Wire => ("接线", "接入", "松手", "线路没通。沿着线缆看它接向哪里。"),
                RepairActivity.RelayWiring => ("接线", "接入", "松手", "指针没动。留档室的接线图上标着三个端子。"),
                RepairActivity.Tuner => ("调频", "调定", "松手", "耳机里只有沙声。机旁的搪瓷牌上留着夜班频道。"),
                RepairActivity.Board => ("接应", "转动", "松手", "司机：「我这头看不见。再看看老照片。」"),
                RepairActivity.Ledger => ("对账", "记下", "合上", "笔先搁一搁。收洗联上还夹着一笔零收。"),
                RepairActivity.LightTable => ("验票", "对孔", "放下", "光没透过来。留意铜牌上写的是纸的哪一面。"),
                RepairActivity.Ticket => ("验票", "叠合", "放下", "两张纸没合拢。你手里的半张还留着打孔的毛边。"),
                RepairActivity.Call => ("通话", selected == 0 ? "听下去" : "回话", "挂断",
                    row == 2 ? "她还在等你回话。" : "话筒那头的人还在说。"),
                RepairActivity.Wheels => ("门锁", "定轮", "松手", ""),
                RepairActivity.IsolationGate => ("紧急隔离", "确认", "退开", ""),
                _ => throw new ArgumentOutOfRangeException()
            };
            internal string Heading => Labels.heading;
            internal string ExitLabel => Labels.exit;
            internal bool ShowStep => answer.Length > 1 && activity != RepairActivity.Call;
            internal string ConfirmLabel => Labels.confirm;
            internal string RetryLine => Labels.retry;
        }
        RepairPanel panel;

        void OpenRepair(RepairActivity activity, string title, Vector3 source, string[] options, string[] prompts, int[] answer, Action complete)
        {
            panel=new RepairPanel{activity=activity,title=title,source=source,options=options,prompts=prompts,answer=answer,Complete=complete};
        }

        void ReadRepairInput()
        {
            if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))
                panel.selected=(panel.selected+panel.options.Length-1)%panel.options.Length;
            if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D))
                panel.selected=(panel.selected+1)%panel.options.Length;
            if (Input.GetKeyDown(InteractKey) || Input.GetKeyDown(KeyCode.Space)) ConfirmRepair();
        }

        void ConfirmRepair()
        {
            if(panel.activity==RepairActivity.IsolationGate && panel.selected==0) { panel=null; Notify("封条还在。你把匣盖合上了。"); return; }
            if (panel.activity != RepairActivity.IsolationGate)
            {
                var gesture = panel.activity switch
                {
                    RepairActivity.Ledger => NightHandAction.Sign,
                    RepairActivity.Call => NightHandAction.Radio,
                    RepairActivity.LightTable or RepairActivity.Ticket => NightHandAction.Place,
                    RepairActivity.Wire or RepairActivity.RelayWiring => NightHandAction.Insert,
                    _ => NightHandAction.Turn
                };
                NightItemId? item = panel.activity is RepairActivity.LightTable or RepairActivity.Ticket ? NightItemId.Stub : null;
                Player.PlayHandBeat(gesture, panel.source, item);
            }
            if (panel.wholeCode != null)
            {
                panel.wholeCode[panel.row]=panel.selected;
                if (panel.row+1 == panel.answer.Length && !System.Linq.Enumerable.SequenceEqual(panel.wholeCode,panel.answer))
                {
                    panel.row=panel.selected=0; Emit(panel.source,.8f,"signal"); Notify("锁舌弹回。四只字轮一起归零。"); return;
                }
            }
            else if(panel.selected!=panel.answer[panel.row])
            {
                Emit(panel.source,.58f,"tool");
                Notify(panel.RetryLine);
                return;
            }
            if(++panel.row<panel.answer.Length)
            {
                Emit(panel.source,.34f,"tool");
                return;
            }
            var complete=panel.Complete;
            panel=null;
            complete();
        }

    }
}
