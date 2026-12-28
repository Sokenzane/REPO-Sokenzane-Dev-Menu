using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.AI;

namespace DevHub
{
    internal sealed class Ghost : MonoBehaviour
    {
        static readonly string[] Rates = { "3 m/s", "6 m/s", "12 m/s", "24 m/s" };
        static int index = 1;
        public static string Speed => Rates[index];
        public static void Step(int step) => index = Math.Max(0, Math.Min(3, index + step));

        static Ghost self;
        bool active, cameraOnly, warned;
        public static bool Flying => self && self.active && !self.cameraOnly;
        public static bool Detached => self && self.active && self.cameraOnly;

        PlayerController pc;
        PlayerAvatar player;
        LevelGenerator level;
        Level map;
        int scene;
        CameraPosition view;
        CameraAim aim;
        Quaternion originalAim;
        GUIContent notice;
        float noticeUntil;
        Rigidbody body, avatarBody;
        CollisionDetectionMode detection;
        bool collisions, avatarCollisions;
        Vector3 position, home, last;
        string rawKey;
        Key key;
        static readonly List<InputKey> CameraKeys = new List<InputKey>
        {
            InputKey.Movement, InputKey.Jump, InputKey.Crouch, InputKey.Sprint, InputKey.Tumble,
            InputKey.Map, InputKey.Grab, InputKey.Interact, InputKey.Push, InputKey.Pull, InputKey.Rotate,
            InputKey.Scroll, InputKey.PushPull, InputKey.Inventory1, InputKey.Inventory2, InputKey.Inventory3,
            InputKey.ExpressionWheel, InputKey.Expression1, InputKey.Expression2, InputKey.Expression3,
            InputKey.Expression4, InputKey.Expression5, InputKey.Expression6
        };

        public static void Init(GameObject host, Harmony h)
        {
            try
            {
                void Before(Type type, string method, string prefix) =>
                    h.Patch(AccessTools.Method(type, method), prefix: new HarmonyMethod(typeof(Ghost), prefix));
                Before(typeof(PlayerController), "Update", nameof(AllowMotion));
                Before(typeof(PlayerController), "FixedUpdate", nameof(AllowMotion));
                Before(typeof(HurtCollider), "PlayerHurt", nameof(AllowHit));
                Before(typeof(PlayerTumble), "TumbleSet", nameof(BeforeTumble));
                Before(typeof(PlayerTumble), "TumbleSetRPC", nameof(BeforeTumble));
                Before(typeof(PlayerAvatar), "PlayerDeathRPC", nameof(BeforeDisable));
                Before(typeof(PlayerAvatar), "OnDisable", nameof(BeforeDisable));
                h.Patch(AccessTools.Method(typeof(PlayerCollisionGrounded), "Update"),
                    postfix: new HarmonyMethod(typeof(Ghost), nameof(AfterGroundCheck)));
                self = host.AddComponent<Ghost>();
            }
            catch (Exception e) { Plugin.Log.LogWarning($"Flight unavailable: {e}"); }
        }

        // Skip the controller's repeated collider/kinematic writes and jump processing.
        // Camera aim, the grabber, avatar replication and other components keep running.
        static bool AllowMotion(PlayerController __instance) => !self || !self.active || __instance != self.pc;
        static bool AllowHit(HurtCollider __instance, PlayerAvatar _player) =>
            !Flying || _player != self.player || !(__instance.deathPit || __instance.playerKill);
        static void BeforeTumble(PlayerTumble __instance, bool _isTumbling)
        {
            if (_isTumbling && self && self.active && self.player && __instance == self.player.tumble) self.Stop();
        }
        static void BeforeDisable(PlayerAvatar __instance)
        {
            if (self && self.active && __instance == self.player) self.Stop();
        }

        static bool Ready(PlayerController p, PlayerAvatar a) =>
            p && p.isActiveAndEnabled && a && a.isActiveAndEnabled && a.isLocal && p.playerAvatarScript == a &&
            !a.deadSet && !a.isDisabled && !a.isTumbling && a.tumble && !a.tumble.isTumbling &&
            p.rb && a.rb && p.CollisionController && p.CollisionGrounded && p.col is CapsuleCollider && CameraAim.Instance &&
            InputManager.instance && LevelGenerator.Instance && LevelGenerator.Instance.Generated &&
            GameDirector.instance && GameDirector.instance.currentState == GameDirector.gameState.Main &&
            RunManager.instance && !SemiFunc.MenuLevel() && !ItemVehicle.GetVehicleForPlayer(a);

        public static string Blocked(bool camera)
        {
            if (camera ? Detached : Flying) return null;
            if (!GameManager.instance) return Lang.T("Start a game first.", "Lance une partie.");
            if (!self) return Lang.T("Flight unavailable.", "Vol indisponible.");
            if (!camera && !SemiFunc.IsMasterClientOrSingleplayer()) return Lang.T("Host or solo only.", "Hôte ou solo seulement.");
            if (self.active) return Lang.T("Turn off the other mode first.", "Coupe d’abord l’autre mode.");
            var p = PlayerController.instance;
            var a = PlayerAvatar.instance;
            if (!Ready(p, a) || p.rb.isKinematic || !p.col.enabled || p.kinematicTimer > 0 ||
                !p.CollisionController.Grounded || p.Crouching || p.Crawling || p.Sliding || a.isCrouching || a.isCrawling || a.isSliding)
                return Lang.T("Stand on the ground first.", "Tiens-toi debout au sol.");
            if (camera && (!CameraPosition.instance || CameraPosition.instance.overridePositionActive || !a.physGrabber || a.physGrabber.grabbed))
                return Lang.T("Release your grab and return to first person.", "Lâche prise et reviens en vue subjective.");
            if (!camera && !self.Prepare(p, a))
                return Lang.T("Stand on clear, solid ground.", "Place-toi sur un sol stable et dégagé.");
            return null;
        }

        public static void Toggle(bool camera)
        {
            if (!self) return;
            try
            {
                if (camera ? Detached : Flying) { self.Stop(true); return; }
                string reason = Blocked(camera);
                if (reason != null)
                {
                    self.notice = new GUIContent(reason);
                    self.noticeUntil = Time.unscaledTime + 2f;
                    return;
                }
                self.StartFlight(camera);
            }
            catch (Exception e) { self.Fail(e); }
        }

        void StartFlight(bool camera)
        {
            pc = PlayerController.instance;
            player = PlayerAvatar.instance;
            level = LevelGenerator.Instance;
            map = RunManager.instance.levelCurrent;
            scene = pc.gameObject.scene.handle;
            view = CameraPosition.instance;
            body = pc.rb;
            avatarBody = player.rb;
            detection = body.collisionDetectionMode;
            collisions = body.detectCollisions;
            avatarCollisions = avatarBody.detectCollisions;
            cameraOnly = camera;
            notice = null;
            aim = CameraAim.Instance;
            position = camera ? BehindHead(view.transform.position) : body.position;
            originalAim = aim.transform.localRotation;
            active = true;
            ClearMovement();
            ResetSensor(pc.CollisionGrounded);
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
            if (!camera)
            {
                pc.col.enabled = false;
                body.detectCollisions = avatarBody.detectCollisions = false;
            }
            else CameraTick();
            ResetFall();
            hint = null;
        }

        /// <summary>Outside the player's own model, on this side of any wall. Straight up when there is no room behind.</summary>
        Vector3 BehindHead(Vector3 head)
        {
            var back = Quaternion.Euler(0, aim.transform.eulerAngles.y, 0) * new Vector3(0, .4f, -1.2f);
            float room = Room(head, back);
            return room >= .5f ? head + back.normalized * room : head + Vector3.up * Room(head, Vector3.up);
        }

        /// <summary>Free distance along this move, a little short of the first thing that isn't the player.</summary>
        float Room(Vector3 from, Vector3 move)
        {
            float free = move.magnitude;
            int n = Physics.RaycastNonAlloc(from, move, rays, free + .2f, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!Own(rays[i].collider)) free = Mathf.Min(free, rays[i].distance - .2f);
            return Mathf.Max(0, free);
        }

        static Vector3 Motion(Quaternion aim, float x, float y, bool up, bool down, bool sprint, int speed)
        {
            Vector3 direction = aim * new Vector3(x, 0, y) + Vector3.up * ((up ? 1 : 0) - (down ? 1 : 0));
            return Vector3.ClampMagnitude(direction, 1f) * ((3 << speed) * (sprint ? 2 : 1));
        }

        static bool Menu => MenuManager.instance && MenuManager.instance.currentMenuPage;
        void Update()
        {
            try
            {
                if (!ModConfig.Enabled.Value) { notice = null; Stop(true); return; }
                if (rawKey != ModConfig.GhostKey.Value)
                    key = KeyChoices.Parse(rawKey = ModConfig.GhostKey.Value, Key.F2);
                var kb = Keyboard.current;
                if (kb != null && kb[key].wasPressedThisFrame && !HubMenu.IsOpen && !Menu &&
                    SemiFunc.NoTextInputsActive() && rawKey != ModConfig.HubKey.Value && rawKey != ModConfig.ToolsKey.Value)
                    Toggle(false);
                if (!active) return;
                if (!SameLevel() || !Ready(pc, player) || (cameraOnly ? !view || view != CameraPosition.instance :
                    !SemiFunc.IsMasterClientOrSingleplayer())) { Stop(); return; }

                var input = InputManager.instance;
                if (!Menu && !HubMenu.IsOpen && SemiFunc.NoTextInputsActive())
                {
                    bool Held(InputKey k) => cameraOnly ? input.KeyHold(k, true) : SemiFunc.InputHold(k);
                    position += Motion(CameraAim.Instance.transform.rotation,
                        cameraOnly ? input.GetMovementX(true) : SemiFunc.InputMovementX(),
                        cameraOnly ? input.GetMovementY(true) : SemiFunc.InputMovementY(),
                        Held(InputKey.Jump), Held(InputKey.Crouch), Held(InputKey.Sprint), index) * Time.deltaTime;
                }
                if (cameraOnly) CameraTick();
                else
                {
                    // Stay above the game's mandatory truck rescue at y < -100.
                    position.y = Mathf.Max(position.y, -95f);
                    body.position = position;
                    pc.transform.position = position;
                    pc.transform.rotation = Quaternion.Euler(0, CameraAim.Instance.transform.eulerAngles.y, 0);
                    if (Landing(position, .35f, out var safe)) last = safe;
                }
                ResetFall();
            }
            catch (Exception e) { Fail(e); }
        }

        void CameraTick()
        {
            InputManager.instance.DisableControlsSpecific(.1f, CameraKeys);
            player.playerAvatarVisuals.ShowSelfOverride();
            view.OverridePosition(position);
        }

        void ClearMovement()
        {
            pc.sprinting = pc.moving = pc.Sliding = pc.toggleSprint = pc.toggleCrouch = false;
            pc.CanInteract = !pc.Crouching;
            pc.ChangeState();
            // FixedUpdate compares these against the last state sent to the avatar.
            pc.previousSprintingState = pc.sprinting;
            pc.previousMovingState = pc.moving;
            pc.previousSlidingState = pc.Sliding;
            pc.previousCrouchingState = pc.Crouching;
            pc.previousCrawlingState = pc.Crawling;
        }

        static void AfterGroundCheck(PlayerCollisionGrounded __instance)
        {
            if (!self || !self.active || !self.pc || __instance != self.pc.CollisionGrounded) return;
            try { ResetSensor(__instance); }
            catch (Exception e) { self.Fail(e); }
        }

        static void ResetSensor(PlayerCollisionGrounded sensor)
        {
            sensor.ColliderRadiusScaleTimer = 0;
            if (sensor.Collider && sensor.Collider.radius != sensor.ColliderRadiusDefault)
                sensor.Collider.radius = sensor.ColliderRadiusDefault;
        }

        void ResetFall()
        {
            pc.CollisionController.OverrideDisableFalling();
            pc.CollisionController.ResetFalling();
            pc.CanLand = false;
            pc.landCooldown = .3f;
            pc.JumpInputBuffer = 0;
            pc.JumpImpulse = false;
            pc.VelocityImpulse = pc.VelocityRelativeNew = pc.VelocityRelative = Vector3.zero;
            pc.InputDirection = pc.InputDirectionRaw = Vector3.zero;
        }

        bool SameLevel() => level && level == LevelGenerator.Instance && level.Generated &&
            RunManager.instance && map == RunManager.instance.levelCurrent &&
            pc && pc == PlayerController.instance && player && player == PlayerAvatar.instance &&
            pc.playerAvatarScript == player && pc.gameObject.scene.handle == scene;

        void OnDisable() => Stop();
        void Fail(Exception e)
        {
            Stop();
            if (warned) return;
            warned = true;
            Plugin.Log.LogWarning($"Flight stopped: {e}");
        }

        void Stop(bool normal = false)
        {
            if (!active) return;
            active = false;
            try
            {
                if (cameraOnly)
                {
                    if (InputManager.instance && InputManager.instance.disableControlsIncludeList == CameraKeys)
                        InputManager.instance.DisableControlsSpecific(0f, CameraKeys);
                    if (view && view == CameraPosition.instance && player && player == PlayerAvatar.instance && pc && pc == PlayerController.instance)
                        view.OverridePosition(Vector3.zero, 0f);
                    if (normal && SameLevel() && Ready(pc, player) && aim && aim == CameraAim.Instance)
                        aim.SetPlayerAim(originalAim, true);
                }
                else if (SameLevel() && body)
                {
                    Vector3 target = last;
                    try { target = ExitPoint(); }
                    finally
                    {
                        pc.transform.position = body.position = target;
                        player.transform.position = target;
                        if (avatarBody) avatarBody.position = target;
                    }
                }
            }
            catch (Exception e) { Fail(e); }
            finally
            {
                try
                {
                    if (body)
                    {
                        body.isKinematic = false;
                        body.collisionDetectionMode = detection;
                        if (!cameraOnly) body.detectCollisions = collisions;
                        body.linearVelocity = body.angularVelocity = Vector3.zero;
                    }
                    if (!cameraOnly && avatarBody) avatarBody.detectCollisions = avatarCollisions;
                    if (!cameraOnly && pc && pc.col) pc.col.enabled = true;
                    if (pc && pc.CollisionGrounded) ResetSensor(pc.CollisionGrounded);
                    if (pc && pc.CollisionController) ResetFall();
                    if (SameLevel()) ClearMovement();
                }
                catch (Exception e) { Fail(e); }
            }
        }

        readonly Collider[] overlaps = new Collider[96];
        readonly RaycastHit[] rays = new RaycastHit[64];
        static readonly Vector3[] Edges = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        static readonly int Rooms = LayerMask.GetMask("RoomVolume");
        int solids;
        Vector3 feetOffset;
        float radius, height;

        bool useNav;
        Vector3 navHome;
        NavMeshPath path;

        bool Prepare(PlayerController p, PlayerAvatar a)
        {
            pc = p;
            player = a;
            var capsule = (CapsuleCollider)p.col;
            SemiFunc.CapsuleColliderGetWorldPoints(capsule, capsule.transform.position, out var top, out var bottom, out radius);
            feetOffset = bottom - Vector3.up * radius - p.transform.position;
            height = top.y - bottom.y + 2 * radius;
            solids = SemiFunc.LayerMaskGetShouldHits() | LayerMask.GetMask("PlayerOnlyCollision");
            for (int i = 0; i < 32; i++)
                if (!Physics.GetIgnoreLayerCollision(capsule.gameObject.layer, i)) solids |= 1 << i;
            if (p.CollisionGrounded.physRiding || p.CollisionGrounded.onPhysObject) return false;
            var here = p.rb.position;
            if (!Floor(here + feetOffset + Vector3.up * .2f, .5f, out var floor, out bool solid)) return false;
            useNav = NavMesh.SamplePosition(floor, out var sample, .5f, -1);
            navHome = sample.position;
            // Trust the game's standing position even at a narrow edge or outside a room volume.
            if (!solid || !ClearLanding(floor, out home)) home = here;
            last = home;
            return true;
        }

        static bool InRig(Transform child, Transform root) =>
            child.IsChildOf(root.parent ? root.parent : root);

        bool Own(Collider c) => InRig(c.transform, pc.transform) || InRig(c.transform, player.transform);

        bool Floor(Vector3 from, float distance, out Vector3 floor, out bool fixedFloor)
        {
            fixedFloor = false;
            floor = default;
            int n = Physics.RaycastNonAlloc(from, Vector3.down, rays, distance, solids, QueryTriggerInteraction.Ignore);
            if (n == rays.Length) return false;
            int first = -1;
            for (int i = 0; i < n; i++)
                if (!Own(rays[i].collider) && (first < 0 || rays[i].distance < rays[first].distance)) first = i;
            if (first < 0) return false;
            var hit = rays[first];
            floor = hit.point;
            fixedFloor = hit.normal.y >= .85f && !hit.rigidbody && !hit.collider.GetComponentInParent<PhysGrabObject>();
            return true;
        }

        bool Landing(Vector3 origin, float distance, out Vector3 result)
        {
            result = default;
            var from = origin + feetOffset + Vector3.up * .2f;
            float limit = from.y - distance;
            // Recast below rejected surfaces, including roofs sharing a mesh with the floor.
            for (int i = 0; i < 64 && from.y > limit; i++)
            {
                if (!Floor(from, from.y - limit, out var floor, out bool solid) || floor.y < -94f) break;
                if (solid && ClearLanding(floor, out result)) return true;
                if (!useNav) break;
                from = floor - Vector3.up * .02f;
            }
            return false;
        }

        static bool NearMesh(Vector3 delta, float horizontal) =>
            Math.Abs(delta.y) <= .18f && delta.x * delta.x + delta.z * delta.z <= horizontal * horizontal;

        bool Walkable(Vector3 floor)
        {
            if (!useNav) return true;
            if (!NavMesh.SamplePosition(floor, out var hit, .5f, -1)) return false;
            var delta = hit.position - floor;
            // A closed door can split a valid room off from home.
            if (NearMesh(delta, .30f)) return true;
            if (!NearMesh(delta, .50f)) return false;
            path ??= new NavMeshPath();
            return NavMesh.CalculatePath(navHome, hit.position, -1, path) &&
                path.status == NavMeshPathStatus.PathComplete;
        }

        bool ClearLanding(Vector3 floor, out Vector3 result)
        {
            result = default;
            if (floor.y < -94f || !Walkable(floor) ||
                !Physics.CheckSphere(floor + Vector3.up * .15f, .025f, Rooms, QueryTriggerInteraction.Collide)) return false;
            foreach (var edge in Edges)
                if (!Floor(floor + edge * (.7f * radius) + Vector3.up * .16f, .32f, out _, out bool solid) || !solid) return false;

            var feet = floor + Vector3.up * .055f;
            int n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * radius, feet + Vector3.up * (height - radius),
                radius + .01f, overlaps, ~0, QueryTriggerInteraction.Collide);
            if (n == overlaps.Length) return false;
            for (int i = 0; i < n; i++)
            {
                var c = overlaps[i];
                if (Own(c)) continue;
                if ((!c.isTrigger && (solids & (1 << c.gameObject.layer)) != 0) ||
                    c.GetComponentInParent<HurtCollider>() || c.GetComponentInParent<DeathPitForce>()) return false;
            }
            result = feet - feetOffset;
            return true;
        }

        bool Nearby(Vector3 center, out Vector3 result)
        {
            if (Landing(center, 512f, out result)) return true;
            for (int ring = 1; ring <= 5; ring++)
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 6;
                    var offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (.5f * ring);
                    if (Landing(center + offset, 512f, out result)) return true;
                }
            return false;
        }

        Vector3 ExitPoint()
        {
            if (Nearby(position, out var target) || Nearby(last, out target) || Nearby(home, out target)) return target;
            if (TruckSafetySpawnPoint.instance && Nearby(TruckSafetySpawnPoint.instance.transform.position, out target)) return target;
            // A door or prop may now occupy both remembered spots.
            if (level.LevelPathPoints != null)
                foreach (var point in level.LevelPathPoints)
                    if (point && Landing(point.transform.position + Vector3.up, 4f, out target)) return target;
            return last;
        }

        GUIContent hint;
        string shortcut;
        bool french;
        InputModes mode;
        void OnGUI()
        {
            if (!ModConfig.Enabled.Value || HubMenu.IsOpen || Event.current.type != EventType.Repaint) return;
            try
            {
                if (notice != null && Time.unscaledTime >= noticeUntil) notice = null;
                if (!active && notice == null) return;
                if (Menu) { hint = null; return; }
                if (notice != null) { TestTools.FlightPanel(notice); return; }
                var keyName = cameraOnly ? ModConfig.HubKey.Value : ModConfig.GhostKey.Value;
                if (hint == null || french != Lang.French || mode != SemiFunc.InputMode() || shortcut != keyName)
                {
                    french = Lang.French;
                    mode = SemiFunc.InputMode();
                    shortcut = keyName;
                    string Binding(InputKey k) => InputManager.instance.InputDisplayGet(k, KeyType.InputKey, default);
                    string Move(MovementDirection d) => InputManager.instance.InputDisplayGet(InputKey.Movement, KeyType.MovementKey, d);
                    string move = mode == InputModes.Gamepad ? Binding(InputKey.Movement) :
                        $"{Move(MovementDirection.Up)} {Move(MovementDirection.Left)} {Move(MovementDirection.Down)} {Move(MovementDirection.Right)}";
                    string title = cameraOnly ? Lang.T("Free camera", "Caméra libre") : Lang.T("Ghost", "Fantôme");
                    hint = new GUIContent($"{title} [{shortcut}]    {move}    {Binding(InputKey.Jump)} {Lang.T("up", "monter")}    " +
                        $"{Binding(InputKey.Crouch)} {Lang.T("down", "descendre")}    {Binding(InputKey.Sprint)} {Lang.T("faster", "accélérer")}");
                }
                TestTools.FlightPanel(hint);
            }
            catch (Exception e) { Fail(e); }
        }
    }
}
