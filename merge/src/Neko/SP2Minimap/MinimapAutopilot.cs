using System;
using Assets.Scripts.Flight.AI;
using Assets.Scripts.Flight.AI.ControlFunctions;
using Assets.Scripts.Flight.AI.ControlSystems;
using UnityEngine;

namespace SP2Minimap;

public class MinimapAutopilot : AiControlSystem
{
	public override void Initialize(AiControlledAircraftScript aiControlledAircraft)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Expected Obj, but got Unknown
		((AiControlSystem)this).Initialize(aiControlledAircraft);
		AiCfFlyToLocation val = new AiCfFlyToLocation();
		((AiControlFunction)val).Initialize((AiControlSystem)(object)this);
		base._currentControlFunction = (AiControlFunction)(object)val;
	}

	public override void OnUpdate()
	{
	}

	public override void OnLateUpdate()
	{
	}

	public override void OnFixedUpdate()
	{
	}

	public override void OnFirstFrameLateUpdate()
	{
	}

	public override void OnDrawGizmos()
	{
	}

	public override float GetPitch()
	{
		return Mathf.Clamp(Plugin.CmdPitch, -1f, 1f);
	}

	public override float GetRoll()
	{
		return Mathf.Clamp(Plugin.CmdRoll, -1f, 1f);
	}

	public override float GetYaw()
	{
		return Mathf.Clamp(Plugin.CmdYaw, -0.5f, 0.5f);
	}

	public override float GetThrottle()
	{
		return Mathf.Clamp01(Plugin.CmdThrottle);
	}

	public override float GetBrake()
	{
		return 0f;
	}

	public override bool GetFireGuns()
	{
		return false;
	}

	public override bool GetFireWeapons()
	{
		return false;
	}

	public override bool GetLaunchCountermeasures()
	{
		return false;
	}

	public override bool CycleTargetingMode()
	{
		return false;
	}

	public override bool GetSwitchNextTarget()
	{
		return false;
	}

	public override bool GetSwitchPrevTarget()
	{
		return false;
	}

	public override bool GetSwitchNextWeapon()
	{
		return false;
	}

	public override bool GetSwitchPrevWeapon()
	{
		return false;
	}

	public override bool LandingGearDown()
	{
		return true;
	}

	public override float LeadTarget()
	{
		return 1f;
	}

	public override Vector3 LeadTargetSourceVelocity()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		return Vector3.zero;
	}

	public override Vector3? GetTargetOverridePosition()
	{
		return null;
	}
}
