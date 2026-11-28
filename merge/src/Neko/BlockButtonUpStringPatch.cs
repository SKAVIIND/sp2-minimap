using System;
using Assets.Scripts.Input;
using HarmonyLib;
using SP2Minimap;

[HarmonyPatch(typeof(InputWrapper), "GetButtonUp", new Type[] { typeof(string) })]
internal static class BlockButtonUpStringPatch
{
	private static bool Prefix(ref bool __result)
	{
		if (Plugin.BlockGameActions)
		{
			__result = false;
			return false;
		}
		return true;
	}
}
