using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;
using UnityEngine.AI;

namespace DevHub
{
    /// <summary>
    /// Fake players for solo testing: real player avatars that stand still. The game counts them as living
    /// players, monsters can hunt them, and they die (with a head) and come back like anyone else.
    /// Singleplayer only: there, the game treats every avatar as "you", so the parts of the avatar that read
    /// your input or move your camera are switched off, and <see cref="Dummy"/> does the little that is left.
    /// </summary>
    internal static class Dummies
    {
        public const int Max = 3;
        const string IdPrefix = "sokenzane.dummy.";
        const int FirstViewId = 990001; // far from the ids the game hands out

        static readonly List<PlayerAvatar> All = new List<PlayerAvatar>();
        static int _serial;
        static bool _ready;
        static int _quiet; // > 0 while the game runs something for a dummy that would also touch your screen or items

        public static bool Is(PlayerAvatar a) => a is object && All.Contains(a);
        static bool Down(PlayerAvatar a) => a.isDisabled || a.deadSet;
        static List<PlayerAvatar> Living() { All.RemoveAll(a => !a); return All.Where(a => !Down(a)).ToList(); }

        public static int Count { get { All.RemoveAll(a => !a); return All.Count; } }
        public static int Alive => Living().Count;

        /// <summary>Why dummies can't be used right now, or null.</summary>
        public static string Blocked()
        {
            if (!_ready) return Lang.T("Dummies: not compatible with this version of the game (see the log).", "Mannequins : pas compatibles avec cette version du jeu (voir le journal).");
            return OutOfLevel();
        }

        /// <summary>Why nothing can be added to the game right now, or null. Shared with the monster commands.</summary>
        internal static string OutOfLevel(bool solo = true)
        {
            if (!GameManager.instance || !RunManager.instance || !LevelGenerator.Instance || !GameDirector.instance || !PlayerAvatar.instance)
                return Lang.T("Start a level first.", "Lance d'abord un niveau.");
            if (solo && SemiFunc.IsMultiplayer()) return Lang.T("Solo games only.", "En partie solo seulement.");
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return Lang.T("Host only.", "Hôte seulement.");
            if (!SemiFunc.RunIsLevel() || !LevelGenerator.Instance.Generated || GameDirector.instance.currentState != GameDirector.gameState.Main)
                return Lang.T("Only inside a level.", "Seulement dans un niveau.");
            return null;
        }

        public static void SetCount(int wanted)
        {
            if (Blocked() != null) return;
            wanted = Mathf.Clamp(wanted, 0, Max);
            while (Count > wanted) Remove(All[All.Count - 1]);
            while (Count < wanted) Spawn();
        }

        public static void RemoveAll()
        {
            foreach (var a in All.ToArray()) Remove(a);
        }

        /// <summary>Kills the living dummy closest to you, through the game's own damage.</summary>
        public static bool KillNearest()
        {
            if (Blocked() != null) return false;
            var from = Viewer();
            var a = Living().OrderBy(d => (d.transform.position - from).sqrMagnitude).FirstOrDefault();
            if (!a) return false;
            a.playerHealth.invincibleTimer = 0f;
            a.playerHealth.Hurt(a.playerHealth.health, false);
            return a.deadSet;
        }

        /// <summary>Brings back every dead dummy where its head lies.</summary>
        public static int ReviveAll()
        {
            if (Blocked() != null) return 0;
            int n = 0;
            foreach (var a in All.ToArray())
            {
                if (!a || !a.isDisabled || !a.playerDeathHead || !a.playerDeathHead.triggered) continue;
                a.Revive();
                n++;
            }
            return n;
        }

        /// <summary>Teleports the living dummies next to you.</summary>
        public static int Gather()
        {
            if (Blocked() != null) return 0;
            var living = Living();
            foreach (var a in living) a.GetComponentInParent<Dummy>().MoveTo(Place(All.IndexOf(a)));
            return living.Count;
        }

        // =====================================================================
        //  Building one
        // =====================================================================

        static void Spawn()
        {
            int number = Enumerable.Range(1, Max).First(n => All.All(a => a.steamID != IdPrefix + n));
            var pos = Place(number - 1);
            var facing = Viewer() - pos;
            facing.y = 0f;
            var rot = facing.sqrMagnitude > .01f ? Quaternion.LookRotation(facing) : Quaternion.identity;

            // Under an inactive parent, nothing on the avatar wakes up until it is set up.
            var holder = new GameObject("DevHub.DummyHolder");
            holder.SetActive(false);
            GameObject root = null;
            PlayerAvatar a = null;
            try
            {
                root = UnityEngine.Object.Instantiate(PlayerController.instance.playerAvatarPrefab, pos, Quaternion.identity, holder.transform);
                root.name = "DevHub Dummy " + number;
                a = root.GetComponentInChildren<PlayerAvatar>(true);
                a.steamID = IdPrefix + number;
                a.playerName = Lang.T("Dummy ", "Mannequin ") + number;
                a.GetComponent<PhotonView>().ViewID = FirstViewId + _serial++ % 900;
                a.outroDone = true; // never holds back a level change
                a.levelAnimationCompleted = true;
                a.spawned = true;

                // Everything here follows your input or your camera in singleplayer.
                foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (c is PlayerAvatar || c is PhysGrabber || c is PhysGrabBeam || c is PlayerLocalCamera || c is MapToolController ||
                        c is FlashlightController || c is ItemUpgradePlayerTumbleWingsLogic || c is EnemySlowMouthDebug) c.enabled = false;
                var grabber = a.physGrabber;
                grabber.playerAvatar = a;
                grabber.physGrabBeamComponent.lineRenderer.enabled = false;
                grabber.physGrabBeam.gameObject.SetActive(false);
                grabber.physGrabPoint.gameObject.SetActive(false);
                grabber.physGrabPointPuller.gameObject.SetActive(false);
                a.mapToolController.transform.parent.gameObject.SetActive(false);
                a.flashlightController.gameObject.SetActive(false);

                a.transform.SetPositionAndRotation(pos, rot);
                a.playerAvatarVisuals.visualPosition = pos;
                a.playerAvatarVisuals.transform.SetPositionAndRotation(pos, rot);
                a.playerAvatarVisuals.showSelfOverrideTimer = 1f;
                a.GetComponent<PlayerAvatarCollision>().Scale = Vector3.one;
                a.GetComponent<Rigidbody>().isKinematic = true;
                a.deadTimer = a.deadTime;
                root.AddComponent<Dummy>().Init(a, number, pos, rot);

                All.Add(a);
                root.transform.SetParent(null, true); // wakes it up; see AwakePrefix
                a.SoundsSetup();

                var level = LevelGenerator.Instance;
                var away = AssetManager.instance.physDisabledPosition;
                var head = UnityEngine.Object.Instantiate(level.PlayerDeathHeadPrefab, away, Quaternion.identity).GetComponent<PlayerDeathHead>();
                head.playerAvatar = a;
                a.playerDeathHead = head;
                var tumble = UnityEngine.Object.Instantiate(level.PlayerTumblePrefab, away, Quaternion.identity).GetComponent<PlayerTumble>();
                tumble.playerAvatar = a;
                a.tumble = tumble;
                WorldSpaceUIParent.instance.PlayerName(a);
            }
            catch
            {
                if (a) Remove(a);
                if (root) UnityEngine.Object.Destroy(root);
                throw;
            }
            finally { UnityEngine.Object.Destroy(holder); }
        }

        static void Remove(PlayerAvatar a)
        {
            All.Remove(a);
            if (!a) return;
            if (GameDirector.instance) GameDirector.instance.PlayerList.Remove(a);
            if (a.playerDeathHead) UnityEngine.Object.Destroy(a.playerDeathHead.gameObject);
            if (a.tumble) UnityEngine.Object.Destroy(a.tumble.gameObject);
            var dummy = a.GetComponentInParent<Dummy>(true);
            UnityEngine.Object.Destroy(dummy ? dummy.gameObject : a.gameObject);
        }

        /// <summary>Where you are looking from: your body, or the spectator camera once you are dead.</summary>
        internal static Vector3 Viewer()
        {
            var me = PlayerAvatar.instance;
            return me.isDisabled && Camera.main ? Camera.main.transform.position : me.transform.position;
        }

        /// <summary>A free spot on the floor around you, on the walkable area.</summary>
        internal static Vector3 Place(int index, float distance = 2f)
        {
            var center = Viewer();
            float yaw = Camera.main ? Camera.main.transform.eulerAngles.y : 0f;
            if (NavMesh.SamplePosition(center, out var floor, 6f, NavMesh.AllAreas)) center = floor.position;
            float[] turns = { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };
            for (int i = 0; i < turns.Length; i++)
            {
                var dir = Quaternion.Euler(0f, yaw + turns[(i + index) % turns.Length], 0f) * Vector3.forward;
                if (!NavMesh.SamplePosition(center + dir * distance, out var hit, .6f, NavMesh.AllAreas)) continue;
                if (NavMesh.Raycast(center, hit.position, out _, NavMesh.AllAreas)) continue; // behind a wall
                if (All.Any(a => a && !a.isDisabled && (a.transform.position - hit.position).sqrMagnitude < .8f)) continue;
                return hit.position;
            }
            return center;
        }

        // =====================================================================
        //  Patches (all do nothing without a dummy)
        // =====================================================================

        public static void Patch(Harmony h)
        {
            try { PatchAll(h); _ready = true; }
            catch (Exception e) { Plugin.Log.LogError("Dummies are off: " + e); }
        }

        static void PatchAll(Harmony h)
        {
            HarmonyMethod Own(string name) => new HarmonyMethod(typeof(Dummies), name);
            h.Patch(AccessTools.Method(typeof(PlayerAvatar), nameof(PlayerAvatar.Awake)), prefix: Own(nameof(AwakePrefix)));
            h.Patch(AccessTools.Method(typeof(PlayerAvatar), nameof(PlayerAvatar.ReviveRPC)), postfix: Own(nameof(RevivePostfix)));
            h.Patch(AccessTools.Method(typeof(SemiFunc), nameof(SemiFunc.PlayerAvatarGetFromPhotonID)), postfix: Own(nameof(FromIdPostfix)));
            h.Patch(AccessTools.Method(typeof(SemiFunc), nameof(SemiFunc.PlayersAllInTruck)), postfix: Own(nameof(TruckPostfix)));
            h.Patch(AccessTools.Method(typeof(RunManager), nameof(RunManager.SetArenaLevel)), prefix: Own(nameof(RemoveAll)));

            // Never in the save file.
            h.Patch(AccessTools.Method(typeof(StatsManager), nameof(StatsManager.SetPlayerHealth)), prefix: Own(nameof(StatPrefix)));
            h.Patch(AccessTools.Method(typeof(StatsManager), nameof(StatsManager.PlayerAdd)), prefix: Own(nameof(StatPrefix)));

            // What happens to a dummy must not glitch your screen, push you or empty your inventory.
            var end = Own(nameof(QuietEnd));
            foreach (var name in new[] { nameof(PlayerHealth.Hurt), nameof(PlayerHealth.Heal) })
                h.Patch(AccessTools.Method(typeof(PlayerHealth), name), prefix: Own(nameof(QuietHealth)), finalizer: end);
            foreach (var name in new[] { nameof(PlayerAvatar.PlayerDeathRPC), nameof(PlayerAvatar.PlayerDeathDone), nameof(PlayerAvatar.ForceImpulseRPC) })
                h.Patch(AccessTools.Method(typeof(PlayerAvatar), name), prefix: Own(nameof(QuietAvatar)), finalizer: end);
            h.Patch(AccessTools.Method(typeof(HurtCollider), nameof(HurtCollider.PlayerHurt)), prefix: Own(nameof(QuietHit)), finalizer: end);
            var mute = Own(nameof(MutePrefix));
            foreach (var name in new[] { nameof(CameraGlitch.PlayLongHurt), nameof(CameraGlitch.PlayShortHurt), nameof(CameraGlitch.PlayLongHeal), nameof(CameraGlitch.PlayShortHeal) })
                h.Patch(AccessTools.Method(typeof(CameraGlitch), name), prefix: mute);
            h.Patch(AccessTools.Method(typeof(Inventory), nameof(Inventory.ForceUnequip)), prefix: mute);
            h.Patch(AccessTools.Method(typeof(PlayerController), nameof(PlayerController.ForceImpulse)), prefix: mute);
        }

        /// <summary>The game's Awake deletes any second avatar in singleplayer: do the same work without that check.</summary>
        static bool AwakePrefix(PlayerAvatar __instance)
        {
            if (!Is(__instance)) return true;
            var a = __instance;
            a.rb = a.GetComponent<Rigidbody>();
            a.photonView = a.GetComponent<PhotonView>();
            a.playerCollider = a.GetComponentInChildren<Collider>();
            a.playerAvatarCollision = a.GetComponent<PlayerAvatarCollision>();
            a.isLocal = false;
            GameDirector.instance.PlayerList.Add(a);
            if (EnemyDirector.instance)
                foreach (var e in EnemyDirector.instance.enemiesSpawned)
                    if (e && e.Enemy) e.Enemy.PlayerAdded(a.photonView.ViewID);
            return false;
        }

        /// <summary>A revived player gives itself its first HP; nobody does it for a dummy.</summary>
        static void RevivePostfix(PlayerAvatar __instance)
        {
            if (Is(__instance) && !__instance.isDisabled) __instance.playerHealth.Heal(1, false);
        }

        /// <summary>In singleplayer the game answers "you" for any id, so monsters would always turn to you.</summary>
        static void FromIdPostfix(int photonID, ref PlayerAvatar __result)
        {
            if (photonID < FirstViewId) return;
            foreach (var a in All)
                if (a && a.photonView && a.photonView.ViewID == photonID) { __result = a; return; }
        }

        /// <summary>Dummies can't walk to the truck: it leaves without them.</summary>
        static void TruckPostfix(ref bool __result)
        {
            if (__result || All.Count == 0) return;
            foreach (var p in GameDirector.instance.PlayerList)
                if (p && !Is(p) && !p.isDisabled && !p.RoomVolumeCheck.inTruck) return;
            __result = true;
        }

        static bool StatPrefix(string _steamID) => _steamID == null || !_steamID.StartsWith(IdPrefix, StringComparison.Ordinal);

        static void QuietHealth(PlayerHealth __instance, out bool __state) => __state = Quiet(__instance.playerAvatar);
        static void QuietAvatar(PlayerAvatar __instance, out bool __state) => __state = Quiet(__instance);
        static void QuietHit(PlayerAvatar _player, out bool __state) => __state = Quiet(_player);
        static bool Quiet(PlayerAvatar a)
        {
            if (!Is(a)) return false;
            _quiet++;
            return true;
        }
        static void QuietEnd(bool __state) { if (__state) _quiet--; }
        static bool MutePrefix() => _quiet == 0;
    }

    /// <summary>Stands in for the parts of a dummy's avatar that are switched off.</summary>
    internal sealed class Dummy : MonoBehaviour
    {
        PlayerAvatar _a;
        int _number;
        Vector3 _pos;
        Quaternion _rot;
        float _fall, _crawl;
        bool _colored;

        public void Init(PlayerAvatar a, int number, Vector3 pos, Quaternion rot)
        {
            _a = a;
            _number = number;
            _pos = pos;
            _rot = rot;
        }

        public void MoveTo(Vector3 pos)
        {
            var t = _a.tumble;
            if (t && t.isTumbling) t.TumbleSet(false, false);
            _pos = pos;
            _fall = 0f;
            _a.transform.position = pos;
            _a.playerAvatarVisuals.visualPosition = pos;
        }

        void Update()
        {
            if (!_a) { Destroy(gameObject); return; }
            if (_a.isDisabled) { _pos = _a.transform.position; return; }
            float dt = Time.deltaTime;
            _a.playerAvatarVisuals.showSelfOverrideTimer = 1f; // drawn in full, not as your own hidden body

            // Same short delay as a real death, then the head drops.
            if (_a.deadSet)
            {
                _a.deadTimer -= dt;
                if (_a.deadTimer > 0f) return;
                _a.PlayerDeathDone();
                // The game only moves a spectator off a player who just died in multiplayer.
                if (SpectateCamera.instance) SpectateCamera.instance.UpdatePlayer(_a);
                return;
            }

            if (_a.enemyVisionFreezeTimer > 0f) _a.enemyVisionFreezeTimer -= dt;
            if (_a.investigateTimer > 0f) _a.investigateTimer -= dt;
            _a.isGrounded = true;
            _a.isMoving = false;

            // A revive leaves the player crawling: stand up after a moment.
            _crawl = _a.isCrawling ? _crawl + dt : 0f;
            if (_crawl > 1.5f) _a.isCrawling = _a.isCrouching = false;

            Body(dt);
            if (_pos.y < -50f) MoveTo(Dummies.Place(_number - 1));
            Follow();

            if (!_colored && _a.playerCosmetics && !_a.playerCosmetics.firstSetup)
            {
                _colored = true;
                _a.playerCosmetics.SetupColorsAllLogic(_number * 3);
            }
        }

        void Body(float dt)
        {
            var t = _a.tumble;
            bool tumbling = t && t.isTumbling;
            _a.isTumbling = tumbling;
            if (_a.playerCollider) _a.playerCollider.enabled = !tumbling;
            if (tumbling)
            {
                _pos = t.physGrabObject.centerPoint - Vector3.up * .3f;
                _fall = 0f;
                if (t.notMovingTimer > 1f && t.tumbleOverrideTimer <= 0f && t.tumbleStunTimer <= 0f &&
                    t.physGrabObject.playerGrabbing.Count == 0 && !t.CocoonHeld()) t.TumbleRequest(false, false);
                return;
            }
            // Moved by the game itself (revive, teleport): start from there.
            if ((_a.transform.position - _pos).sqrMagnitude > .25f) _pos = _a.transform.position;
            _fall += 15f * dt;
            float step = _fall * dt;
            if (Physics.Raycast(_pos + Vector3.up * .5f, Vector3.down, out var hit, .5f + step + .02f,
                    LayerMask.GetMask("Default", "PlayerOnlyCollision"), QueryTriggerInteraction.Ignore))
            {
                _pos = hit.point;
                _fall = 0f;
            }
            else _pos += Vector3.down * step;
        }

        void Follow()
        {
            _a.transform.SetPositionAndRotation(_pos, _rot);
            _a.clientPosition = _a.clientPositionCurrent = _pos;
            _a.clientRotation = _a.clientRotationCurrent = _rot;
            var eyes = _a.PlayerVisionTarget;
            eyes.TargetPosition = _a.isCrawling ? eyes.CrawlPosition : _a.isCrouching || _a.isTumbling ? eyes.CrouchPosition : eyes.StandPosition;
            eyes.TargetRotation = _rot;
            _a.playerAvatarCollision.Scale = _a.isCrawling || _a.isCrouching ? new Vector3(1f, .25f, 1f) : Vector3.one;
            _a.localCamera.transform.SetPositionAndRotation(eyes.VisionTransform.position, _rot);
            _a.LastNavMeshPositionTimer += Time.deltaTime;
            if (NavMesh.SamplePosition(_pos, out var nav, .5f, NavMesh.AllAreas))
            {
                _a.LastNavmeshPosition = nav.position;
                _a.LastNavMeshPositionTimer = 0f;
            }
        }
    }
}
