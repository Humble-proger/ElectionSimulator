namespace VotingClient.Core
{
	using System;
	using System.Net.Sockets;
	using System.Threading;
	using VotingCommon.Core;

	public class ServerConnection
	{
		private TcpClient? _client;
		private NetworkStream? _stream;
		private Thread? _thread;
		private readonly object _writeLock = new object();

		public bool Connected => _client != null && _client.Connected;

		public event Action<Frame> frameReceived = delegate { };
		public event Action<string> disconnected = delegate { };

		public void Connect(string host, int port)
		{
			_client = new TcpClient { NoDelay = true };
			_client.Connect(host, port);
			_stream = _client.GetStream();

			_thread = new Thread(ReadLoop) { IsBackground = true, Name = "ClientReadThread" };
			_thread.Start();
		}

		private void ReadLoop()
		{
			try
			{
				while (true)
				{
					Frame? _frame = FrameCodec.ReadFrom(_stream!);
					if (_frame == null) break;
					frameReceived(_frame);
				}
			}
			catch (Exception) { /* разрыв / ошибка КС */ }
			finally
			{
				disconnected("Соединение с сервером потеряно");
				Close();
			}
		}

		public void Send(Frame frame)
		{
			byte[] _bytes = FrameCodec.Encode(frame);
			lock (_writeLock) _stream!.Write(_bytes, 0, _bytes.Length);
		}

		public void Close()
		{
			try { _client?.Close(); } catch { }
		}
	}
}
