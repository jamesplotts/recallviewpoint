using System;
using System.Collections.Generic;
using Cameras;
using HarmonyLib;
using Helpers;
using Model;
using UI.Common;
using UnityEngine;

namespace RecallViewpoint
{
    // The views the camera jumped away from, newest last.
    internal static class Viewpoints
    {
        private const int Keep = 20;
        // One jump often goes through several of the patched methods (Follow calls ZoomToCar, which
        // calls the strategy camera's JumpToCar; the map's jump finishes a moment later): count them once.
        private const float SameJump = 1.5f;
        // Ignore the camera being placed while a game loads.
        private const float Settle = 5f;

        private abstract class View
        {
            public abstract bool Restore(CameraSelector cs);
            public abstract bool Same(View other);
        }

        private sealed class Strategy : View
        {
            public StrategyCameraState State;

            public override bool Restore(CameraSelector cs)
            {
                Select(cs, CameraSelector.CameraIdentifier.Strategy);
                return cs.strategyCamera.Restore(State);
            }

            public override bool Same(View other) => other is Strategy s
                && s.State.FollowCarId == State.FollowCarId
                && (!string.IsNullOrEmpty(State.FollowCarId) || Vector3.Distance(s.State.GamePosition, State.GamePosition) < 5f);
        }

        private sealed class OnFoot : View
        {
            public Vector3 GamePosition;
            public Quaternion Rotation;

            public override bool Restore(CameraSelector cs)
            {
                cs.JumpCharacterTo(new JumpTarget(GamePosition, Rotation));
                return true;
            }

            public override bool Same(View other) => other is OnFoot f && Vector3.Distance(f.GamePosition, GamePosition) < 2f;
        }

        private static readonly List<View> _views = new List<View>();
        private static CameraSelector _for;
        private static float _since, _lastPush = -100f;
        private static bool _recalling;

        public static int Count => _views.Count;

        // Before a jump: remember where the camera is now.
        public static void BeforeJump()
        {
            if (_recalling)
                return;
            try
            {
                CameraSelector cs = CameraSelector.shared;
                if (cs == null || !Current(cs))
                    return;
                if (Time.realtimeSinceStartup - _since < Settle || Time.realtimeSinceStartup - _lastPush < SameJump)
                    return;
                View view = Capture(cs);
                if (view == null)
                    return;
                _lastPush = Time.realtimeSinceStartup;
                if (_views.Count > 0 && _views[_views.Count - 1].Same(view))
                    return;
                _views.Add(view);
                if (_views.Count > Keep)
                    _views.RemoveAt(0);
            }
            catch (Exception ex)
            {
                ModEntry.Log?.Warning("RecallViewpoint: couldn't remember the view: " + ex.Message);
            }
        }

        // Ctrl+B: back to the last view remembered.
        public static void Recall()
        {
            CameraSelector cs = CameraSelector.shared;
            if (cs == null || !Current(cs))
                return;
            _recalling = true;
            try
            {
                while (_views.Count > 0)
                {
                    View view = _views[_views.Count - 1];
                    _views.RemoveAt(_views.Count - 1);
                    // A followed car that's gone off the railroad can't be gone back to; try the one before.
                    if (view.Restore(cs))
                    {
                        Jumped(cs);
                        Toast.Present(_views.Count == 0 ? "Back to the previous view" : $"Back to the previous view ({_views.Count} more)");
                        return;
                    }
                }
                Toast.Present("No earlier view to go back to");
            }
            catch (Exception ex)
            {
                ModEntry.Log?.Warning("RecallViewpoint: couldn't go back: " + ex.Message);
            }
            finally
            {
                _recalling = false;
            }
        }

        // A new game (or the same one reloaded) has a new camera: forget the old one's views.
        private static bool Current(CameraSelector cs)
        {
            if (_for != cs)
            {
                _for = cs;
                _views.Clear();
                _since = Time.realtimeSinceStartup;
            }
            return true;
        }

        private static View Capture(CameraSelector cs)
        {
            switch (cs.CurrentCameraIdentifier)
            {
                case CameraSelector.CameraIdentifier.Strategy:
                    return new Strategy { State = cs.strategyCamera.CaptureState() };
                case CameraSelector.CameraIdentifier.FirstPerson:
                    Camera cam = Camera.main;
                    return new OnFoot
                    {
                        GamePosition = WorldTransformer.WorldToGame(cs.CurrentCameraGroundPosition),
                        Rotation = Quaternion.Euler(0f, cam != null ? cam.transform.eulerAngles.y : 0f, 0f),
                    };
                default:
                    // Fly or dispatcher: come back to the spot below it in the tracking camera, as it's set now.
                    StrategyCameraState s = cs.strategyCamera.CaptureState();
                    return new Strategy { State = new StrategyCameraState(WorldTransformer.WorldToGame(cs.CurrentCameraGroundPosition), null, s.Distance, s.AngleX, s.AngleY) };
            }
        }

        private static void Select(CameraSelector cs, CameraSelector.CameraIdentifier id) =>
            AccessTools.Method(typeof(CameraSelector), "SelectCamera").Invoke(cs, new object[] { id });

        // What the game does after its own jumps: move the world origin and load the map tiles there.
        private static void Jumped(CameraSelector cs) =>
            AccessTools.Method(typeof(CameraSelector), "CameraJumped").Invoke(cs, null);
    }

    // Every way the camera is sent somewhere: the Follow buttons, the map, links, search, other mods.
    [HarmonyPatch(typeof(CameraSelector), nameof(CameraSelector.FollowCar))]
    internal static class FollowCarPatch
    {
        private static void Prefix() => Viewpoints.BeforeJump();
    }

    [HarmonyPatch(typeof(CameraSelector), nameof(CameraSelector.ZoomToCar))]
    internal static class ZoomToCarPatch
    {
        // select: false is the game placing the camera on a car as a save loads.
        private static void Prefix(bool select)
        {
            if (select)
                Viewpoints.BeforeJump();
        }
    }

    [HarmonyPatch(typeof(CameraSelector), nameof(CameraSelector.ZoomToPoint))]
    internal static class ZoomToPointPatch
    {
        private static void Prefix() => Viewpoints.BeforeJump();
    }

    [HarmonyPatch(typeof(CameraSelector), nameof(CameraSelector.ZoomToTransform))]
    internal static class ZoomToTransformPatch
    {
        private static void Prefix() => Viewpoints.BeforeJump();
    }

    [HarmonyPatch(typeof(CameraSelector), nameof(CameraSelector.JumpToPoint))]
    internal static class JumpToPointPatch
    {
        private static void Prefix() => Viewpoints.BeforeJump();
    }

    [HarmonyPatch(typeof(CameraSelector), nameof(CameraSelector.JumpTo))]
    internal static class JumpToIndustryPatch
    {
        private static void Prefix() => Viewpoints.BeforeJump();
    }

    // Mods that move the tracking camera directly.
    [HarmonyPatch(typeof(StrategyCameraController), nameof(StrategyCameraController.JumpToCar))]
    internal static class StrategyJumpToCarPatch
    {
        private static void Prefix() => Viewpoints.BeforeJump();
    }
}
