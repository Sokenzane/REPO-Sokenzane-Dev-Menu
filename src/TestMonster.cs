using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DevHub
{
    /// <summary>
    /// A monster to test on: one of the game's own, spawned the way the game does it, that stands still and
    /// never attacks. Everything else is real (health, stun, weight, grab, death), so items and mods treat it
    /// like any monster. Solo games only, like the dummies.
    /// </summary>
    internal static class TestMonster
    {
        sealed class Kind
        {
            public string Prefab, English, French;
            public string Name => Lang.T(English, French);
        }

        // One per size the game knows (EnemyParent.difficulty 1, 2, 3).
        static readonly Kind[] Kinds =
        {
            new Kind { Prefab = "Enemy - Duck", English = "Duck (small)", French = "Canard (petit)" },
            new Kind { Prefab = "Enemy - Tumbler", English = "Chef (medium)", French = "Chef (moyen)" },
            new Kind { Prefab = "Enemy - Hunter", English = "Huntsman (big)", French = "Chasseur (gros)" },
        };

        const float Distance = 3f;

        static int _picked = 1;
        static bool _ready;
        static TestMonsterBody _current;

        public static string Picked => Kinds[_picked].Name;
        public static void Pick(int step) => _picked = (_picked + step + Kinds.Length) % Kinds.Length;

        /// <summary>Why the test monster can't be used right now, or null.</summary>
        public static string Blocked() => _ready ? Dummies.OutOfLevel() :
            Lang.T("Test monster: not compatible with this version of the game (see the log).", "Monstre de test : pas compatible avec cette version du jeu (voir le journal).");

        /// <summary>Puts the chosen monster in front of you: the one already there if it is the same kind, else a new one.</summary>
        public static bool Call()
        {
            if (Blocked() != null) return false;
            var at = Dummies.Place(0, Distance);
            if (_current && _current.Kind == _picked) { _current.MoveTo(at); return true; }
            var prefab = Find(Kinds[_picked].Prefab);
            if (!prefab)
            {
                Plugin.Log.LogWarning($"Test monster: the game has no \"{Kinds[_picked].Prefab}\".");
                return false;
            }
            Remove();
            var parent = Object.Instantiate(prefab, at, Quaternion.identity).GetComponent<EnemyParent>();
            _current = parent.gameObject.AddComponent<TestMonsterBody>();
            _current.Init(parent, _picked, at);
            parent.SetupDone = true;
            parent.firstSpawnPointUsed = true;
            parent.Enemy.EnemyTeleported(at);
            return true;
        }

        public static bool Remove()
        {
            if (!_current) return false;
            var parent = _current.Parent;
            _current = null;
            if (parent.Enemy.HasRigidbody) parent.Enemy.Rigidbody.GrabRelease(false);
            EnemyDirector.instance.enemiesSpawned.Remove(parent);
            Object.Destroy(parent.gameObject);
            return true;
        }

        /// <summary>One line on how it is doing, or null without one.</summary>
        public static string Status()
        {
            if (!_current) return null;
            var parent = _current.Parent;
            string name = Kinds[_current.Kind].Name;
            if (!parent.Spawned) return Lang.T($"{name}: on its way back", $"{name} : il revient");
            var health = parent.Enemy.Health;
            float stun = parent.Enemy.StateStunned.stunTimer;
            return Lang.T($"{name}: {health.healthCurrent} / {health.health} HP", $"{name} : {health.healthCurrent} / {health.health} PV")
                + (_current.LastHit > 0 ? Lang.T($", last hit -{_current.LastHit}", $", dernier coup -{_current.LastHit}") : "")
                + (stun > 0f ? Lang.T($", stunned for {stun:0.0} s", $", étourdi pour {stun:0.0} s") : "");
        }

        static GameObject Find(string name)
        {
            var director = EnemyDirector.instance;
            return director.enemiesDifficulty1.Concat(director.enemiesDifficulty2).Concat(director.enemiesDifficulty3)
                .Where(setup => setup).SelectMany(setup => setup.spawnObjects)
                .FirstOrDefault(p => p != null && string.Equals(p.PrefabName, name, StringComparison.OrdinalIgnoreCase))?.Prefab;
        }

        // =====================================================================
        //  Patches (all do nothing for the other monsters)
        // =====================================================================

        public static void Patch(Harmony h)
        {
            try { PatchAll(h); _ready = true; }
            catch (Exception e) { Plugin.Log.LogError("The test monster is off: " + e); }
        }

        static void PatchAll(Harmony h)
        {
            HarmonyMethod Own(string name) => new HarmonyMethod(typeof(TestMonster), name);
            h.Patch(AccessTools.Method(typeof(SemiFunc), nameof(SemiFunc.EnemySpawn)), prefix: Own(nameof(SpawnPrefix)));

            // It notices nobody and goes nowhere.
            h.Patch(AccessTools.Method(typeof(EnemyVision), nameof(EnemyVision.VisionTrigger)), prefix: Own(nameof(SightPrefix)));
            h.Patch(AccessTools.Method(typeof(Enemy), nameof(Enemy.SetChaseTarget)), prefix: Own(nameof(ChasePrefix)));
            h.Patch(AccessTools.Method(typeof(EnemyStateInvestigate), nameof(EnemyStateInvestigate.Set)), prefix: Own(nameof(NoisePrefix)));
            h.Patch(AccessTools.Method(typeof(EnemyDuck), nameof(EnemyDuck.UpdateState)), prefix: Own(nameof(DuckPrefix)));
            h.Patch(AccessTools.Method(typeof(EnemyTumbler), nameof(EnemyTumbler.UpdateState)), prefix: Own(nameof(ChefPrefix)));
            h.Patch(AccessTools.Method(typeof(EnemyHunter), nameof(EnemyHunter.UpdateState)), prefix: Own(nameof(HuntsmanPrefix)));
        }

        /// <summary>True for the test monster, false for the level's own.</summary>
        public static bool Owns(EnemyParent p) => _current && ReferenceEquals(p, _current.Parent);
        static bool Is(Enemy e) => _current && ReferenceEquals(e, _current.Parent.Enemy);

        /// <summary>The game picks a spawn point far from the players: ours comes back to its own spot.</summary>
        static bool SpawnPrefix(Enemy enemy, ref bool __result)
        {
            if (!Is(enemy)) return true;
            _current.Settle();
            __result = true;
            return false;
        }

        static bool SightPrefix(EnemyVision __instance) => !Is(__instance.Enemy);
        static bool ChasePrefix(Enemy __instance) => !Is(__instance);
        static bool NoisePrefix(EnemyStateInvestigate __instance) => !Is(__instance.Enemy);

        // Each monster's own brain may only stand, be stunned or go away.
        static bool DuckPrefix(EnemyDuck __instance, EnemyDuck.State _state) => !Is(__instance.enemy) ||
            _state == EnemyDuck.State.Spawn || _state == EnemyDuck.State.Idle || _state == EnemyDuck.State.Stun || _state == EnemyDuck.State.Despawn;

        static bool ChefPrefix(EnemyTumbler __instance, EnemyTumbler.State _state) => !Is(__instance.enemy) ||
            _state == EnemyTumbler.State.Spawn || _state == EnemyTumbler.State.Idle || _state == EnemyTumbler.State.Stunned ||
            _state == EnemyTumbler.State.BackToNavmesh || _state == EnemyTumbler.State.Dead || _state == EnemyTumbler.State.Despawn;

        static bool HuntsmanPrefix(EnemyHunter __instance, EnemyHunter.State _state) => !Is(__instance.enemy) ||
            _state == EnemyHunter.State.Spawn || _state == EnemyHunter.State.Idle || _state == EnemyHunter.State.Stun || _state == EnemyHunter.State.Despawn;
    }

    /// <summary>Keeps the test monster around: the game sends its monsters away after a while, and for long once dead.</summary>
    internal sealed class TestMonsterBody : MonoBehaviour
    {
        const float BackAfter = 3f; // seconds after its death

        public EnemyParent Parent { get; private set; }
        public int Kind { get; private set; }
        public int LastHit { get; private set; }

        Vector3 _home;
        int _health;
        bool _settled;

        public void Init(EnemyParent parent, int kind, Vector3 home)
        {
            Parent = parent;
            Kind = kind;
            _home = home;
            // It doesn't count towards the danger the game measures, and brings no monster music.
            parent.actionMultiplier = 0f;
            parent.Enemy.SightingStinger = false;
            parent.Enemy.EnemyNearMusic = false;
        }

        public void MoveTo(Vector3 home)
        {
            _home = home;
            if (Parent.Spawned && _settled) Settle();
        }

        /// <summary>Puts it on its spot, turned towards you.</summary>
        public void Settle()
        {
            _settled = true;
            LastHit = 0;
            _health = Parent.Enemy.Health.healthCurrent;
            Parent.Enemy.EnemyTeleported(_home);
            var to = PlayerAvatar.instance.transform.position - _home;
            to.y = 0f;
            if (to.sqrMagnitude < .01f) return;
            var facing = Quaternion.LookRotation(to);
            var brain = Parent.Enemy;
            if (brain.TryGetComponent(out EnemyDuck duck)) duck.rotationTarget = facing;
            else if (brain.TryGetComponent(out EnemyTumbler chef)) chef.mainMeshTargetRotation = facing;
            else if (brain.TryGetComponent(out EnemyHunter huntsman)) huntsman.horizontalAimTarget = facing;
        }

        void Update()
        {
            if (!Parent.Spawned)
            {
                // The game always starts a monster hidden for a few seconds: no wait the first time.
                Parent.DespawnedTimer = Mathf.Min(Parent.DespawnedTimer, _settled ? BackAfter : 0f);
                return;
            }
            Parent.SpawnedTimer = 999f;
            Parent.Enemy.StuckCount = 0;
            int health = Parent.Enemy.Health.healthCurrent;
            if (health < _health) LastHit = _health - health;
            _health = health;
        }
    }
}
