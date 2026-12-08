using UnityEngine;

namespace Taken
{
    // An ember bolt fired by the player.
    public class Bolt : MonoBehaviour
    {
        public Vector2 Velocity { get; private set; }
        public int Damage { get; private set; }
        public float Life;
        public Vector2 Pos => transform.position;

        public static Bolt Create(Vector2 pos, Vector2 velocity, int damage, Transform parent)
        {
            var go = new GameObject("Bolt");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var b = go.AddComponent<Bolt>();
            b.Velocity = velocity;
            b.Damage = damage;
            b.Life = 1.1f;
            Art.Make("Glow", Art.Circle, new Color(Palette.Ember.r, Palette.Ember.g, Palette.Ember.b, 0.4f), 0.55f, 7, go.transform);
            Art.Make("Core", Art.Circle, Palette.Gold, 0.24f, 8, go.transform);
            return b;
        }

        public void Tick(float dt)
        {
            transform.position += (Vector3)(Velocity * dt);
            Life -= dt;
        }
    }
}
