namespace Taken
{
    // Poses for the cut-scenes (sitting, kneeling, crawling...). Same joint convention as Poses:
    // shoulder and hip +90 = forward, elbow + folds forward, knee negative folds back, torso and head + lean forward.
    public static class CinePoses
    {
        public static readonly Pose Idle = Pose.Make(2, 0, 8, 10, 6, 10, 3, -3, -3, -3);
        public static readonly Pose Alert = Pose.Make(4, -8, 12, 25, 8, 25, 6, -5, -6, -5);
        public static readonly Pose Plead = Pose.Make(2, 0, 62, 12, 56, 12, 4, -4, -4, -4);
        public static readonly Pose Afraid = Pose.Make(-6, -4, 45, 90, 40, 95, 8, -10, -8, -10, 0f, -0.03f);

        // Sitting: thighs level, shins down, hips dropped to seat height.
        public static readonly Pose SitEat = Pose.Make(6, 2, 55, 85, 40, 70, 90, -90, 90, -90, 0f, -0.47f);
        public static readonly Pose SitBite = Pose.Make(8, 6, 78, 125, 40, 70, 90, -90, 90, -90, 0f, -0.47f);
        public static readonly Pose SitLaugh = Pose.Make(-8, -14, 40, 70, 35, 65, 90, -90, 90, -90, 0f, -0.47f);
        public static readonly Pose SitLean = Pose.Make(14, 8, 60, 70, 55, 70, 90, -90, 90, -90, 0f, -0.47f);
        public static readonly Pose SitListen = Pose.Make(-2, -10, 30, 70, 25, 65, 90, -90, 90, -90, 0f, -0.47f);

        // The daughter holding up her drawing.
        public static readonly Pose ShowDrawing = Pose.Make(-4, -4, 128, 35, 95, 40, 4, -4, -4, -4);

        public static readonly Pose Rush = Pose.Make(22, 6, -35, 60, 55, 70, 40, -45, -20, -60);
        public static readonly Pose Restrain = Pose.Make(14, 0, 100, 25, 95, 25, 14, -10, -18, -12);
        public static readonly Pose Punch = Pose.Make(10, 0, 100, 10, 40, 100, 20, -12, -26, -14, 0.12f, -0.05f);

        public static readonly Pose Kneel = Pose.Make(8, 5, 30, 30, 25, 30, 25, -130, 25, -130, 0f, -0.42f);
        public static readonly Pose KneelHeld = Pose.Make(22, 14, -60, 30, -65, 30, 25, -130, 25, -130, 0f, -0.42f);
        public static readonly Pose KneelBowed = Pose.Make(38, 26, 78, 25, 30, 30, 25, -130, 25, -130, 0f, -0.42f);
        public static readonly Pose KneelHeadUp = Pose.Make(4, -8, 74, 25, 30, 30, 25, -130, 25, -130, 0f, -0.42f);
        public static readonly Pose KneelReach = Pose.Make(25, 5, 150, 10, 140, 10, 25, -130, 25, -130, 0f, -0.42f);

        public static readonly Pose CrawlA = Pose.Make(74, 26, 165, 8, 130, 40, 62, -78, 12, -95, 0f, -0.5f);
        public static readonly Pose CrawlB = Pose.Make(74, 26, 135, 40, 165, 8, 12, -95, 62, -78, 0f, -0.5f);

        public static readonly Pose Carrier = Pose.Make(8, 0, 80, 70, 28, 25, 4, -4, -4, -4);
        public static readonly Pose Dangle = Pose.Make(-8, -6, 150, 10, 160, 10, 6, -6, -6, -6, 0f, 0f, 70f);

        public static readonly Pose Aim = Poses.GunAim;
        public static readonly Pose Recoil = Poses.GunRecoil;
        public static readonly Pose Lying = Poses.Lying;
    }
}
