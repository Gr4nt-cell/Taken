using UnityEngine;

namespace Taken
{
    // Backdrop for the title menu: a rainy street, the syndicate tower looming behind, Marcus watching it.
    public class TitleScene : MonoBehaviour
    {
        Puppet marcus;
        Camera cam;
        readonly Pose pose = new Pose();
        float t;

        public static TitleScene Begin(Transform root)
        {
            var go = new GameObject("TitleScene");
            go.transform.SetParent(root, false);
            var s = go.AddComponent<TitleScene>();
            s.Build(go.transform);
            return s;
        }

        static float Hash(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.5453f, 1f);

        void Build(Transform r)
        {
            WorldKit.Atmosphere();
            RenderSettings.fogDensity = 0.012f;
            cam = Camera.main;
            SideCamera.SetActive(false);

            WorldKit.Box(r, "Street", new Vector3(0f, -0.1f, 4f), new Vector3(60f, 0.2f, 24f), new Color(0.1f, 0.09f, 0.13f));
            WorldKit.Box(r, "Kerb", new Vector3(0f, 0.05f, 1.6f), new Vector3(60f, 0.12f, 0.5f), new Color(0.2f, 0.17f, 0.25f));
            for (int i = -4; i <= 4; i++)
                WorldKit.Box(r, "Mark", new Vector3(i * 3f, 0.005f, 5f), new Vector3(1.4f, 0.01f, 0.12f), new Color(0.3f, 0.28f, 0.35f));
            WorldKit.Lamp(r, -4f);
            WorldKit.Lamp(r, 5f);

            // The tower: a dark slab with scattered lit windows, vanishing into the fog.
            WorldKit.Box(r, "Tower", new Vector3(6f, 14f, 14f), new Vector3(6f, 34f, 5f), new Color(0.04f, 0.04f, 0.06f));
            for (int i = 0; i < 46; i++)
            {
                float x = 6f + (Hash(i) - 0.5f) * 5f;
                float y = 1.5f + Hash(i + 100) * 28f;
                WorldKit.Box(r, "Win", new Vector3(x, y, 11.45f), new Vector3(0.3f, 0.4f, 0.05f), Palette.Ember * (0.5f + Hash(i + 200) * 0.5f), true);
            }
            WorldKit.Box(r, "Crown", new Vector3(6f, 31.5f, 12.4f), new Vector3(1.2f, 1.2f, 0.4f), Palette.Gold, true);

            marcus = Puppet.Create(r, new Color(0.8f, 0.62f, 0.5f), new Color(0.18f, 0.16f, 0.2f), new Color(0.12f, 0.13f, 0.18f), new Color(0.1f, 0.07f, 0.05f));
            marcus.Size = 1.1f;
            marcus.transform.position = new Vector3(-1.2f, 0f, 0.4f);
            marcus.Face(true);
        }

        void LateUpdate()
        {
            t += Time.unscaledDeltaTime;
            Poses.Locomotion(pose, 0f, 0f, t);
            pose.A[(int)J.Head] = 6f; // looking up at the tower
            marcus.Apply(pose);

            if (cam == null) return;
            var pos = new Vector3(-0.4f + Mathf.Sin(t * 0.12f) * 0.7f, 1.35f, -6.4f);
            var look = new Vector3(1.8f, 2.1f + Mathf.Sin(t * 0.1f) * 0.15f, 3f);
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            cam.fieldOfView = 40f;
        }
    }
}
