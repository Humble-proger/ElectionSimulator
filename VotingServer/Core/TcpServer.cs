namespace VotingServer.Core
{
	using System;
	using System.Collections.Generic;
	using System.Net;
	using System.Net.Sockets;
	using System.Threading;
	using VotingCommon.Core;

	/// <summary>
	/// TCP-сервер: приём подключений и периодическая рассылка статистики.
	/// </summary>
	public class TcpServer
	{
		private TcpListener? _listener;
		private Thread? _acceptThread;
		private Thread? _statsThread;
		private volatile bool _running;

		private readonly List<ClientSession> _sessions = new List<ClientSession>();
		private readonly object _sessionsLock = new object();

		public ElectionModel Model { get; } = new ElectionModel();
		public int Port { get; set; } = 5000;
		public int StatsPeriodMs { get; set; } = 1000;
		public bool IsRunning => _running;

		/// <summary>Событие журнала (вызывается из рабочих потоков).</summary>
		public event Action<string> logMessage = delegate { };

		public void Start()
		{
			if (_running) return;

			_listener = new TcpListener(IPAddress.Any, Port);
			_listener.Start();
			_running = true;

			_acceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "AcceptThread" };
			_acceptThread.Start();

			_statsThread = new Thread(StatsLoop) { IsBackground = true, Name = "StatsThread" };
			_statsThread.Start();

			Log("Сервер запущен, порт " + Port);
		}

		public void Stop()
		{
			if (!_running) return;
			_running = false;

			try { _listener!.Stop(); } catch { /* уже остановлен */ }

			lock (_sessionsLock)
			{
				foreach (ClientSession _s in _sessions.ToArray()) _s.Close();
				_sessions.Clear();
			}
			Log("Сервер остановлен");
		}

		private void AcceptLoop()
		{
			while (_running)
			{
				try
				{
					TcpClient _client = _listener!.AcceptTcpClient();
					_client.NoDelay = true;
					ClientSession _session = new ClientSession(_client, this);
					lock (_sessionsLock) _sessions.Add(_session);
					_session.Start();
					Log("Подключение: " + _client.Client.RemoteEndPoint);
				}
				catch (Exception)
				{
					if (!_running) break; // штатная остановка сервера
				}
			}
		}

		private void StatsLoop()
		{
			while (_running)
			{
				Thread.Sleep(Math.Max(100, StatsPeriodMs));
				if (!_running) break;
				BroadcastStats();
			}
		}

		public void BroadcastStats()
		{
			Frame _frame = new Frame
			{
				Command = Protocol.Command.Stats,
				Payload = Model.BuildStatsPayload()
			};

			ClientSession[] _copy;
			lock (_sessionsLock) _copy = _sessions.ToArray();
			foreach (ClientSession _s in _copy) _s.TrySend(_frame);
		}

		internal void RemoveSession(ClientSession session)
		{
			lock (_sessionsLock) _sessions.Remove(session);
		}

		internal void Log(string text) =>
			logMessage?.Invoke("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text);
	}
}
