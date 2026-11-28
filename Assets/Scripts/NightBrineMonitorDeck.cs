using System.Collections.Generic;
using UnityEngine;

namespace AfterHours
{
    internal sealed class NightBrineMonitorDeck : MonoBehaviour
    {
        NightGame game;
        Transform lid, spare, cartridge;
        Vector3 spareHome, cartridgeHome;
        BrineInquiryStep stage;
        Transform picture;
        Vector3 pictureHome;
        bool readingBack;
        float turn;
        readonly List<Object> owned=new();

        internal T Own<T>(T asset) where T:Object { owned.Add(asset); return asset; }

        internal void Mount(NightGame session,Transform lidHinge,Transform donor,Transform board)
        {
            game=session; lid=lidHinge; spare=donor; cartridge=board;
            spareHome=spare.position; cartridgeHome=board.position;
        }

        internal void ClipPhoto(Transform clip)
        {
            picture=clip; pictureHome=clip.position;
        }

        internal void FlipPhoto() => readingBack=!readingBack;

        internal void Restore(BrineInquiryStep step)
        {
            if(step==BrineInquiryStep.Sealed && picture)
            {
                readingBack=false; turn=0; picture.SetPositionAndRotation(pictureHome,Quaternion.identity);
            }
            stage=step; Pose(0,0);
        }

        void LateUpdate()
        {
            if(!lid || !game.Player || game.ScreenState!=NightScreen.Play) return;
            if((game.Player.Feet-BrineInquiry.Computer).sqrMagnitude>70) return;
            float desired=readingBack?1:0;
            if(picture && turn!=desired)
            {
                turn=Mathf.MoveTowards(turn,desired,Time.deltaTime*2.4f);
                float eased=Mathf.SmoothStep(0,1,turn);
                picture.SetPositionAndRotation(pictureHome+Vector3.back*(.38f*Mathf.Sin(Mathf.PI*eased)+.018f*eased),Quaternion.Euler(0,180*eased,0));
            }
            float progress=game.Hold;
            var focus=game.Focus;
            Pose(focus!=null && focus.Position==BrineInquiry.Computer ? progress:0,
                 focus!=null && focus.Position==BrineInquiry.Recorder ? progress:0);
        }

        void Pose(float computer,float recorder)
        {
            float c=Mathf.SmoothStep(0,1,computer);
            bool seated=stage==BrineInquiryStep.BoardSeated || stage==BrineInquiryStep.Online;
            float opening=seated ? 0 : stage==BrineInquiryStep.Fault ? 1 :
                stage==BrineInquiryStep.Card ? 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.73f,1,c)) :
                stage==BrineInquiryStep.Open ? c : 0;
            lid.localRotation=Quaternion.Euler(76*opening,0,0);
            bool available=stage<BrineInquiryStep.Card;
            if(spare.gameObject.activeSelf!=available) spare.gameObject.SetActive(available);
            spare.position=spareHome+Vector3.right*(.18f*recorder);
            bool sliding=stage==BrineInquiryStep.Card && c>.015f;
            if(cartridge.gameObject.activeSelf!=sliding) cartridge.gameObject.SetActive(sliding);
            if(sliding)
            {
                float slide=Mathf.SmoothStep(0,1,Mathf.Clamp01(c/.73f));
                cartridge.position=cartridgeHome+new Vector3(-.035f,.23f,-.29f)*(1-slide);
                cartridge.localRotation=Quaternion.Euler(-23*(1-slide),0,0);
            }
        }

        void OnDestroy() { foreach(var asset in owned) if(asset) Destroy(asset); }
    }
}
