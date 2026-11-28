using Assets.Scripts.Input;
using HarmonyLib;
using SP2Minimap;
using UnityEngine;

[HarmonyPatch(typeof(InputWrapper), "GetMouseAsJoystickAxis")]
internal static class BlockMouseJoystickPatch
{
	private static bool Prefix(ref Vector2 __result)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		if (Plugin.BlockGameMouse)
		{
			__result = Vector2.zero;
			return false;
		}
		return true;
	}
}
