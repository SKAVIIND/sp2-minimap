using Assets.Scripts.Flight.Cameras;
using Assets.Scripts.Input;
using HarmonyLib;
using UnityEngine;

namespace SP2Minimap
{
    [HarmonyPatch(typeof(Assets.Scripts.Flight.Cameras.InteractiveCameraController), "Rotate")]
    internal static class BlockCameraRotatePatch
    {
        private static bool Prefix()
        {
            return !Plugin.BlockGameMouse;
        }
    }

    // 鼠标悬停 UI 时，连相机 Update 也跳过：它内部会直接读 Input.mouseScrollDelta
    // （MouseWheelAlwaysZooms=true 时），PreventZoom 拦不住这条路。
    [HarmonyPatch(typeof(InteractiveCameraController), "Update", new System.Type[] { typeof(int) })]
    internal static class BlockInteractiveCameraUpdatePatch
    {
        private static bool Prefix()
        {
            return !Plugin.BlockGameMouse;
        }
    }

    [HarmonyPatch(typeof(TargetingPodCameraController), "Update", new System.Type[] { typeof(int) })]
    internal static class BlockTargetingPodUpdatePatch
    {
        private static bool Prefix()
        {
            return !Plugin.BlockGameMouse;
        }
    }

    [HarmonyPatch(typeof(CameraManagerScript), "HandleScroll")]
    internal static class BlockCameraScrollPatch
    {
        private static bool Prefix()
        {
            return !Plugin.BlockGameMouse;
        }
    }

    // Windows 下 InputWrapper 的 Harmony 补丁可能因 JIT 内联失效，
    // 这里直接关掉手动飞行输入的 Enabled。AI 的 override 不经过 Enabled，仍能正常控制。
    internal static class InputBlockFallback
    {
        private static IGameInput[] _inputs;
        private static bool[] _saved;
        private static bool _applied;
        private static bool _zoomApplied;
        private static bool _zoomSaved;
        private static GameInputs _owner;

        private static void Ensure()
        {
            GameInputs gi = GameInputs.Instance;
            if (gi == null) return;
            // 场景/飞机重建后 GameInputs 会换实例，缓存的输入对象必须重建。
            if (_inputs != null && ReferenceEquals(_owner, gi)) return;
            _owner = gi;
            _applied = false;
            // 鼠标在 UI 上时全部接管；移开后逐项恢复。owner 变化时重建，
            // 避免场景切换后残留 Enabled=false 导致键盘飞行永久失效。
            _inputs = new IGameInput[]
            {
                gi.Pitch, gi.Roll, gi.Yaw, gi.Throttle,
                gi.Trim, gi.TrimReset, gi.Flaps, gi.FlapsReset,
                gi.Brake, gi.Vtol, gi.LandingGear, gi.ToggleParkingBrake,
                gi.MaxThrottle, gi.ZeroThrottle,
                gi.Activate1, gi.Activate2, gi.Activate3, gi.Activate4,
                gi.Activate5, gi.Activate6, gi.Activate7, gi.Activate8,
                gi.ToggleActivationPanel,
                gi.FireGuns, gi.FireWeapons, gi.LaunchCountermeasures, gi.Interact,
                gi.NextTarget, gi.PreviousTarget, gi.NextWeapon, gi.PreviousWeapon,
                gi.CycleTargetingMode,
                gi.CameraLookLeftRight, gi.CameraLookUpDown, gi.CameraLookZoom,
                gi.CameraLookBack, gi.ActivateCameraLook, gi.CameraRecenter,
                gi.ToggleMouseLook, gi.ToggleMouseJoystick,
                gi.ToggleAutopilot, gi.EnterExitCraft,
                gi.NextView, gi.PreviousView, gi.ChaseView, gi.CockpitView,
            };
            _saved = new bool[_inputs.Length];
        }

        public static void Apply(bool block)
        {
            Ensure();
            if (_inputs == null) return;

            if (block != _applied)
            {
                _applied = block;
                if (block)
                {
                    for (int i = 0; i < _inputs.Length; i++)
                    {
                        if (_inputs[i] == null) continue;
                        _saved[i] = _inputs[i].Enabled;
                        _inputs[i].Enabled = false;
                    }
                }
                else
                {
                    for (int i = 0; i < _inputs.Length; i++)
                    {
                        if (_inputs[i] == null) continue;
                        _inputs[i].Enabled = _saved[i];
                    }
                }
            }

            try
            {
                if (block && !_zoomApplied)
                {
                    _zoomApplied = true;
                    _zoomSaved = Assets.Scripts.Flight.Cameras.CameraManagerScript.PreventZoom;
                    Assets.Scripts.Flight.Cameras.CameraManagerScript.PreventZoom = true;
                }
                else if (!block && _zoomApplied)
                {
                    _zoomApplied = false;
                    Assets.Scripts.Flight.Cameras.CameraManagerScript.PreventZoom = _zoomSaved;
                }
            }
            catch { }
        }
    }
}
