using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Joint order for Pose.A. A = lead limb (near the camera), B = rear limb.
    // Angles are degrees in the character's side-view plane:
    //   shoulders/hips: 0 = hanging down, +90 = pointing forward, +180 = straight up
    //   elbows: + folds the forearm forward; knees: negative folds the shin backward
    //   torso/head: + leans forward
    public enum J { Torso, Head, ShA, ElA, ShB, ElB, HipA, KnA, HipB, KnB }

    // A full-body pose: 10 joint angles plus body offset (RootX forward, RootY up), Roll (+ falls backward) and Spin (about Y).
    public class Pose
    {
        public readonly float[] A = new float[10];
        public float RootX, RootY, Roll, Spin;

        public static Pose Make(float torso, float head, float shA, float elA, float shB, float elB,
            float hipA, float knA, float hipB, float knB,
            float rootX = 0f, float rootY = 0f, float roll = 0f, float spin = 0f)
        {
            var p = new Pose();
            p.A[0] = torso; p.A[1] = head;
            p.A[2] = shA; p.A[3] = elA; p.A[4] = shB; p.A[5] = elB;
            p.A[6] = hipA; p.A[7] = knA; p.A[8] = hipB; p.A[9] = knB;
            p.RootX = rootX; p.RootY = rootY; p.Roll = roll; p.Spin = spin;
            return p;
        }

        public void CopyFrom(Pose o)
        {
            System.Array.Copy(o.A, A, A.Length);
            RootX = o.RootX; RootY = o.RootY; Roll = o.Roll; Spin = o.Spin;
        }

        public static void Lerp(Pose a, Pose b, float t, Pose into)
        {
            for (int i = 0; i < into.A.Length; i++) into.A[i] = Mathf.Lerp(a.A[i], b.A[i], t);
            into.RootX = Mathf.Lerp(a.RootX, b.RootX, t);
            into.RootY = Mathf.Lerp(a.RootY, b.RootY, t);
            into.Roll = Mathf.Lerp(a.Roll, b.Roll, t);
            into.Spin = Mathf.Lerp(a.Spin, b.Spin, t);
        }
    }

    // A humanoid built from primitives and posed in code. Stands in for the skinned, motion-captured
    // characters of the final game; the Pose data drives the same states either way.
    public class Puppet : MonoBehaviour
    {
        const float HipH = 0.97f;

        Transform body, torso, head, shA, elA, shB, elB, hipA, knA, hipB, knB;
        readonly List<Material> mats = new();
        readonly List<Color> baseColors = new();
        Color flashColor = Color.white, holdColor = Color.white;
        float flashT, flashDur = 0.1f, holdAmt;

        public static Puppet Create(Transform parent, Color skin, Color cloth, Color pants, Color accent)
        {
            var go = new GameObject("Puppet");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Puppet>();
            p.Build(skin, cloth, pants, accent);
            return p;
        }

        void Build(Color skinC, Color clothC, Color pantsC, Color accentC)
        {
            var skin = Mat(skinC, 0f, 0.35f);
            var cloth = Mat(clothC, 0f, 0.2f);
            var pants = Mat(pantsC, 0f, 0.2f);
            var accent = Mat(accentC, 0.1f, 0.4f);

            body = Pivot("Body", transform, new Vector3(0f, HipH, 0f));
            Part(body, PrimitiveType.Capsule, pants, Vector3.zero, new Vector3(0.28f, 0.11f, 0.3f));

            torso = Pivot("Torso", body, new Vector3(0f, 0.05f, 0f));
            Part(torso, PrimitiveType.Capsule, cloth, new Vector3(0f, 0.28f, 0f), new Vector3(0.26f, 0.29f, 0.38f));

            head = Pivot("Head", torso, new Vector3(0f, 0.6f, 0f));
            Part(head, PrimitiveType.Sphere, skin, new Vector3(0.01f, 0.1f, 0f), new Vector3(0.23f, 0.25f, 0.21f));
            Part(head, PrimitiveType.Sphere, accent, new Vector3(-0.02f, 0.15f, 0f), new Vector3(0.24f, 0.19f, 0.22f));

            shA = Pivot("ShA", torso, new Vector3(0f, 0.5f, -0.2f));
            elA = BuildArm(shA, cloth, skin, accent);
            shB = Pivot("ShB", torso, new Vector3(0f, 0.5f, 0.2f));
            elB = BuildArm(shB, cloth, skin, accent);

            hipA = Pivot("HipA", body, new Vector3(0f, -0.05f, -0.09f));
            knA = BuildLeg(hipA, pants, accent);
            hipB = Pivot("HipB", body, new Vector3(0f, -0.05f, 0.09f));
            knB = BuildLeg(hipB, pants, accent);
        }

        Transform BuildArm(Transform sh, Material upper, Material skin, Material wrap)
        {
            Part(sh, PrimitiveType.Capsule, upper, new Vector3(0f, -0.15f, 0f), new Vector3(0.11f, 0.15f, 0.11f));
            var el = Pivot("Elbow", sh, new Vector3(0f, -0.3f, 0f));
            Part(el, PrimitiveType.Capsule, wrap, new Vector3(0f, -0.13f, 0f), new Vector3(0.1f, 0.14f, 0.1f));
            Part(el, PrimitiveType.Sphere, skin, new Vector3(0f, -0.3f, 0f), new Vector3(0.11f, 0.11f, 0.11f));
            return el;
        }

        Transform BuildLeg(Transform hip, Material pants, Material shoe)
        {
            Part(hip, PrimitiveType.Capsule, pants, new Vector3(0f, -0.225f, 0f), new Vector3(0.15f, 0.225f, 0.15f));
            var kn = Pivot("Knee", hip, new Vector3(0f, -0.45f, 0f));
            Part(kn, PrimitiveType.Capsule, pants, new Vector3(0f, -0.225f, 0f), new Vector3(0.12f, 0.225f, 0.12f));
            Part(kn, PrimitiveType.Cube, shoe, new Vector3(0.07f, -0.46f, 0f), new Vector3(0.26f, 0.08f, 0.12f));
            return kn;
        }

        Material Mat(Color c, float metallic, float smooth)
        {
            var m = Mats.Make(c, metallic, smooth);
            mats.Add(m);
            baseColors.Add(c);
            return m;
        }

        static Transform Pivot(string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        static void Part(Transform parent, PrimitiveType type, Material m, Vector3 pos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        // Uniform size multiplier (bruisers and bosses are bigger).
        public float Size = 1f;

        // Attach points for cut-scene props: the lead hand and the chest.
        public Transform Hand => elA;
        public Transform Chest => torso;
        public Transform Head => head;

        public void Face(bool right)
        {
            transform.localScale = new Vector3(right ? Size : -Size, Size, Size);
        }

        Transform prop;

        // Puts a weapon model in the lead hand, or clears it when null.
        public void SetProp(WeaponDef def)
        {
            if (prop != null) Destroy(prop.gameObject);
            prop = null;
            if (def == null) return;
            prop = Weapons.MakeModel(def, elA);
            prop.localPosition = new Vector3(0f, -0.34f, 0f);
            // Guns point along the forearm; melee weapons are held with a slight cant.
            prop.localRotation = def.Kind == WeaponKind.Gun ? Quaternion.identity : Quaternion.Euler(0f, 0f, 0f);
        }

        public void Apply(Pose p)
        {
            torso.localRotation = Quaternion.Euler(0f, 0f, -p.A[(int)J.Torso]);
            head.localRotation = Quaternion.Euler(0f, 0f, -p.A[(int)J.Head]);
            shA.localRotation = Quaternion.Euler(0f, 0f, p.A[(int)J.ShA]);
            elA.localRotation = Quaternion.Euler(0f, 0f, p.A[(int)J.ElA]);
            shB.localRotation = Quaternion.Euler(0f, 0f, p.A[(int)J.ShB]);
            elB.localRotation = Quaternion.Euler(0f, 0f, p.A[(int)J.ElB]);
            hipA.localRotation = Quaternion.Euler(0f, 0f, p.A[(int)J.HipA]);
            knA.localRotation = Quaternion.Euler(0f, 0f, p.A[(int)J.KnA]);
            hipB.localRotation = Quaternion.Euler(0f, 0f, p.A[(int)J.HipB]);
            knB.localRotation = Quaternion.Euler(0f, 0f, p.A[(int)J.KnB]);
            body.localPosition = new Vector3(p.RootX, HipH + p.RootY, 0f);
            body.localRotation = Quaternion.Euler(0f, p.Spin % 360f, p.Roll);
        }

        // Quick tint that fades out (white on hit, gold on parry...).
        public void Flash(Color c, float duration)
        {
            flashColor = c;
            flashDur = Mathf.Max(0.01f, duration);
            flashT = duration;
        }

        // Sustained tint for this frame only (charging glow, enemy telegraph). Call every frame while active.
        public void Hold(Color c, float amount)
        {
            holdColor = c;
            holdAmt = Mathf.Max(holdAmt, amount);
        }

        void LateUpdate()
        {
            float flashAmt = flashT > 0f ? flashT / flashDur : 0f;
            if (flashT > 0f) flashT -= Time.deltaTime;

            bool useFlash = flashAmt >= holdAmt;
            Color tint = useFlash ? flashColor : holdColor;
            float amt = Mathf.Clamp01(Mathf.Max(flashAmt, holdAmt));
            holdAmt = 0f;

            for (int i = 0; i < mats.Count; i++)
                Mats.SetColor(mats[i], Color.Lerp(baseColors[i], tint, amt));
        }
    }
}
