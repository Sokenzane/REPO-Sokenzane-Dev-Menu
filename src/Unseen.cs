using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;

namespace DevHub
{
    /// <summary>
    /// The part of "Untargetable" the game's own no-vision list doesn't cover. That list only blinds the
    /// monsters that hunt by sight: several others pick the nearest or a random player, answer to being touched
    /// or grabbed, or keep the target they already have. Here they treat you like a player who is out of the
    /// game, a case every monster already handles. Patched the first time the tool is turned on, never before.
    /// </summary>
    internal static class Unseen
    {
        static Harmony _harmony;
        static bool _patched;

        // Not about who to hunt (distance, culling, network copies), or already handled by the no-vision list.
        static readonly HashSet<string> Skipped = new HashSet<string>
        {
            nameof(Enemy), nameof(EnemyParent), nameof(EnemyOnScreen), nameof(EnemyPlayerDistance), nameof(EnemyPlayerRoom),
            nameof(EnemyVision), nameof(EnemySnatcher), nameof(EnemyStateRoaming), nameof(EnemyStateSneak), nameof(EnemyStateChaseBegin),
        };

        static readonly FieldInfo IsDisabled = AccessTools.Field(typeof(PlayerAvatar), nameof(PlayerAvatar.isDisabled));

        /// <summary>The game's player searches, and ours that leave you out.</summary>
        static readonly Dictionary<MethodInfo, MethodInfo> Searches = new[]
        {
            nameof(SemiFunc.PlayerGetAllPlayerAvatarWithinRange), nameof(SemiFunc.PlayerGetAllPlayerAvatarWithinRangeAndVision),
            nameof(SemiFunc.PlayerGetNearestPlayerAvatarWithinRange), nameof(SemiFunc.PlayerVisionCheck), nameof(SemiFunc.PlayerVisionCheckPosition),
        }.ToDictionary(n => AccessTools.Method(typeof(SemiFunc), n), n => AccessTools.Method(typeof(Unseen), n));

        public static void Init(Harmony h) => _harmony = h;

        static bool Hidden(PlayerAvatar a) =>
            TestTools.Untargetable && a is object && ReferenceEquals(a, PlayerAvatar.instance) && SemiFunc.IsMasterClientOrSingleplayer();

        /// <summary>Your steps, landings and voice: the game's own timers keep them from calling monsters.</summary>
        public static void Hush(PlayerAvatar me)
        {
            me.investigateTimer = Mathf.Max(me.investigateTimer, .25f);
            if (me.voiceChat) me.voiceChat.investigateTimer = Mathf.Max(me.voiceChat.investigateTimer, .25f);
        }

        public static void Patch()
        {
            if (_patched) return;
            _patched = true;
            int done = 0;
            void Try(MethodBase m, string prefix, string transpiler)
            {
                try
                {
                    if (m == null) throw new MissingMethodException(prefix ?? transpiler);
                    _harmony.Patch(m, prefix == null ? null : new HarmonyMethod(typeof(Unseen), prefix),
                        transpiler: transpiler == null ? null : new HarmonyMethod(typeof(Unseen), transpiler));
                    done++;
                }
                catch (Exception e) { Plugin.Log.LogWarning($"Untargetable: {m?.DeclaringType?.Name}.{m?.Name} left as is: {e.Message}"); }
            }
            Try(AccessTools.Method(typeof(EnemyVision), nameof(EnemyVision.VisionTrigger)), nameof(SightPrefix), null);
            Try(AccessTools.Method(typeof(EnemyHeadGrabber), nameof(EnemyHeadGrabber.Update)), nameof(HeadGrabberPrefix), null);
            foreach (var m in Methods(typeof(EnemyRigidbody)).Where(m => Mentions(m, TouchTokens))) Try(m, null, nameof(TouchTranspiler));
            foreach (var m in Hunters()) Try(m, null, nameof(HuntTranspiler));
            Plugin.Log.LogInfo($"Untargetable: {done} monster methods patched.");
        }

        // =====================================================================
        //  Finding the methods
        // =====================================================================

        static readonly HashSet<int> HuntTokens = new HashSet<int>(Searches.Keys.Select(m => m.MetadataToken)) { IsDisabled.MetadataToken };
        static readonly HashSet<int> TouchTokens = new HashSet<int>(
            new[] { nameof(EnemyRigidbody.onTouchPlayer), nameof(EnemyRigidbody.onTouchPlayerGrabbedObject), nameof(EnemyRigidbody.onGrabbed) }
                .Select(n => AccessTools.Field(typeof(EnemyRigidbody), n).MetadataToken));

        internal static IEnumerable<MethodBase> Hunters()
        {
            foreach (var type in AccessTools.GetTypesFromAssembly(typeof(Enemy).Assembly))
            {
                var top = type;
                while (top.DeclaringType != null) top = top.DeclaringType;
                if (!top.Name.StartsWith("Enemy", StringComparison.Ordinal) || Skipped.Contains(top.Name) || type.ContainsGenericParameters) continue;
                foreach (var m in Methods(type))
                    // This one measures how far everyone is, dead heads included.
                    if (Mentions(m, HuntTokens) && m.Name != nameof(EnemyBirthdayBoy.CheckIfPlayersNearbyPop)) yield return m;
            }
        }

        static IEnumerable<MethodBase> Methods(Type t) => AccessTools.GetDeclaredMethods(t).Where(m => !m.IsAbstract && !m.ContainsGenericParameters);

        /// <summary>Quick look at the raw code. A false match is harmless: the transpilers check for real.</summary>
        static bool Mentions(MethodBase m, HashSet<int> tokens)
        {
            var il = m.GetMethodBody()?.GetILAsByteArray();
            if (il == null) return false;
            for (int i = 1; i + 4 <= il.Length; i++)
                if (tokens.Contains(BitConverter.ToInt32(il, i))) return true;
            return false;
        }

        // =====================================================================
        //  Patches
        // =====================================================================

        static IEnumerable<CodeInstruction> HuntTranspiler(IEnumerable<CodeInstruction> code, MethodBase original)
        {
            // This monster hunts the heads of disabled players: it drops you in HeadGrabberPrefix instead.
            bool heads = original.DeclaringType == typeof(EnemyHeadGrabber);
            var gone = AccessTools.Method(typeof(Unseen), nameof(Gone));
            foreach (var c in code)
            {
                if (!heads && c.opcode == OpCodes.Ldfld && Equals(c.operand, IsDisabled)) { c.opcode = OpCodes.Call; c.operand = gone; }
                else if (c.operand is MethodInfo m && Searches.TryGetValue(m, out var ours)) c.operand = ours;
                yield return c;
            }
        }

        public static bool Gone(PlayerAvatar a) => a.isDisabled || Hidden(a);

        public static List<PlayerAvatar> PlayerGetAllPlayerAvatarWithinRange(float range, Vector3 position, bool doRaycastCheck, LayerMask layerMask)
        {
            var list = SemiFunc.PlayerGetAllPlayerAvatarWithinRange(range, position, doRaycastCheck, layerMask);
            list.RemoveAll(Hidden);
            return list;
        }

        public static List<PlayerAvatar> PlayerGetAllPlayerAvatarWithinRangeAndVision(float range, Vector3 position, PhysGrabObject _thisPhysGrabObject)
        {
            var list = SemiFunc.PlayerGetAllPlayerAvatarWithinRangeAndVision(range, position, _thisPhysGrabObject);
            list.RemoveAll(Hidden);
            return list;
        }

        public static PlayerAvatar PlayerGetNearestPlayerAvatarWithinRange(float range, Vector3 position, bool doRaycastCheck, LayerMask layerMask)
        {
            var found = SemiFunc.PlayerGetNearestPlayerAvatarWithinRange(range, position, doRaycastCheck, layerMask);
            if (!Hidden(found)) return found;
            return PlayerGetAllPlayerAvatarWithinRange(range, position, doRaycastCheck, layerMask)
                .OrderBy(a => Vector3.Distance(position, a.PlayerVisionTarget.VisionTransform.position)).FirstOrDefault();
        }

        public static bool PlayerVisionCheck(Vector3 _position, float _range, PlayerAvatar _player, bool _previouslySeen) =>
            !Hidden(_player) && SemiFunc.PlayerVisionCheck(_position, _range, _player, _previouslySeen);

        public static bool PlayerVisionCheckPosition(Vector3 _startPosition, Vector3 _endPosition, float _range, PlayerAvatar _player, bool _previouslySeen) =>
            !Hidden(_player) && SemiFunc.PlayerVisionCheckPosition(_startPosition, _endPosition, _range, _player, _previouslySeen);

        /// <summary>Touching or grabbing a monster, or bumping it with what you carry, doesn't give you away.</summary>
        static IEnumerable<CodeInstruction> TouchTranspiler(IEnumerable<CodeInstruction> code)
        {
            var invoke = AccessTools.Method(typeof(UnityEvent), nameof(UnityEvent.Invoke));
            foreach (var c in code)
            {
                if (!(c.operand is MethodInfo m) || m != invoke) { yield return c; continue; }
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Unseen), nameof(Touch)));
            }
        }

        public static void Touch(UnityEvent e, EnemyRigidbody body)
        {
            var by = ReferenceEquals(e, body.onTouchPlayer) ? body.onTouchPlayerAvatar
                : ReferenceEquals(e, body.onGrabbed) ? body.onGrabbedPlayerAvatar
                : ReferenceEquals(e, body.onTouchPlayerGrabbedObject) ? body.onTouchPlayerGrabbedObjectAvatar : null;
            if (!Hidden(by)) e.Invoke();
        }

        static bool SightPrefix(EnemyVision __instance, int playerID, PlayerAvatar player)
        {
            if (!Hidden(player)) return true;
            __instance.VisionTriggered[playerID] = false;
            __instance.VisionsTriggered[playerID] = 0;
            return false;
        }

        static void HeadGrabberPrefix(EnemyHeadGrabber __instance)
        {
            if (Hidden(__instance.playerTarget)) __instance.playerTarget = null;
        }
    }
}
