using UnityEngine;

namespace SP2Minimap;

public class Waypoint
{
	public int Id;

	public Vector3 GlobalPos;

	public Vector3 WorldPos;

	public float Altitude;

	public float Speed;

	public bool Enabled = true;

	public string Label;

	public float DistanceM;

	public float BearingDeg;

	// 降落航点：本航点即跑道入口/接地点，沿前一航点方向建立下滑道。
	public bool IsLanding;

	public float GlideAngleDeg = 3f;

	public float GlideLengthM = 5000f;

	// 降落方向手柄（仅 LANDING 使用）：从该点指向接地点。
	public Vector3 DirPos;

	public bool HasDir;

	public bool DirRouteOwned;

	// 手动转弯半径（米）；RadiusManual=false 时始终使用最小转弯半径。
	public float TurnRadiusM;

	public bool RadiusManual;

	// 已通过（仍保留在航线几何里，避免通过后航线变形）。
	public bool Passed;

	// 永久点引用：非空时该航点的位置/名称跟随 .sp2nav 永久数据。
	public string PermGroup;

	public string PermCode;

	public string PermCodeType;

	public string PermTma;

	public bool IsPermRef()
	{
		return !string.IsNullOrEmpty(PermCode);
	}
}
