using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using BepInEx.Logging;

namespace SimpleATC.Sp2Bridge;

internal sealed class MapLinkServer
{
	private sealed class OutgoingMessage
	{
		public byte[] Buffer;

		public int Length;

		public bool Pooled;
	}

	public const int DefaultPort = 19447;

	private readonly ManualLogSource _log;

	private readonly ConcurrentQueue<OutgoingMessage> _outgoing = new ConcurrentQueue<OutgoingMessage>();

	private readonly ConcurrentQueue<string> _commands = new ConcurrentQueue<string>();

	private readonly object _clientLock = new object();

	private TcpListener _listener;

	private Thread _acceptThread;

	private Thread _readThread;

	private Thread _writeThread;

	private TcpClient _client;

	private NetworkStream _stream;

	private volatile bool _running;

	public int Port { get; }

	public bool Connected
	{
		get
		{
			lock (_clientLock)
			{
				return _client != null && _stream != null;
			}
		}
	}

	public MapLinkServer(ManualLogSource log, int port = 19447)
	{
		_log = log;
		Port = port;
	}

	public void Start()
	{
		if (_running)
		{
			return;
		}
		try
		{
			_listener = new TcpListener(IPAddress.Loopback, Port);
			_listener.Start();
			_running = true;
			_acceptThread = new Thread(AcceptLoop)
			{
				IsBackground = true,
				Name = "SimpleATC Map Accept"
			};
			_acceptThread.Start();
			_log.LogInfo((object)$"[SimpleATC] map link listening on 127.0.0.1:{Port}");
		}
		catch (Exception ex)
		{
			_running = false;
			_listener = null;
			_log.LogWarning((object)$"[SimpleATC] map link unavailable on {Port}: {ex.Message}");
		}
	}

	public void Stop()
	{
		_running = false;
		try
		{
			_listener?.Stop();
		}
		catch
		{
		}
		CloseClient();
	}

	public bool TryDequeueCommand(out string command)
	{
		return _commands.TryDequeue(out command);
	}

	public void Send(byte[] message)
	{
		if (message != null && message.Length != 0 && Connected)
		{
			Enqueue(new OutgoingMessage
			{
				Buffer = message,
				Length = message.Length
			});
		}
	}

	private void Enqueue(OutgoingMessage message)
	{
		OutgoingMessage result;
		while (_outgoing.Count > 16 && _outgoing.TryDequeue(out result))
		{
			if (result.Pooled)
			{
				ArrayPool<byte>.Shared.Return(result.Buffer, false);
			}
		}
		_outgoing.Enqueue(message);
	}

	private void DrainOutgoing()
	{
		OutgoingMessage result;
		while (_outgoing.TryDequeue(out result))
		{
			if (result.Pooled)
			{
				ArrayPool<byte>.Shared.Return(result.Buffer, false);
			}
		}
	}

	public void SendFrame(int view, uint frameId, int width, int height, double centerEast, double centerNorth, double rangeMeters, double headingDegrees, string format, byte[] pixels)
	{
		StringBuilder stringBuilder = new StringBuilder(256);
		stringBuilder.Append('{');
		stringBuilder.Append("\"type\":\"frame\",");
		stringBuilder.Append("\"version\":1,");
		stringBuilder.Append($"\"view\":{view},");
		stringBuilder.Append($"\"frameId\":{frameId},");
		stringBuilder.Append($"\"width\":{width},");
		stringBuilder.Append($"\"height\":{height},");
		stringBuilder.Append("\"format\":\"" + format + "\",");
		stringBuilder.Append("\"centerE\":" + Num(centerEast) + ",");
		stringBuilder.Append("\"centerN\":" + Num(centerNorth) + ",");
		stringBuilder.Append("\"rangeM\":" + Num(rangeMeters) + ",");
		stringBuilder.Append("\"headingDeg\":" + Num(headingDegrees) + ",");
		stringBuilder.Append("\"bottomUp\":true,");
		stringBuilder.Append("\"timestamp\":" + Num(DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds));
		stringBuilder.Append('}');
		byte[] bytes = Encoding.UTF8.GetBytes(stringBuilder.ToString());
		int num = 4 + bytes.Length + 4 + pixels.Length;
		byte[] array = ArrayPool<byte>.Shared.Rent(num);
		WriteU32(array, 0, (uint)bytes.Length);
		Buffer.BlockCopy(bytes, 0, array, 4, bytes.Length);
		int num2 = 4 + bytes.Length;
		WriteU32(array, num2, (uint)pixels.Length);
		Buffer.BlockCopy(pixels, 0, array, num2 + 4, pixels.Length);
		Enqueue(new OutgoingMessage
		{
			Buffer = array,
			Length = num,
			Pooled = true
		});
	}

	public void SendJson(string type, string json)
	{
		string s = "{\"type\":\"" + type + "\",\"version\":1}";
		Send(Frame(Encoding.UTF8.GetBytes(s), Encoding.UTF8.GetBytes(json ?? "{}")));
	}

	public void SendClientCommand(string action)
	{
		SendJson("command", "{\"action\":\"" + action + "\"}");
	}

	private static byte[] Frame(byte[] header, byte[] payload)
	{
		byte[] array = new byte[4 + header.Length + 4 + payload.Length];
		WriteU32(array, 0, (uint)header.Length);
		Buffer.BlockCopy(header, 0, array, 4, header.Length);
		int num = 4 + header.Length;
		WriteU32(array, num, (uint)payload.Length);
		Buffer.BlockCopy(payload, 0, array, num + 4, payload.Length);
		return array;
	}

	private static void WriteU32(byte[] buffer, int offset, uint value)
	{
		buffer[offset] = (byte)value;
		buffer[offset + 1] = (byte)(value >> 8);
		buffer[offset + 2] = (byte)(value >> 16);
		buffer[offset + 3] = (byte)(value >> 24);
	}

	private static string Num(double value)
	{
		return value.ToString("0.####", CultureInfo.InvariantCulture);
	}

	private void AcceptLoop()
	{
		while (_running)
		{
			try
			{
				TcpClient client = _listener.AcceptTcpClient();
				client.NoDelay = true;
				CloseClient();
				lock (_clientLock)
				{
					_client = client;
					_stream = client.GetStream();
				}
				_log.LogInfo((object)"[SimpleATC] map link client connected");
				_readThread = new Thread(() =>
				{
					ReadLoop(client);
				})
				{
					IsBackground = true,
					Name = "SimpleATC Map Read"
				};
				_writeThread = new Thread(() =>
				{
					WriteLoop(client);
				})
				{
					IsBackground = true,
					Name = "SimpleATC Map Write"
				};
				_readThread.Start();
				_writeThread.Start();
				DrainOutgoing();
			}
			catch (ObjectDisposedException)
			{
				break;
			}
			catch (SocketException)
			{
				if (!_running)
				{
					break;
				}
			}
			catch (Exception ex3)
			{
				if (_running)
				{
					_log.LogWarning((object)("[SimpleATC] map accept failed: " + ex3.Message));
				}
			}
		}
	}

	private void ReadLoop(TcpClient client)
	{
		byte[] array = new byte[8192];
		StringBuilder stringBuilder = new StringBuilder();
		try
		{
			NetworkStream stream = client.GetStream();
			while (_running && client.Connected)
			{
				int num = stream.Read(array, 0, array.Length);
				if (num <= 0)
				{
					break;
				}
				stringBuilder.Append(Encoding.UTF8.GetString(array, 0, num));
				while (true)
				{
					string text = stringBuilder.ToString();
					int num2 = text.IndexOf('\n');
					if (num2 < 0)
					{
						break;
					}
					string text2 = text.Substring(0, num2).Trim();
					stringBuilder.Remove(0, num2 + 1);
					if (text2.Length > 0)
					{
						_commands.Enqueue(text2);
					}
				}
				if (stringBuilder.Length > 16384)
				{
					stringBuilder.Clear();
				}
			}
		}
		catch (Exception ex)
		{
			if (_running)
			{
				_log.LogDebug((object)("[SimpleATC] map read closed: " + ex.Message));
			}
		}
		finally
		{
			CloseClient();
		}
	}

	private void WriteLoop(TcpClient client)
	{
		try
		{
			NetworkStream stream = client.GetStream();
			while (_running && client.Connected)
			{
				if (!_outgoing.TryDequeue(out var result))
				{
					Thread.Sleep(2);
					continue;
				}
				try
				{
					stream.Write(result.Buffer, 0, result.Length);
				}
				finally
				{
					if (result.Pooled)
					{
						ArrayPool<byte>.Shared.Return(result.Buffer, false);
					}
				}
			}
		}
		catch (Exception ex)
		{
			if (_running)
			{
				_log.LogDebug((object)("[SimpleATC] map write closed: " + ex.Message));
			}
		}
		finally
		{
			CloseClient();
		}
	}

	private void CloseClient()
	{
		lock (_clientLock)
		{
			try
			{
				_stream?.Close();
			}
			catch
			{
			}
			try
			{
				_client?.Close();
			}
			catch
			{
			}
			_stream = null;
			_client = null;
		}
		DrainOutgoing();
	}
}
