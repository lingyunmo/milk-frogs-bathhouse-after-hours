using UnityEngine;

namespace AfterHours
{
    internal sealed class NightBrineDoorMotion : MonoBehaviour
    {
        NightGame game;
        BrineRun owner;
        Vector3 home, travel;
        Quaternion homeRotation;
        float angle, fraction;
        bool open;
        const float LatchRelease = .49f;

        internal void Mount(NightGame session, Vector3 slide, float swing)
        {
            game = session;
            home = transform.localPosition;
            homeRotation = transform.localRotation;
            travel = slide;
            angle = swing;
            enabled = false;
        }

        internal void Restore(BrineRun run, bool unlocked)
        {
            if (run != owner)
            {
                owner = run;
                fraction = unlocked ? 1f : 0f;
                Pose();
            }
            else if (unlocked && !open && angle != 0f)
            {
                // At the key's detent the spring has already unseated the leaf.
                fraction = Mathf.Max(fraction, LatchRelease);
                Pose();
            }

            open = unlocked;
            enabled = fraction != (open ? 1f : 0f) || ListeningAtLatch;
        }

        bool ListeningAtLatch => angle != 0f && !open && owner.inquiry == BrineInquiryStep.Key;

        void LateUpdate()
        {
            if (game.ScreenState != NightScreen.Play || !game.Player) return;
            float next = open ? 1f : 0f;
            if (ListeningAtLatch && game.Focus?.Position == BrineInquiry.Keyway)
                next = LatchRelease * Mathf.InverseLerp(.56f, .97f, game.Hold);

            // The latch follows the key until it releases. The runners carry the cold door's weight.
            float speed = angle == 0f ? 1.05f : open ? 1.65f : 2.9f;
            float moved = Mathf.MoveTowards(fraction, next, Time.deltaTime * speed);
            if (moved != fraction)
            {
                fraction = moved;
                Pose();
            }
            if (!ListeningAtLatch && fraction == next) enabled = false;
        }

        void Pose()
        {
            float eased = Mathf.SmoothStep(0f, 1f, fraction);
            transform.localPosition = home + travel * eased;
            transform.localRotation = homeRotation * Quaternion.Euler(0f, angle * eased, 0f);
        }
    }
}
