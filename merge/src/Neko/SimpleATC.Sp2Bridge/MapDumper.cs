using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SimpleATC.Sp2Bridge;

[BepInPlugin("simpleatc.sp2mapdump", "SimpleATC SP2 Map Dumper", "0.1.0")]
public sealed class MapDumper : BaseUnityPlugin
{
	public const string Guid = "simpleatc.sp2mapdump";

	private ConfigEntry<KeyboardShortcut> _dumpKey;

	private ConfigEntry<string> _outputFolder;

	private ConfigEntry<int> _minTriangles;

	private ConfigEntry<int> _maxTriangles;

	private ConfigEntry<int> _terrainStride;

	private ConfigEntry<bool> _dumpMeshes;

	private ConfigEntry<bool> _dumpTerrain;

	private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

	private bool _running;

	private void Awake()
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Invalid comparison between Unknown and I4
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		_dumpKey = ((BaseUnityPlugin)this).Config.Bind<KeyboardShortcut>("Dump", "Key", new KeyboardShortcut((KeyCode)292, new KeyCode[1] { (KeyCode)308 }), "Press this in game to dump the map. Avoid F10: the game uses it for self-destruct.");
		KeyboardShortcut value = _dumpKey.Value;
		if ((int)value.MainKey == 291)
		{
			value = _dumpKey.Value;
			if (value.Modifiers.Count() == 0)
			{
				_dumpKey.Value = new KeyboardShortcut((KeyCode)292, new KeyCode[1] { (KeyCode)308 });
				((BaseUnityPlugin)this).Config.Save();
			}
		}
		_outputFolder = ((BaseUnityPlugin)this).Config.Bind<string>("Dump", "OutputFolder", string.Empty, "Empty = <game>/BepInEx/SimpleATC-map");
		_dumpTerrain = ((BaseUnityPlugin)this).Config.Bind<bool>("Dump", "Terrain", true, "Write terrain heightmaps.");
		_dumpMeshes = ((BaseUnityPlugin)this).Config.Bind<bool>("Dump", "Meshes", true, "Write meshes as OBJ.");
		_terrainStride = ((BaseUnityPlugin)this).Config.Bind<int>("Dump", "TerrainStride", 1, "Sample every Nth heightmap row/column. 2 = quarter the file size.");
		_minTriangles = ((BaseUnityPlugin)this).Config.Bind<int>("Dump", "MinTriangles", 8, "Skip objects smaller than this (props, fences, leaves).");
		_maxTriangles = ((BaseUnityPlugin)this).Config.Bind<int>("Dump", "MaxTriangles", 400000, "Skip objects bigger than this (the whole city in one mesh).");
		base.Logger.LogInfo((object)$"[SimpleATC-Map] dumper ready — press {_dumpKey.Value} in world to dump.");
	}

	private void Update()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		if (!_running)
		{
			KeyboardShortcut value = _dumpKey.Value;
			if (value.IsDown())
			{
				((MonoBehaviour)this).StartCoroutine(Dump());
			}
		}
	}

	private IEnumerator Dump()
	{
		_running = true;
		string root = (string.IsNullOrEmpty(_outputFolder.Value) ? Path.Combine(Paths.GameRootPath, "BepInEx", "SimpleATC-map") : _outputFolder.Value);
		Directory.CreateDirectory(Path.Combine(root, "terrain"));
		Directory.CreateDirectory(Path.Combine(root, "meshes"));
		Vector3 origin = ReadFloatingOrigin();
		Scene scene = SceneManager.GetActiveScene();
		base.Logger.LogInfo((object)("[SimpleATC-Map] dumping scene '" + scene.name + "' -> " + root));
		List<string> hierarchy = new List<string>();
		List<Transform> objects = new List<Transform>();
		GameObject[] rootGameObjects = scene.GetRootGameObjects();
		for (int i = 0; i < rootGameObjects.Length; i++)
		{
			Walk(rootGameObjects[i].transform, string.Empty, hierarchy, objects);
		}
		File.WriteAllText(Path.Combine(root, "hierarchy.json"), "[\n" + string.Join(",\n", hierarchy) + "\n]\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		base.Logger.LogInfo((object)$"[SimpleATC-Map] hierarchy.json · {hierarchy.Count} objects");
		List<string> terrainIndex = new List<string>();
		List<Terrain> list = FindAll<Terrain>();
		int terrainCount = 0;
		if (_dumpTerrain.Value)
		{
			foreach (Terrain item in list)
			{
				WriteTerrain(root, item, terrainIndex, terrainCount);
				terrainCount++;
				if (terrainCount % 4 == 0)
				{
					yield return null;
				}
			}
		}
		File.WriteAllText(Path.Combine(root, "terrain.json"), "[\n" + string.Join(",\n", terrainIndex) + "\n]\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		base.Logger.LogInfo((object)$"[SimpleATC-Map] terrain.json · {terrainCount} terrain(s)");
		yield return null;
		List<string> meshIndex = new List<string>();
		int written = 0;
		int skippedSmall = 0;
		int skippedBig = 0;
		int failed = 0;
		if (_dumpMeshes.Value)
		{
			List<MeshFilter> list2 = FindAll<MeshFilter>();
			base.Logger.LogInfo((object)$"[SimpleATC-Map] {list2.Count} mesh filter(s) in the scene");
			foreach (MeshFilter item2 in list2)
			{
				Mesh sharedMesh = item2.sharedMesh;
				if (sharedMesh == null || !sharedMesh.isReadable)
				{
					failed++;
					continue;
				}
				int num;
				try
				{
					num = sharedMesh.triangles.Length / 3;
				}
				catch
				{
					failed++;
					continue;
				}
				if (num < _minTriangles.Value)
				{
					skippedSmall++;
					continue;
				}
				if (num > _maxTriangles.Value)
				{
					skippedBig++;
					continue;
				}
				if (WriteMesh(root, item2, sharedMesh, num, meshIndex, written))
				{
					written++;
				}
				if (written % 2 == 0)
				{
					yield return null;
				}
			}
		}
		File.WriteAllText(Path.Combine(root, "meshes.json"), "[\n" + string.Join(",\n", meshIndex) + "\n]\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		File.WriteAllText(Path.Combine(root, "dump.json"), "{\n  \"unity\":\"" + Application.unityVersion + "\",\n  \"scene\":\"" + Escape(scene.name) + "\",\n  \"origin\":" + Vec(origin) + ",\n  \"axes\":{\"east\":\"+x\",\"north\":\"+z\",\"up\":\"+y\",\"units\":\"metres\"},\n" + $"  \"objects\":{hierarchy.Count},\n" + $"  \"terrains\":{terrainCount},\n" + $"  \"meshesWritten\":{written},\n" + $"  \"meshesSkippedSmall\":{skippedSmall},\n" + $"  \"meshesSkippedBig\":{skippedBig},\n" + $"  \"meshesUnreadable\":{failed}\n" + "}\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		File.WriteAllText(Path.Combine(root, "README.txt"), Readme(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		base.Logger.LogInfo((object)($"[SimpleATC-Map] done · {written} meshes, {terrainCount} terrains, " + $"{skippedSmall} small skipped, {skippedBig} big skipped, {failed} unreadable"));
		_running = false;
	}

	private static void Walk(Transform transform, string parentPath, List<string> sink, List<Transform> objects)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		string text = ((parentPath.Length == 0) ? ((Object)transform).name : (parentPath + "/" + ((Object)transform).name));
		GameObject gameObject = ((Component)transform).gameObject;
		Vector3 position = transform.position;
		objects.Add(transform);
		sink.Add($"  {{\"path\":\"{Escape(text)}\",\"layer\":{gameObject.layer}," + "\"tag\":\"" + Escape(gameObject.tag) + "\",\"active\":" + (gameObject.activeInHierarchy ? "true" : "false") + ",\"pos\":" + Vec(position) + "}");
		for (int i = 0; i < transform.childCount; i++)
		{
			Walk(transform.GetChild(i), text, sink, objects);
		}
	}

	private void WriteTerrain(string root, Terrain terrain, List<string> index, int number)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		if (terrain == null || terrain.terrainData == null)
		{
			return;
		}
		TerrainData terrainData = terrain.terrainData;
		int heightmapResolution = terrainData.heightmapResolution;
		if (heightmapResolution <= 1)
		{
			return;
		}
		int num = Math.Max(1, _terrainStride.Value);
		Vector3 size = terrainData.size;
		Vector3 position = ((Component)terrain).transform.position;
		string text = $"terrain/terrain-{number:000}.bin";
		int num2 = 0;
		try
		{
			float[,] heights = terrainData.GetHeights(0, 0, heightmapResolution, heightmapResolution);
			using FileStream output = File.Create(Path.Combine(root, text));
			using BinaryWriter binaryWriter = new BinaryWriter(output);
			for (int i = 0; i < heightmapResolution; i += num)
			{
				for (int j = 0; j < heightmapResolution; j += num)
				{
					binaryWriter.Write(heights[i, j] * size.y);
					num2++;
				}
			}
		}
		catch (Exception ex)
		{
			base.Logger.LogWarning((object)$"[SimpleATC-Map] terrain {number} failed: {ex.Message}");
			return;
		}
		int num3 = (heightmapResolution + num - 1) / num;
		index.Add("  {\"file\":\"" + text + "\",\"name\":\"" + Escape(((Object)terrain).name) + "\",\"position\":" + Vec(position) + ",\"size\":" + Vec(size) + "," + $"\"heightmapResolution\":{heightmapResolution},\"stride\":{num}," + $"\"samples\":{num3},\"count\":{num2}," + "\"layout\":\"float32 LE, row-major [y][x], metres\",\"worldHeight\":\"position.y + value\"}");
	}

	private bool WriteMesh(string root, MeshFilter filter, Mesh mesh, int triangles, List<string> index, int number)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0246: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		Transform transform = ((Component)filter).transform;
		string text = ObjectPath(transform);
		string text2 = $"meshes/{number:0000}_{Safe(((Object)transform).name)}.obj";
		try
		{
			Vector3[] vertices = mesh.vertices;
			Matrix4x4 localToWorldMatrix = transform.localToWorldMatrix;
			using FileStream stream = File.Create(Path.Combine(root, text2));
			using StreamWriter streamWriter = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			streamWriter.WriteLine("# SimpleATC map dump · " + text);
			streamWriter.WriteLine($"# layer {((Component)filter).gameObject.layer} · {triangles} triangles · world space (Y up)");
			Vector3[] array = vertices;
			foreach (Vector3 val in array)
			{
				Vector3 val2 = localToWorldMatrix.MultiplyPoint3x4(val);
				streamWriter.WriteLine(string.Format(Inv, "v {0:0.####} {1:0.####} {2:0.####}", val2.x, val2.y, val2.z));
			}
			int num = Math.Max(1, mesh.subMeshCount);
			for (int j = 0; j < num; j++)
			{
				int[] triangles2 = mesh.GetTriangles(j);
				for (int k = 0; k + 2 < triangles2.Length; k += 3)
				{
					streamWriter.WriteLine($"f {triangles2[k] + 1} {triangles2[k + 1] + 1} {triangles2[k + 2] + 1}");
				}
			}
		}
		catch (Exception ex)
		{
			base.Logger.LogWarning((object)("[SimpleATC-Map] mesh '" + text + "' failed: " + ex.Message));
			return false;
		}
		Bounds bounds = mesh.bounds;
		index.Add("  {\"file\":\"" + text2 + "\",\"path\":\"" + Escape(text) + "\"," + $"\"layer\":{((Component)filter).gameObject.layer},\"tag\":\"{Escape(((Component)filter).gameObject.tag)}\"," + $"\"triangles\":{triangles},\"vertices\":{mesh.vertexCount}," + "\"worldPosition\":" + Vec(transform.position) + ",\"size\":" + Vec(bounds.size) + "}");
		return true;
	}

	private static string ObjectPath(Transform transform)
	{
		List<string> list = new List<string>();
		for (Transform val = transform; val != null; val = val.parent)
		{
			list.Add(((Object)val).name);
		}
		list.Reverse();
		return string.Join("/", list);
	}

	private static Vector3 ReadFloatingOrigin()
	{
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			foreach (Type item in from t in AppDomain.CurrentDomain.GetAssemblies().SelectMany((Assembly a) => SafeTypes(a))
				where t.Name.IndexOf("Origin", StringComparison.OrdinalIgnoreCase) >= 0
				select t)
			{
				object obj = item.GetProperty("Origin", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
				if (obj is Vector3)
				{
					return (Vector3)obj;
				}
			}
		}
		catch
		{
		}
		return Vector3.zero;
	}

	private static IEnumerable<Type> SafeTypes(Assembly assembly)
	{
		try
		{
			return assembly.GetTypes();
		}
		catch
		{
			return Array.Empty<Type>();
		}
	}

	private static List<T> FindAll<T>() where T : Object
	{
		try
		{
			return Resources.FindObjectsOfTypeAll<T>().ToList();
		}
		catch
		{
			return new List<T>();
		}
	}

	private static string Vec(Vector3 value)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		return string.Format(Inv, "{{\"x\":{0:0.####},\"y\":{1:0.####},\"z\":{2:0.####}}}", value.x, value.y, value.z);
	}

	private static string Escape(string value)
	{
		return (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ");
	}

	private static string Safe(string value)
	{
		StringBuilder stringBuilder = new StringBuilder(value.Length);
		foreach (char c in value)
		{
			StringBuilder stringBuilder2 = stringBuilder;
			bool flag = char.IsLetterOrDigit(c);
			if (!flag)
			{
				bool flag2 = ((c == '-' || c == '.' || c == '_') ? true : false);
				flag = flag2;
			}
			stringBuilder2.Append(flag ? c : '_');
		}
		if (stringBuilder.Length != 0)
		{
			return stringBuilder.ToString();
		}
		return "object";
	}

	private static string Readme()
	{
		return string.Join("\n", "SimpleATC — SimplePlanes 2 map dump", "===================================", "", "dump.json        meta (unity version, floating origin, counts, axes)", "hierarchy.json   every GameObject: path / layer / tag / world position", "terrain.json     terrain descriptors", "terrain/*.bin    float32 LE, row-major [y][x], METRES, world height = position.y + value", "meshes.json      mesh index (object path, layer, triangles, size)", "meshes/*.obj     world-space triangles, Y up, 1 unit = 1 metre", "", "Axes: Unity is left-handed with Y up. SimpleATC wants East/North metres:", "    East = +x", "    North = +z", "If the result is mirrored, flip one axis — check against a runway you can", "measure in game (the world index lists the main 'Runway' as 3514 m long).", "", "Where the airports are: grep hierarchy.json for Runway / Apron / GA_Airport /", "Hangar / PortGround. Those names come straight from the game.", "", "The world itself is 10x10 tiles of 800 m (see", "StreamingAssets/Environment/OcclusionMaps/SPN/BakeInfo.json — 822 named", "features with sizes, no ripping required).");
	}
}
