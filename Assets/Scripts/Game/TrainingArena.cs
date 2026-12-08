using System.Collections;
using UnityEngine;

namespace Taken
{
    // Milestone 1 sandbox, kept for practising: a street corner with a few training dummies and a rack of weapons.
    // Switch to it from the pause menu.
    public class TrainingArena : MonoBehaviour
    {
        public static TrainingArena I;

        static readonly Vector3 PlayerStart = new Vector3(-3.5f, 0f, 0f);
        static readonly Vector3[] DummyStarts =
        {
            new Vector3(2.5f, 0f, -0.7f),
            new Vector3(5.5f, 0f, 0.6f),
            new Vector3(8.5f, 0f, 0f)
        };

        readonly System.Collections.Generic.List<DummyEnemy> dummies = new();
        PlayerFighter player;
        Transform root;

        public static TrainingArena Begin(Transform root, PlayerFighter player)
        {
            var go = new GameObject("TrainingArena");
            go.transform.SetParent(root, false);
            var t = go.AddComponent<TrainingArena>();
            I = t;
            t.root = root;
            t.player = player;
            Arena.Set(-13.5f, 13.5f);
            t.BuildWorld();
            for (int i = 0; i < DummyStarts.Length; i++)
            {
                var d = DummyEnemy.Create(DummyStarts[i], i + 1);
                d.transform.SetParent(root, true);
                t.dummies.Add(d);
            }
            t.Restart();
            BrawlerHud.I?.Status("TRAINING YARD", Palette.Gold);
            return t;
        }

        void OnDestroy() { if (I == this) I = null; }

        void BuildWorld()
        {
            var world = new GameObject("World").transform;
            world.SetParent(transform, false);
            WorldKit.Atmosphere();

            var wall = new Color(0.1f, 0.08f, 0.14f);
            WorldKit.Box(world, "Ground", new Vector3(0f, -0.1f, 0f), new Vector3(34f, 0.2f, 7.5f), Palette.Dust);
            WorldKit.Box(world, "Curb", new Vector3(0f, 0.05f, 2.9f), new Vector3(34f, 0.12f, 0.5f), new Color(0.2f, 0.17f, 0.25f));
            WorldKit.Box(world, "BackWall", new Vector3(0f, 3.5f, 3.8f), new Vector3(34f, 7f, 0.4f), new Color(0.12f, 0.1f, 0.17f));
            WorldKit.Box(world, "WallL", new Vector3(Arena.XMin - 1.2f, 3f, 0f), new Vector3(0.4f, 6f, 8f), wall);
            WorldKit.Box(world, "WallR", new Vector3(Arena.XMax + 1.2f, 3f, 0f), new Vector3(0.4f, 6f, 8f), wall);

            for (int i = -6; i <= 6; i++)
                WorldKit.Box(world, "Mark" + i, new Vector3(i * 2.2f, 0.005f, -1.9f), new Vector3(1.1f, 0.01f, 0.08f), new Color(0.35f, 0.3f, 0.4f));
            for (int i = -5; i <= 5; i++)
            {
                if (i % 3 == 0) continue;
                WorldKit.Box(world, "Window" + i, new Vector3(i * 2.8f, 3.6f, 3.55f), new Vector3(1.1f, 1.5f, 0.05f), Palette.Ember * 0.7f, true);
            }

            WorldKit.Box(world, "CrateA", new Vector3(-10f, 0.5f, 3.0f), Vector3.one, new Color(0.3f, 0.22f, 0.18f));
            WorldKit.Box(world, "CrateB", new Vector3(-9.2f, 0.4f, 2.9f), Vector3.one * 0.8f, new Color(0.27f, 0.2f, 0.16f));
            WorldKit.Box(world, "CrateC", new Vector3(11f, 0.55f, 3.0f), Vector3.one * 1.1f, new Color(0.3f, 0.22f, 0.18f));
            WorldKit.Barrel(world, new Vector3(-6.5f, 0.5f, 3.1f));
            WorldKit.Barrel(world, new Vector3(6.8f, 0.5f, 3.1f));
            WorldKit.Barrel(world, new Vector3(7.7f, 0.5f, 3.0f));
            WorldKit.Lamp(world, -9f); WorldKit.Lamp(world, -3f); WorldKit.Lamp(world, 4f); WorldKit.Lamp(world, 10.5f);
        }

        public void Restart()
        {
            StopAllCoroutines();
            Fx.I?.Clear();
            WeaponPickup.ClearAll();
            Combat.MaxAttackers = 2;
            Combat.ResetTokens();

            player.DropWeapon(false);
            player.Revive(PlayerStart);
            player.Fury = 100f;
            player.ComboCount = 0;
            for (int i = 0; i < dummies.Count; i++)
            {
                dummies[i].Revive(DummyStarts[i]);
                dummies[i].FacingRight = false;
            }

            // A weapon rack to try them out.
            WeaponPickup.Spawn(new WeaponInstance(Weapons.Pipe), new Vector3(-6f, 0f, 0.6f), 0f, 0f);
            WeaponPickup.Spawn(new WeaponInstance(Weapons.Bat), new Vector3(-7.5f, 0f, -0.4f), 0f, 0f);
            WeaponPickup.Spawn(new WeaponInstance(Weapons.Knife), new Vector3(-9f, 0f, 0.5f), 0f, 0f);
            WeaponPickup.Spawn(new WeaponInstance(Weapons.Pistol), new Vector3(-10.5f, 0f, -0.3f), 0f, 0f);
        }

        public void RespawnSoon(DummyEnemy d) { StartCoroutine(RespawnDummy(d)); }

        IEnumerator RespawnDummy(DummyEnemy d)
        {
            yield return new WaitForSeconds(2.2f);
            if (d == null) yield break;
            // Come back in from the edge of the arena on the side the player is not looking at.
            float side = player != null && player.Pos.x > 0f ? Arena.XMin + 1f : Arena.XMax - 1f;
            d.Revive(new Vector3(side, 0f, Random.Range(-1.2f, 1.2f)));
            d.FacingRight = side < 0f;
        }

        public void PlayerDown() { StartCoroutine(RespawnPlayer()); }

        IEnumerator RespawnPlayer()
        {
            yield return new WaitForSeconds(2.5f);
            Restart();
            BrawlerHud.I?.Status("GET UP", Palette.Gold);
        }
    }
}
