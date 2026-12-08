using UnityEngine;

namespace Taken
{
    // The ember carrier. Moves with the joystick; the ember fires on its own at the nearest Taken.
    public class Player : MonoBehaviour
    {
        public const float MaxHp = 100f;
        const float Speed = 4.6f;
        const float InvulnTime = 0.7f;

        public float Hp { get; private set; } = MaxHp;
        public bool Alive => Hp > 0f;
        public Vector2 Pos => transform.position;

        SpriteRenderer body, aura, glow;
        float invuln;
        float pulse;

        public static Player Create(Transform parent)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Player>();
            p.glow = Art.Make("Glow", Art.Circle, new Color(Palette.Ember.r, Palette.Ember.g, Palette.Ember.b, 0.14f), 7f, 9, go.transform);
            p.aura = Art.Make("Aura", Art.Ring, new Color(Palette.Gold.r, Palette.Gold.g, Palette.Gold.b, 0.5f), 1.7f, 9, go.transform);
            p.body = Art.Make("Body", Art.Circle, Palette.Ember, 0.8f, 10, go.transform);
            Art.Make("Core", Art.Circle, Palette.Gold, 0.38f, 11, go.transform);
            return p;
        }

        public void ResetTo(Vector2 pos)
        {
            transform.position = pos;
            Hp = MaxHp;
            invuln = 0f;
            SetVisible(true);
        }

        public void SetVisible(bool v)
        {
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = v;
        }

        public void Tick(float dt, Vector2 move)
        {
            transform.position += (Vector3)(move * Speed * dt);

            pulse += dt * 4f;
            float s = 1.7f + Mathf.Sin(pulse) * 0.08f;
            aura.transform.localScale = new Vector3(s, s, 1f);

            if (invuln > 0f)
            {
                invuln -= dt;
                body.enabled = Mathf.FloorToInt(invuln * 20f) % 2 == 0;
                if (invuln <= 0f) body.enabled = true;
            }
        }

        // Returns true if the hit landed (false during invulnerability).
        public bool Hurt(float damage)
        {
            if (invuln > 0f || !Alive) return false;
            Hp = Mathf.Max(0f, Hp - damage);
            invuln = InvulnTime;
            return true;
        }
    }
}
