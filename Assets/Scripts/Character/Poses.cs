using UnityEngine;

namespace Taken
{
    // Pose library. Tweak the numbers to change how moves look; Pose.Make argument order is
    // (torso, head, shA, elA, shB, elB, hipA, knA, hipB, knB, rootX, rootY, roll, spin).
    public static class Poses
    {
        public static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        public static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }

        public static readonly Pose Stance = Pose.Make(8, 0, 75, 95, 65, 105, 15, -10, -20, -15, 0, -0.04f);
        public static readonly Pose Block = Pose.Make(12, 5, 115, 135, 105, 140, 18, -18, -18, -20, -0.04f, -0.1f);
        public static readonly Pose Flinch = Pose.Make(-22, -15, 35, 70, 15, 60, 5, -5, -5, -8, -0.12f, -0.02f);
        public static readonly Pose StaggerP = Pose.Make(-32, -25, 20, 50, 5, 40, 12, -20, -12, -25, -0.2f, -0.12f);
        public static readonly Pose Air = Pose.Make(-30, -10, 120, 40, 110, 40, 40, -40, -10, -70, 0, 0, 40);
        public static readonly Pose Lying = Pose.Make(0, 0, 20, 10, 20, 10, 5, -5, -5, -5, 0, -0.8f, 90);
        public static readonly Pose DodgeTuck = Pose.Make(35, 20, 90, 120, 90, 120, 70, -110, 70, -110, 0, -0.45f);
        public static readonly Pose Charge = Pose.Make(30, 10, -35, 40, -45, 50, 25, -30, -30, -20, -0.05f, -0.28f);
        public static readonly Pose SpecialWind = Pose.Make(25, 5, -50, 30, -60, 30, 20, -35, -25, -25, -0.1f, -0.3f);
        public static readonly Pose SpecialStrike = Pose.Make(-5, 0, 175, 20, 170, 20, 10, -5, -15, -10, 0.2f, 0.05f);
        public static readonly Pose GrabHold = Pose.Make(12, 0, 95, 20, 100, 20, 15, -10, -20, -15, 0.05f, -0.06f);
        public static readonly Pose GrabKnee = Pose.Make(-8, 0, 120, 100, 115, 100, 10, -5, 95, -30, 0.2f, 0.02f);
        public static readonly Pose ThrowWind = Pose.Make(-12, 0, -40, 20, -45, 20, 15, -10, -20, -15, -0.1f, -0.08f);
        public static readonly Pose ThrowStrike = Pose.Make(28, 5, 100, 10, 105, 10, 18, -12, -25, -15, 0.3f, -0.12f);
        public static readonly Pose Held = Pose.Make(15, 12, 30, 60, 25, 60, 5, -8, -5, -8, 0, -0.1f);
        public static readonly Pose Whiff = Pose.Make(10, 0, 95, 15, 100, 15, 15, -10, -20, -15, 0.15f, -0.05f);
        public static readonly Pose GunAim = Pose.Make(10, 0, 92, 0, 65, 105, 18, -10, -26, -12, 0.1f, -0.05f);
        public static readonly Pose GunRecoil = Pose.Make(6, 0, 105, 8, 65, 105, 18, -10, -26, -12, 0.04f, -0.05f);
        public static readonly Pose BothUp = Pose.Make(-15, 0, 170, 40, 170, 40, 15, -10, -20, -15, -0.08f, -0.05f);
        public static readonly Pose Telegraph = Pose.Make(-10, 0, 20, 110, 150, 40, 12, -10, -20, -15, -0.08f, -0.05f);

        // Animals are the same rig bent over on all fours.
        public static readonly Pose Beast = Pose.Make(72, -25, 45, 5, 40, 5, 50, -65, 25, -55, 0.08f, -0.3f);
        public static readonly Pose BeastCrouch = Pose.Make(80, -30, 20, 5, 15, 5, 70, -95, 55, -90, -0.12f, -0.42f);
        public static readonly Pose BeastLeap = Pose.Make(55, -10, 130, 10, 125, 10, 5, -20, -15, -30, 0.35f, -0.1f);
        public static readonly Pose BeastRear = Pose.Make(25, 10, 100, 40, 95, 40, 20, -15, 10, -10, 0.05f, -0.05f);

        // Idle breathing blended with a walk cycle (phase advances while moving; speed01 is 0..1).
        public static void Locomotion(Pose into, float phase, float speed01, float time)
        {
            into.CopyFrom(Stance);
            float s = Mathf.Sin(phase) * speed01;
            into.A[(int)J.HipA] += s * 30f;
            into.A[(int)J.HipB] -= s * 30f;
            into.A[(int)J.KnA] -= Mathf.Max(0f, -s) * 35f;
            into.A[(int)J.KnB] -= Mathf.Max(0f, s) * 35f;
            into.A[(int)J.ShA] -= s * 6f;
            into.A[(int)J.ShB] += s * 6f;
            into.RootY += Mathf.Abs(Mathf.Cos(phase)) * 0.03f * speed01 + Mathf.Sin(time * 2.4f) * 0.008f;
            into.A[(int)J.Torso] += Mathf.Sin(time * 2.4f) * 0.8f;
        }
    }
}
