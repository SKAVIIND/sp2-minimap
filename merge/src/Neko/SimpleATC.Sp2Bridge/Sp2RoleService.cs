using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Assets.Scripts;
using Assets.Scripts.Multiplayer;
using BepInEx.Logging;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Serializing;
using FishNet.Transporting;
using SP2Minimap;
using UnityEngine;

namespace SimpleATC.Sp2Bridge;

internal static class Sp2RoleService
{
	private sealed class Seat
	{
		public int Id;

		public bool Primary;

		public int Artcc;
	}

	private sealed class Pending
	{
		public int Id;

		public byte Kind;

		public int From;

		public int Target;

		public int Artcc;

		public DateTime Created;
	}

	private sealed class Incoming
	{
		public int Id;

		public string Kind;

		public int From;

		public int Artcc;

		public DateTime Created;
	}

	public struct Sp2RoleWire : IBroadcast
	{
		public byte Version;

		public byte Kind;

		public int From;

		public int Target;

		public int RequestId;

		public byte Role;

		public byte Artcc;

		public byte HasAtc;

		public string Note;
	}

	private const byte Protocol = 1;

	private const byte KindHello = 1;

	private const byte KindState = 2;

	private const byte KindRequest = 3;

	private const byte KindResponse = 4;

	private const byte KindTransfer = 5;

	private const byte KindDeputy = 6;

	private const byte KindRespond = 7;

	private const byte KindClaim = 8;

	private const byte KindStepDown = 9;

	private static readonly string[] Artccs = new string[2] { "SP2_NEWYOKE_ARTCC", "SP2_VETUSTA_ARTCC" };

	private static readonly Dictionary<int, Seat> Seats = new Dictionary<int, Seat>();

	private static readonly Dictionary<int, bool> HasAtcByPlayer = new Dictionary<int, bool>();

	private static readonly Dictionary<int, Pending> PendingRequests = new Dictionary<int, Pending>();

	private static readonly List<Incoming> IncomingRequests = new List<Incoming>();

	private static NetworkManager _manager;

	private static bool _serverRegistered;

	private static bool _clientRegistered;

	private static bool _serializersReady;

	private static bool _wasServer;

	private static bool _wasClient;

	private static int _localId;

	private static int _hostId;

	private static int _primaryId;

	private static int _nextRequestId = 1;

	private static bool _localHasAtc;

	private static bool _helloReceived;

	private static bool _extensionChecked;

	private static string _detectedExtensionPath;

	private static string _stateJson = string.Empty;

	private static string _notice = string.Empty;

	private static DateTime _noticeUntil = DateTime.MinValue;

	private static DateTime _lastBroadcast = DateTime.MinValue;

	private static DateTime _lastHello = DateTime.MinValue;

	private static bool _dirty;

	private static string _lastPlayerSignature = string.Empty;

	private static float _lastErrorLog;

	internal static void Tick()
	{
		try
		{
			Assets.Scripts.Game instance = Assets.Scripts.Game.Instance;
			NetworkGameManager val = ((instance != null) ? instance.NetworkGameManager : null);
			NetworkManager val2 = (((Object)(object)val != (Object)null) ? val.NetworkManager : null);
			UpdateIdentity(val, val2);
			EnsureNetwork(val2);
			if ((Object)(object)val2 == (Object)null)
			{
				LocalFallback();
			}
			else if (val2.IsServerStarted)
			{
				ServerTick(val, val2);
			}
			else if (val2.IsClientStarted)
			{
				ClientTick(val2);
			}
			else
			{
				LocalFallback();
			}
		}
		catch (Exception ex)
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (realtimeSinceStartup - _lastErrorLog > 10f)
			{
				_lastErrorLog = realtimeSinceStartup;
				ManualLogSource log = Plugin.Log;
				if (log != null)
				{
					log.LogWarning((object)("[SimpleATC] SP2 role tick: " + ex.Message));
				}
			}
		}
	}

	private static void UpdateIdentity(NetworkGameManager manager, NetworkManager network)
	{
		NetworkPlayerScript val = (((Object)(object)manager != (Object)null) ? manager.LocalPlayer : null);
		NetworkPlayerScript val2 = (((Object)(object)manager != (Object)null) ? manager.ServerPlayer : null);
		if ((Object)(object)val != (Object)null && val.PlayerId > 0)
		{
			_localId = val.PlayerId;
		}
		if ((Object)(object)val2 != (Object)null && val2.PlayerId > 0)
		{
			_hostId = val2.PlayerId;
		}
		else if ((Object)(object)network != (Object)null && network.IsServerStarted && _localId > 0)
		{
			_hostId = _localId;
		}
		if (!_helloReceived && !_extensionChecked)
		{
			_extensionChecked = true;
			_localHasAtc = DetectAtcExtension();
		}
		if (_localId > 0)
		{
			HasAtcByPlayer[_localId] = _localHasAtc;
		}
	}

	private static bool DetectAtcExtension()
	{
		try
		{
			if (_detectedExtensionPath == null)
			{
				_detectedExtensionPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SimpleATC", "extensions.json");
			}
			if (!File.Exists(_detectedExtensionPath))
			{
				return false;
			}
			return File.ReadAllText(_detectedExtensionPath).IndexOf("\"atc\"", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		catch
		{
			return false;
		}
	}

	private static void EnsureNetwork(NetworkManager network)
	{
		if ((Object)(object)network == (Object)null)
		{
			return;
		}
		if (_manager != network)
		{
			_manager = network;
			_serverRegistered = false;
			_clientRegistered = false;
			_wasServer = false;
			_wasClient = false;
			_stateJson = string.Empty;
		}
		EnsureSerializers();
		if (network.IsServerStarted && !_serverRegistered)
		{
			try
			{
				network.ServerManager.RegisterBroadcast<Sp2RoleWire>((Action<NetworkConnection, Sp2RoleWire, Channel>)OnServerWire, false);
				_serverRegistered = true;
			}
			catch (Exception ex)
			{
				ManualLogSource log = Plugin.Log;
				if (log != null)
				{
					log.LogWarning((object)("[SimpleATC] role server register: " + ex.Message));
				}
			}
		}
		if (network.IsClientStarted && !_clientRegistered)
		{
			try
			{
				network.ClientManager.RegisterBroadcast<Sp2RoleWire>((Action<Sp2RoleWire, Channel>)OnClientWire);
				_clientRegistered = true;
			}
			catch (Exception ex2)
			{
				ManualLogSource log2 = Plugin.Log;
				if (log2 != null)
				{
					log2.LogWarning((object)("[SimpleATC] role client register: " + ex2.Message));
				}
			}
		}
		bool isServerStarted = network.IsServerStarted;
		bool isClientStarted = network.IsClientStarted;
		if (isServerStarted && !_wasServer)
		{
			ResetForNewLobby();
			_dirty = true;
		}
		if (isClientStarted && !_wasClient)
		{
			_lastHello = DateTime.MinValue;
			IncomingRequests.Clear();
		}
		if (!isServerStarted && !isClientStarted && (_wasServer || _wasClient))
		{
			_primaryId = 0;
			Seats.Clear();
			PendingRequests.Clear();
			IncomingRequests.Clear();
			_stateJson = string.Empty;
			_lastPlayerSignature = string.Empty;
		}
		_wasServer = isServerStarted;
		_wasClient = isClientStarted;
	}

	private static void ResetForNewLobby()
	{
		Seats.Clear();
		PendingRequests.Clear();
		HasAtcByPlayer.Clear();
		if (_localId > 0)
		{
			HasAtcByPlayer[_localId] = _localHasAtc;
		}
		_primaryId = 0;
		_stateJson = string.Empty;
		_lastPlayerSignature = string.Empty;
		_notice = string.Empty;
		_noticeUntil = DateTime.MinValue;
	}

	private static void EnsureSerializers()
	{
		if (_serializersReady)
		{
			return;
		}
		try
		{
			GenericWriter<Sp2RoleWire>.SetWrite((Action<Writer, Sp2RoleWire>)((Writer writer, Sp2RoleWire message) =>
			{
				writer.WriteUInt8Unpacked(message.Version);
				writer.WriteUInt8Unpacked(message.Kind);
				writer.WriteInt32(message.From);
				writer.WriteInt32(message.Target);
				writer.WriteInt32(message.RequestId);
				writer.WriteUInt8Unpacked(message.Role);
				writer.WriteUInt8Unpacked(message.Artcc);
				writer.WriteUInt8Unpacked(message.HasAtc);
				writer.WriteString(message.Note ?? string.Empty);
			}));
			GenericReader<Sp2RoleWire>.SetRead((Func<Reader, Sp2RoleWire>)((Reader reader) => new Sp2RoleWire
			{
				Version = reader.ReadUInt8Unpacked(),
				Kind = reader.ReadUInt8Unpacked(),
				From = reader.ReadInt32(),
				Target = reader.ReadInt32(),
				RequestId = reader.ReadInt32(),
				Role = reader.ReadUInt8Unpacked(),
				Artcc = reader.ReadUInt8Unpacked(),
				HasAtc = reader.ReadUInt8Unpacked(),
				Note = reader.ReadStringAllocated()
			}));
			_serializersReady = true;
		}
		catch (Exception ex)
		{
			ManualLogSource log = Plugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("[SimpleATC] role serializer: " + ex.Message));
			}
		}
	}

	private static void ServerTick(NetworkGameManager manager, NetworkManager network)
	{
		EnsureHostSeat(manager);
		PruneSeats(manager);
		DateTime utcNow = DateTime.UtcNow;
		List<int> list = new List<int>();
		foreach (KeyValuePair<int, Pending> pendingRequest in PendingRequests)
		{
			if ((utcNow - pendingRequest.Value.Created).TotalSeconds > 30.0)
			{
				list.Add(pendingRequest.Key);
			}
		}
		foreach (int item in list)
		{
			PendingRequests.Remove(item);
			SetNotice("ATC REQUEST EXPIRED");
		}
		string text = PlayerSignature(manager);
		if (text != _lastPlayerSignature)
		{
			_lastPlayerSignature = text;
			_dirty = true;
		}
		if (_dirty || (utcNow - _lastBroadcast).TotalSeconds >= 1.0)
		{
			PublishState(network, manager);
		}
	}

	private static void ClientTick(NetworkManager network)
	{
		DateTime now = DateTime.UtcNow;
		if ((now - _lastHello).TotalSeconds >= 2.5)
		{
			SendHello(network);
		}
		IncomingRequests.RemoveAll((Incoming request) => (now - request.Created).TotalSeconds > 30.0);
	}

	private static void LocalFallback()
	{
		if (_localId > 0 && _localHasAtc && _primaryId == 0)
		{
			_hostId = _localId;
			_primaryId = _localId;
			Seats[_localId] = new Seat
			{
				Id = _localId,
				Primary = true,
				Artcc = 0
			};
			_stateJson = BuildStateJson(null);
		}
	}

	private static void EnsureHostSeat(NetworkGameManager manager)
	{
		if (_hostId <= 0)
		{
			_hostId = _localId;
		}
		if (_primaryId == 0 && _hostId > 0 && HasAtc(_hostId) && !SeatArtccUsed(0, _hostId))
		{
			Seats[_hostId] = new Seat
			{
				Id = _hostId,
				Primary = true,
				Artcc = 0
			};
			_primaryId = _hostId;
			_dirty = true;
		}
	}

	private static void PruneSeats(NetworkGameManager manager)
	{
		HashSet<int> hashSet = PlayerIds(manager);
		if (hashSet.Count == 0)
		{
			return;
		}
		bool flag = false;
		List<int> list = new List<int>();
		foreach (KeyValuePair<int, Seat> seat in Seats)
		{
			if (!hashSet.Contains(seat.Key))
			{
				list.Add(seat.Key);
				if (seat.Value.Primary)
				{
					flag = true;
				}
			}
		}
		foreach (int item in list)
		{
			Seats.Remove(item);
			HasAtcByPlayer.Remove(item);
			_dirty = true;
		}
		if (flag || (_primaryId != 0 && !Seats.ContainsKey(_primaryId)))
		{
			_primaryId = 0;
			PromoteDeputyOrHost();
			_dirty = true;
		}
		List<int> list2 = new List<int>();
		foreach (KeyValuePair<int, Pending> pendingRequest in PendingRequests)
		{
			if (!hashSet.Contains(pendingRequest.Value.From) || !hashSet.Contains(pendingRequest.Value.Target))
			{
				list2.Add(pendingRequest.Key);
			}
		}
		foreach (int item2 in list2)
		{
			PendingRequests.Remove(item2);
		}
	}

	private static void PromoteDeputyOrHost()
	{
		Seat seat = null;
		foreach (Seat value in Seats.Values)
		{
			if (!value.Primary && (seat == null || value.Id < seat.Id))
			{
				seat = value;
			}
		}
		if (seat != null)
		{
			seat.Primary = true;
			_primaryId = seat.Id;
			SetNotice("DEPUTY PROMOTED · " + NameOf(seat.Id));
		}
		else if (_hostId > 0 && HasAtc(_hostId) && !SeatArtccUsed(0, _hostId))
		{
			Seats[_hostId] = new Seat
			{
				Id = _hostId,
				Primary = true,
				Artcc = 0
			};
			_primaryId = _hostId;
		}
	}

	private static void PublishState(NetworkManager network, NetworkGameManager manager)
	{
		_stateJson = BuildStateJson(manager);
		_lastBroadcast = DateTime.UtcNow;
		_dirty = false;
		Sp2RoleWire sp2RoleWire = new Sp2RoleWire
		{
			Version = 1,
			Kind = 2,
			From = _primaryId,
			Target = 0,
			RequestId = 0,
			Role = 1,
			Artcc = 0,
			HasAtc = 1,
			Note = _stateJson
		};
		try
		{
			network.ServerManager.Broadcast<Sp2RoleWire>(sp2RoleWire, false, (Channel)0);
		}
		catch (Exception ex)
		{
			ManualLogSource log = Plugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("[SimpleATC] role broadcast: " + ex.Message));
			}
		}
	}

	private static void SendHello(NetworkManager network)
	{
		if (_localId <= 0)
		{
			return;
		}
		_lastHello = DateTime.UtcNow;
		Sp2RoleWire sp2RoleWire = new Sp2RoleWire
		{
			Version = 1,
			Kind = 1,
			From = _localId,
			Target = 0,
			RequestId = 0,
			Role = 0,
			Artcc = 0,
			HasAtc = (_localHasAtc ? ((byte)1) : ((byte)0)),
			Note = string.Empty
		};
		if (network.IsServerStarted)
		{
			OnServerWire(null, sp2RoleWire, (Channel)0);
		}
		else
		{
			if (!network.IsClientStarted)
			{
				return;
			}
			try
			{
				network.ClientManager.Broadcast<Sp2RoleWire>(sp2RoleWire, (Channel)0);
			}
			catch (Exception ex)
			{
				ManualLogSource log = Plugin.Log;
				if (log != null)
				{
					log.LogWarning((object)("[SimpleATC] role hello: " + ex.Message));
				}
			}
		}
	}

	private static void SendToServer(NetworkManager network, Sp2RoleWire wire)
	{
		if ((Object)(object)network == (Object)null || _localId <= 0)
		{
			return;
		}
		wire.Version = 1;
		wire.From = _localId;
		if (wire.Kind != 7)
		{
			wire.HasAtc = (_localHasAtc ? ((byte)1) : ((byte)0));
		}
		if (network.IsServerStarted)
		{
			OnServerWire(null, wire, (Channel)0);
		}
		else
		{
			if (!network.IsClientStarted)
			{
				return;
			}
			try
			{
				network.ClientManager.Broadcast<Sp2RoleWire>(wire, (Channel)0);
			}
			catch (Exception ex)
			{
				ManualLogSource log = Plugin.Log;
				if (log != null)
				{
					log.LogWarning((object)("[SimpleATC] role send: " + ex.Message));
				}
			}
		}
	}

	private static void OnServerWire(NetworkConnection connection, Sp2RoleWire wire, Channel channel)
	{
		if (wire.Version != 1)
		{
			return;
		}
		int num = wire.From;
		if (num <= 0)
		{
			return;
		}
		switch (wire.Kind)
		{
		case 1:
		{
			bool flag = wire.HasAtc != 0;
			bool num2 = !HasAtcByPlayer.TryGetValue(num, out var value) || value != flag;
			HasAtcByPlayer[num] = flag;
			if (num2)
			{
				_dirty = true;
				EnsureHostSeat(null);
				PublishState(_manager, null);
			}
			break;
		}
		case 5:
			RequestTransfer(num, wire.Target);
			break;
		case 6:
			RequestDeputy(num, wire.Target, wire.Artcc);
			break;
		case 7:
			RespondToRequest(num, wire.RequestId, wire.HasAtc != 0);
			break;
		case 8:
			ClaimAtc(num);
			break;
		case 9:
			StepDown(num);
			break;
		case 2:
		case 3:
		case 4:
			break;
		}
	}

	private static void OnClientWire(Sp2RoleWire wire, Channel channel)
	{
		if (wire.Version != 1)
		{
			return;
		}
		if (wire.Kind == 2)
		{
			_stateJson = wire.Note ?? string.Empty;
		}
		else if (wire.Kind == 3 && wire.Target == _localId)
		{
			IncomingRequests.RemoveAll((Incoming request) => request.Id == wire.RequestId || request.From == wire.From);
			IncomingRequests.Add(new Incoming
			{
				Id = wire.RequestId,
				Kind = ((wire.Role == 1) ? "TRANSFER" : "DEPUTY"),
				From = wire.From,
				Artcc = wire.Artcc,
				Created = DateTime.UtcNow
			});
		}
		else if (wire.Kind == 4 && (wire.Target == 0 || wire.Target == _localId))
		{
			IncomingRequests.RemoveAll((Incoming request) => request.Id == wire.RequestId);
			SetNotice(wire.Note ?? string.Empty);
		}
	}

	private static void RequestTransfer(int from, int target)
	{
		if (from != _primaryId)
		{
			SetNotice("ONLY THE ACTIVE ATC CAN TRANSFER ATC");
			PublishState(_manager, null);
		}
		else if (target <= 0 || target == from)
		{
			SetNotice("INVALID ATC TRANSFER TARGET");
			PublishState(_manager, null);
		}
		else if (!HasAtc(target))
		{
			SetNotice("TARGET HAS NO ATC CONTROLLER PACK");
			PublishState(_manager, null);
		}
		else
		{
			int artcc = (Seats.TryGetValue(from, out var value) ? value.Artcc : 0);
			CreateRequest(5, from, target, artcc);
		}
	}

	private static void RequestDeputy(int from, int target, int artcc)
	{
		if (from != _primaryId)
		{
			SetNotice("ONLY THE ACTIVE ATC CAN APPOINT A DEPUTY");
			PublishState(_manager, null);
		}
		else if (target <= 0 || target == from)
		{
			SetNotice("INVALID DEPUTY TARGET");
			PublishState(_manager, null);
		}
		else if (Seats.ContainsKey(target))
		{
			SetNotice("TARGET IS ALREADY AN ATC");
			PublishState(_manager, null);
		}
		else if (Seats.Count >= 3)
		{
			SetNotice("ALL ATC SLOTS ARE FULL");
			PublishState(_manager, null);
		}
		else if (!HasAtc(target))
		{
			SetNotice("TARGET HAS NO ATC CONTROLLER PACK");
			PublishState(_manager, null);
		}
		else if (artcc < 0 || artcc >= Artccs.Length || SeatArtccUsed(artcc, target))
		{
			SetNotice("THAT ARTCC IS ALREADY ASSIGNED");
			PublishState(_manager, null);
		}
		else
		{
			CreateRequest(6, from, target, artcc);
		}
	}

	private static void CreateRequest(byte kind, int from, int target, int artcc)
	{
		RemovePendingForTarget(target);
		Pending pending = new Pending
		{
			Id = _nextRequestId++,
			Kind = kind,
			From = from,
			Target = target,
			Artcc = artcc,
			Created = DateTime.UtcNow
		};
		PendingRequests[pending.Id] = pending;
		SetNotice(((kind == 5) ? "TRANSFER" : "DEPUTY") + " REQUEST SENT TO " + NameOf(target));
		Sp2RoleWire sp2RoleWire = new Sp2RoleWire
		{
			Version = 1,
			Kind = 3,
			From = from,
			Target = target,
			RequestId = pending.Id,
			Role = (byte)((kind == 5) ? 1u : 2u),
			Artcc = (byte)artcc,
			HasAtc = 1,
			Note = ((kind == 5) ? "TRANSFER" : "DEPUTY")
		};
		try
		{
			_manager.ServerManager.Broadcast<Sp2RoleWire>(sp2RoleWire, false, (Channel)0);
		}
		catch (Exception ex)
		{
			ManualLogSource log = Plugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("[SimpleATC] role request: " + ex.Message));
			}
		}
		if (target == _localId)
		{
			OnClientWire(sp2RoleWire, (Channel)0);
		}
		PublishState(_manager, null);
	}

	private static void RemovePendingForTarget(int target)
	{
		List<int> list = new List<int>();
		foreach (KeyValuePair<int, Pending> pendingRequest in PendingRequests)
		{
			if (pendingRequest.Value.Target == target)
			{
				list.Add(pendingRequest.Key);
			}
		}
		foreach (int item in list)
		{
			PendingRequests.Remove(item);
		}
	}

	private static void RespondToRequest(int sender, int requestId, bool accept)
	{
		if (!PendingRequests.TryGetValue(requestId, out var value) || value.Target != sender)
		{
			return;
		}
		PendingRequests.Remove(requestId);
		if (!accept)
		{
			SetNotice("REQUEST DECLINED BY " + NameOf(sender));
			SendResponse(value, accepted: false, "DECLINED");
			PublishState(_manager, null);
			return;
		}
		if (value.From != _primaryId)
		{
			SetNotice("REQUEST CANCELLED · ATC CHANGED");
			SendResponse(value, accepted: false, "CANCELLED");
			PublishState(_manager, null);
			return;
		}
		if (value.Kind == 6 && Seats.ContainsKey(value.Target))
		{
			SetNotice("REQUEST CANCELLED · TARGET ALREADY HAS A SEAT");
			SendResponse(value, accepted: false, "CANCELLED");
			PublishState(_manager, null);
			return;
		}
		if (value.Kind == 5 && !HasAtc(value.Target))
		{
			SetNotice("TARGET HAS NO ATC CONTROLLER PACK");
			SendResponse(value, accepted: false, "CANCELLED");
			PublishState(_manager, null);
			return;
		}
		if (value.Kind == 5)
		{
			ApplyTransfer(value);
		}
		else
		{
			ApplyDeputy(value);
		}
		SendResponse(value, accepted: true, "ACCEPTED");
		PublishState(_manager, null);
	}

	private static void SendResponse(Pending request, bool accepted, string text)
	{
		Sp2RoleWire sp2RoleWire = new Sp2RoleWire
		{
			Version = 1,
			Kind = 4,
			From = request.Target,
			Target = request.From,
			RequestId = request.Id,
			Role = (byte)((request.Kind == 5) ? 1u : 2u),
			Artcc = (byte)request.Artcc,
			HasAtc = (accepted ? ((byte)1) : ((byte)0)),
			Note = text
		};
		try
		{
			_manager.ServerManager.Broadcast<Sp2RoleWire>(sp2RoleWire, false, (Channel)0);
		}
		catch
		{
		}
		if (request.From == _localId || request.Target == _localId)
		{
			OnClientWire(sp2RoleWire, (Channel)0);
		}
	}

	private static void ApplyTransfer(Pending request)
	{
		Seats.Remove(request.From);
		Seats.Remove(request.Target);
		Seats[request.Target] = new Seat
		{
			Id = request.Target,
			Primary = true,
			Artcc = request.Artcc
		};
		_primaryId = request.Target;
		SetNotice("ATC TRANSFERRED TO " + NameOf(request.Target));
		_dirty = true;
	}

	private static void ApplyDeputy(Pending request)
	{
		Seats[request.Target] = new Seat
		{
			Id = request.Target,
			Primary = false,
			Artcc = request.Artcc
		};
		SetNotice("DEPUTY ATC APPOINTED · " + NameOf(request.Target));
		_dirty = true;
	}

	private static void ClaimAtc(int sender)
	{
		if (_primaryId != 0)
		{
			SetNotice("AN ATC IS ALREADY ACTIVE");
			PublishState(_manager, null);
			return;
		}
		if (!HasAtc(sender))
		{
			SetNotice("ATC CONTROLLER PACK REQUIRED");
			PublishState(_manager, null);
			return;
		}
		if (Seats.Count >= 3)
		{
			SetNotice("ALL ATC SLOTS ARE FULL");
			PublishState(_manager, null);
			return;
		}
		int num = FreeArtcc(sender);
		if (num < 0)
		{
			SetNotice("NO FREE ARTCC");
			PublishState(_manager, null);
			return;
		}
		Seats[sender] = new Seat
		{
			Id = sender,
			Primary = true,
			Artcc = num
		};
		_primaryId = sender;
		SetNotice("ATC CLAIMED BY " + NameOf(sender));
		_dirty = true;
		PublishState(_manager, null);
	}

	private static void StepDown(int sender)
	{
		if (Seats.TryGetValue(sender, out var value))
		{
			Seats.Remove(sender);
			if (value.Primary || sender == _primaryId)
			{
				_primaryId = 0;
				PromoteDeputyOrHost();
				SetNotice("ATC LEFT THE SEAT · " + NameOf(sender) + " IS NOW PILOT");
			}
			else
			{
				SetNotice("DEPUTY LEFT THE SEAT · " + NameOf(sender) + " IS NOW PILOT");
			}
			_dirty = true;
			PublishState(_manager, null);
		}
	}

	internal static void HandleCommand(string json)
	{
		string text = FlatJson.String(json, "cmd");
		switch (text)
		{
		case "role.hello":
			_localHasAtc = FlatJson.Bool(json, "hasAtc", _localHasAtc);
			_helloReceived = true;
			if (_localId > 0)
			{
				HasAtcByPlayer[_localId] = _localHasAtc;
			}
			if ((Object)(object)_manager != (Object)null)
			{
				SendHello(_manager);
			}
			break;
		case "role.transfer":
			SendToServer(_manager, new Sp2RoleWire
			{
				Kind = 5,
				Target = (int)FlatJson.Number(json, "target", 0.0)
			});
			break;
		case "role.deputy":
			SendToServer(_manager, new Sp2RoleWire
			{
				Kind = 6,
				Target = (int)FlatJson.Number(json, "target", 0.0),
				Artcc = (byte)FlatJson.Number(json, "artcc", 0.0)
			});
			break;
		case "role.respond":
		{
			int requestId = (int)FlatJson.Number(json, "request", 0.0);
			IncomingRequests.RemoveAll((Incoming request) => request.Id == requestId);
			SendToServer(_manager, new Sp2RoleWire
			{
				Kind = 7,
				RequestId = requestId,
				HasAtc = (FlatJson.Bool(json, "accept", fallback: false) ? ((byte)1) : ((byte)0))
			});
			break;
		}
		case "role.claim":
			SendToServer(_manager, new Sp2RoleWire
			{
				Kind = 8
			});
			break;
		case "role.stepdown":
			SendToServer(_manager, new Sp2RoleWire
			{
				Kind = 9
			});
			break;
		}
	}

	internal static string BuildRolesJson()
	{
		string text = (string.IsNullOrEmpty(_stateJson) ? BuildStateJson(null) : _stateJson).Trim();
		if (text.Length == 0 || text[text.Length - 1] != '}')
		{
			return "{\"primary\":0,\"host\":0,\"local\":" + _localId + ",\"hasAtc\":false,\"seats\":[],\"requests\":[],\"notice\":\"\"}";
		}
		string text2 = text.Substring(0, text.Length - 1);
		StringBuilder stringBuilder = new StringBuilder(text2.Length + 256);
		stringBuilder.Append(text2);
		stringBuilder.Append(",\"local\":").Append(_localId);
		stringBuilder.Append(",\"hasAtc\":").Append(_localHasAtc ? "true" : "false");
		stringBuilder.Append(",\"requests\":");
		AppendRequests(stringBuilder);
		stringBuilder.Append('}');
		return stringBuilder.ToString();
	}

	private static string BuildStateJson(NetworkGameManager manager)
	{
		StringBuilder stringBuilder = new StringBuilder(512);
		stringBuilder.Append("{\"primary\":").Append(_primaryId);
		stringBuilder.Append(",\"host\":").Append(_hostId);
		stringBuilder.Append(",\"seats\":[");
		bool flag = true;
		foreach (Seat item in SortedSeats())
		{
			if (!flag)
			{
				stringBuilder.Append(',');
			}
			flag = false;
			stringBuilder.Append('{');
			stringBuilder.Append("\"id\":").Append(item.Id);
			stringBuilder.Append(",\"name\":\"").Append(Escape(NameOf(item.Id))).Append('"');
			stringBuilder.Append(",\"role\":\"").Append(item.Primary ? "ATC" : "DEPUTY").Append('"');
			stringBuilder.Append(",\"artcc\":\"").Append(Escape(ArtccName(item.Artcc))).Append('"');
			stringBuilder.Append('}');
		}
		stringBuilder.Append("],\"notice\":\"").Append(Escape(CurrentNotice())).Append("\"}");
		return stringBuilder.ToString();
	}

	private static List<Seat> SortedSeats()
	{
		List<Seat> list = new List<Seat>(Seats.Values);
		list.Sort((Seat a, Seat b) => (a.Primary != b.Primary) ? ((!a.Primary) ? 1 : (-1)) : a.Id.CompareTo(b.Id));
		return list;
	}

	private static void AppendRequests(StringBuilder builder)
	{
		builder.Append('[');
		bool flag = true;
		foreach (Incoming incomingRequest in IncomingRequests)
		{
			if (!flag)
			{
				builder.Append(',');
			}
			flag = false;
			builder.Append('{');
			builder.Append("\"id\":").Append(incomingRequest.Id);
			builder.Append(",\"kind\":\"").Append(Escape(incomingRequest.Kind)).Append('"');
			builder.Append(",\"from\":").Append(incomingRequest.From);
			builder.Append(",\"fromName\":\"").Append(Escape(NameOf(incomingRequest.From))).Append('"');
			builder.Append(",\"artcc\":\"").Append(Escape(ArtccName(incomingRequest.Artcc))).Append('"');
			builder.Append('}');
		}
		builder.Append(']');
	}

	private static string CurrentNotice()
	{
		if (!(DateTime.UtcNow <= _noticeUntil))
		{
			return string.Empty;
		}
		return _notice;
	}

	private static void SetNotice(string text)
	{
		_notice = text ?? string.Empty;
		_noticeUntil = DateTime.UtcNow.AddSeconds(6.0);
		_dirty = true;
	}

	private static bool HasAtc(int playerId)
	{
		bool value = default;
		return (playerId > 0 && HasAtcByPlayer.TryGetValue(playerId, out value)) & value;
	}

	private static bool SeatArtccUsed(int artcc, int exceptPlayer)
	{
		foreach (Seat value in Seats.Values)
		{
			if (value.Id != exceptPlayer && value.Artcc == artcc)
			{
				return true;
			}
		}
		return false;
	}

	private static int FreeArtcc(int exceptPlayer)
	{
		for (int i = 0; i < Artccs.Length; i++)
		{
			if (!SeatArtccUsed(i, exceptPlayer))
			{
				return i;
			}
		}
		return -1;
	}

	private static string ArtccName(int index)
	{
		if (index < 0 || index >= Artccs.Length)
		{
			return string.Empty;
		}
		return Artccs[index];
	}

	private static string NameOf(int playerId)
	{
		try
		{
			Assets.Scripts.Game instance = Assets.Scripts.Game.Instance;
			NetworkGameManager val = ((instance != null) ? instance.NetworkGameManager : null);
			IReadOnlyList<NetworkPlayerScript> readOnlyList = (((Object)(object)val != (Object)null) ? val.Players : null);
			if (readOnlyList != null)
			{
				foreach (NetworkPlayerScript item in readOnlyList)
				{
					if ((Object)(object)item != (Object)null && item.PlayerId == playerId)
					{
						return string.IsNullOrEmpty(item.Name) ? ("PLAYER " + playerId) : item.Name;
					}
				}
			}
		}
		catch
		{
		}
		return "PLAYER " + playerId;
	}

	private static HashSet<int> PlayerIds(NetworkGameManager manager)
	{
		HashSet<int> hashSet = new HashSet<int>();
		try
		{
			if ((Object)(object)manager == (Object)null)
			{
				Assets.Scripts.Game instance = Assets.Scripts.Game.Instance;
				manager = ((instance != null) ? instance.NetworkGameManager : null);
			}
			IReadOnlyList<NetworkPlayerScript> readOnlyList = (((Object)(object)manager != (Object)null) ? manager.Players : null);
			if (readOnlyList != null)
			{
				foreach (NetworkPlayerScript item in readOnlyList)
				{
					if ((Object)(object)item != (Object)null && item.PlayerId > 0)
					{
						hashSet.Add(item.PlayerId);
					}
				}
			}
		}
		catch
		{
		}
		return hashSet;
	}

	private static string PlayerSignature(NetworkGameManager manager)
	{
		List<int> list = new List<int>(PlayerIds(manager));
		list.Sort();
		StringBuilder stringBuilder = new StringBuilder();
		foreach (int item in list)
		{
			stringBuilder.Append(item).Append(',');
		}
		return stringBuilder.ToString();
	}

	private static string Escape(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return string.Empty;
		}
		return text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ")
			.Replace("\n", " ");
	}
}
