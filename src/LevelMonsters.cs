using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DevHub
{
    /// <summary>
    /// Commands on the level's own monsters: kill the nearest one, empty the level, fill it again. All of it goes
    /// through the game's own code (damage, removal, the draw made at the start of a level).
    /// </summary>
    internal static class LevelMonsters
    {
        static bool _filling;

        /// <summary>Why the nearest monster can't be killed right now, or null. A host can do it too.</summary>
        public static string KillBlocked() => Dummies.OutOfLevel(solo: false);

        /// <summary>Why the level can't be emptied or filled right now, or null.</summary>
        public static string Blocked() => Dummies.OutOfLevel()
            ?? (_filling ? Lang.T("The monsters are on their way.", "Les monstres arrivent.") : null);

        static IEnumerable<EnemyParent> All => EnemyDirector.instance.enemiesSpawned.Where(p => p && p.Enemy);

        /// <summary>Kills the monster closest to you and returns its name, or null when there is none around.</summary>
        public static string KillNearest()
        {
            if (KillBlocked() != null) return null;
            var from = Dummies.Viewer();
            var nearest = All.Where(p => p.Spawned && !(p.Enemy.HasHealth && p.Enemy.Health.dead))
                .OrderBy(p => (p.Enemy.CenterTransform.position - from).sqrMagnitude).FirstOrDefault();
            if (!nearest) return null;
            var enemy = nearest.Enemy;
            if (enemy.HasHealth)
            {
                float resistance = enemy.Health.damageResistance;
                enemy.Health.damageResistance = 0f;
                enemy.Health.Hurt(enemy.Health.healthCurrent, (enemy.CenterTransform.position - from).normalized);
                enemy.Health.damageResistance = resistance; // it comes back later, as tough as before
            }
            else nearest.Despawn(); // a few monsters can't be hurt: they leave instead
            return nearest.enemyName;
        }

        /// <summary>Removes every monster for good, the test monster included.</summary>
        public static bool Clear()
        {
            if (Blocked() != null) return false;
            TestMonster.Remove();
            RemoveAll();
            return true;
        }

        /// <summary>Replaces the level's monsters with a new draw, like the one made when a level starts.</summary>
        public static bool Fill()
        {
            if (Blocked() != null) return false;
            RemoveAll();
            _filling = true;
            Plugin.Host.StartCoroutine(FillRoutine());
            return true;
        }

        /// <summary>How many monsters the level has, or null outside a level.</summary>
        public static string Status()
        {
            if (KillBlocked() != null) return null;
            var real = All.Where(p => !TestMonster.Owns(p)).ToList();
            int around = real.Count(p => p.Spawned);
            return Lang.T($"Monsters of the level: {real.Count}, {around} of them out right now.", $"Monstres du niveau : {real.Count}, dont {around} de sortie en ce moment.");
        }

        static void RemoveAll()
        {
            foreach (var parent in All.ToList())
            {
                if (TestMonster.Owns(parent)) continue;
                if (parent.Spawned) parent.Despawn(); // lets go of whoever it holds
                EnemyDirector.instance.enemiesSpawned.Remove(parent);
                Object.Destroy(parent.gameObject);
            }
            // Gnomes and bangers share a leader each, which new ones would find still in place.
            if (EnemyGnomeDirector.instance) Object.Destroy(EnemyGnomeDirector.instance.gameObject);
            if (EnemyBangDirector.instance) Object.Destroy(EnemyBangDirector.instance.gameObject);
        }

        static IEnumerator FillRoutine()
        {
            var level = LevelGenerator.Instance;
            var director = EnemyDirector.instance;
            yield return null; // the old monsters are only gone on the next frame
            try
            {
                if (!level || !director) yield break;
                director.AmountSetup();
                director.enemyListIndex = director.enemyList.Count - director.totalAmount;
                var truck = level.LevelPathTruck.transform.position;
                var far = level.LevelPathPoints.Where(p => p).OrderByDescending(p => (p.transform.position - truck).sqrMagnitude).First().transform.position;
                for (int i = 0; i < director.totalAmount; i++)
                {
                    var setup = director.GetEnemy();
                    // The game counts what a level waits for while loading. Past that point the count must not
                    // move, or the new monsters never learn who the players are.
                    int target = level.EnemiesSpawnTarget;
                    try { level.EnemySpawn(setup, far); }
                    catch (Exception e) { Plugin.Log.LogWarning($"Fill the level: {(setup ? setup.name : "?")} skipped: {e.Message}"); }
                    level.EnemiesSpawnTarget = target;
                    yield return null;
                    if (!level || !director) yield break;
                }
                RunManager.instance.EnemiesSpawnedRemoveEnd();
                yield return new WaitForSeconds(.5f); // they join the game's list a moment after they appear
                Plugin.Log.LogInfo($"Level filled again: {director.totalAmount} draws.");
            }
            finally { _filling = false; }
        }
    }
}
