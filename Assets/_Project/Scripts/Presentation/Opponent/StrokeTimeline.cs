using UnityEngine;

namespace PingPong.Presentation
{
    public static class StrokeTimeline
    {
        public static PaddleKey Sample(in PaddleKey ready, in Stroke stroke, in StrokeTiming timing, Vector3 contact, float sinceContact)
        {
            PaddleKey backswing = stroke.Backswing.At(contact + stroke.Backswing.Offset);
            PaddleKey met = stroke.Contact.At(contact);
            PaddleKey finish = stroke.FollowThrough.At(contact + stroke.FollowThrough.Offset);

            if (sinceContact <= -timing.Swing)
                return PaddleKey.Blend(ready, backswing, Smooth((sinceContact + timing.Swing + timing.Prepare) / timing.Prepare));
            if (sinceContact <= 0f)
            {
                float swung = Mathf.Clamp01(1f + sinceContact / timing.Swing);
                return PaddleKey.Blend(backswing, met, swung * swung);
            }

            if (sinceContact <= timing.FollowThrough)
            {
                float left = 1f - sinceContact / timing.FollowThrough;
                return PaddleKey.Blend(met, finish, 1f - left * left);
            }

            return PaddleKey.Blend(finish, ready, Smooth((sinceContact - timing.FollowThrough) / timing.Recover));
        }

        private static float Smooth(float amount) => Mathf.SmoothStep(0f, 1f, amount);
    }
}
