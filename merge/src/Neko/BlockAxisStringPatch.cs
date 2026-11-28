using System;
using Assets.Scripts.Input;
using HarmonyLib;
using SP2Minimap;

[HarmonyPatch(typeof(InputWrapper), "GetAxis", new Type[] { typeof(string) })]
internal static class BlockAxisStringPatch
{
	private static bool Prefix(ref float __result)
	{
		if (Plugin.BlockGameInput)
		{
			__result = 0f;
			return false;
		}
		return true;
	}
}
