namespace VotingClient
{
	using System;
	using System.Collections.Generic;
	using System.Drawing;
	using System.Linq;
	using System.Windows.Forms;
	using Core;
	using VotingCommon.Core;

	public class MainForm : Form
	{
		private readonly ServerConnection _conn = new ServerConnection();
		private readonly List<KeyValuePair<int, string>> _candidates = new List<KeyValuePair<int, string>>();
		private readonly Timer _autoTimer = new Timer();
		private readonly Timer _pingTimer = new Timer();

		private TextBox? _txtHost, _txtPort, _txtStationId, _txtStationName;
		private Button? _btnConnect;
		private Label? _lblStatus;
		private ComboBox? _cmbCandidates;
		private Button? _btnVote;
		private Label? _lblVoterId;
		private NumericUpDown? _numInterval, _numVoters;
		private Button? _btnAutoStart, _btnAutoStop;
		private Label? _lblAutoProgress, _lblStats;
		private RichTextBox? _txtLog;

		private int _stationId = -1;
		private int _voterSeq;
		private int _autoSent, _autoTarget;
		private bool _autoRunning;
		private DateTime _voteSentAt;

		public MainForm()
		{
			Text = "Клиент имитатора системы подсчёта голосов (участковая комиссия)";
			ClientSize = new Size(790, 660);
			MinimumSize = new Size(700, 560);

			BuildUi();

			_conn.frameReceived += frame => InvokeSafe(() =>
			{
				try { HandleFrame(frame); }
				catch (Exception _ex) { Log("Ошибка обработки кадра: " + _ex.Message); }
			});
			_conn.disconnected += msg => InvokeSafe(() =>
			{
				Log(msg);
				SetConnectedState(false);
			});

			_autoTimer.Tick += (s, e) => AutoTick();

			_pingTimer.Interval = 5000;
			_pingTimer.Tick += (s, e) =>
			{
				if (_conn.Connected)
					_conn.Send(new Frame { Command = Protocol.Command.Ping, Payload = Payloads.Empty });
			};
			_pingTimer.Start();
		}

		// ---------- Интерфейс ----------

		private void BuildUi()
		{
			GroupBox _grpConn = new GroupBox
			{
				Text = "Подключение",
				Left = 10,
				Top = 35,
				Width = 765,
				Height = 95,
				Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
			};
			GroupBox _grpVote = new GroupBox
			{
				Text = "Голосование",
				Left = 10,
				Top = 137,
				Width = 765,
				Height = 190,
				Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
			};

			GroupBox _grpLog = new GroupBox
			{
				Text = "Журнал",
				Left = 10,
				Top = 334,
				Width = 765,
				Height = 316,
				Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
			};

			// --- Подключение ---
			_grpConn.Controls.Add(new Label { Text = "IP сервера:", Left = 15, Top = 27, Width = 80 });
			_txtHost = new TextBox { Left = 100, Top = 24, Width = 120, Text = "127.0.0.1" };
			_grpConn.Controls.Add(_txtHost);

			_grpConn.Controls.Add(new Label { Text = "Порт:", Left = 240, Top = 27, Width = 45 });
			_txtPort = new TextBox { Left = 290, Top = 24, Width = 70, Text = "5000" };
			_grpConn.Controls.Add(_txtPort);

			_grpConn.Controls.Add(new Label { Text = "№ участка:", Left = 380, Top = 27, Width = 80 });
			_txtStationId = new TextBox { Left = 465, Top = 24, Width = 60, Text = "1" };
			_grpConn.Controls.Add(_txtStationId);

			_grpConn.Controls.Add(new Label { Text = "Название:", Left = 545, Top = 27, Width = 70 });
			_txtStationName = new TextBox { Left = 615, Top = 24, Width = 130, Text = "УИК-1" };
			_grpConn.Controls.Add(_txtStationName);

			_btnConnect = new Button { Text = "Подключиться", Left = 15, Top = 58, Width = 150 };
			_btnConnect.Click += (s, e) => ToggleConnection();
			_grpConn.Controls.Add(_btnConnect);

			_lblStatus = new Label
			{
				Text = "Не подключено",
				Left = 180,
				Top = 63,
				Width = 560,
				ForeColor = Color.DarkRed
			};
			_grpConn.Controls.Add(_lblStatus);

			// --- Голосование ---
			_grpVote.Controls.Add(new Label { Text = "Кандидат:", Left = 15, Top = 30, Width = 70 });
			_cmbCandidates = new ComboBox
			{
				Left = 90,
				Top = 27,
				Width = 250,
				DropDownStyle = ComboBoxStyle.DropDownList,
				Enabled = false
			};
			_grpVote.Controls.Add(_cmbCandidates);

			_btnVote = new Button { Text = "Отдать голос", Left = 355, Top = 25, Width = 130, Enabled = false };
			_btnVote.Click += (s, e) => SendVote();
			_grpVote.Controls.Add(_btnVote);

			_lblVoterId = new Label { Text = "Избиратель: —", Left = 500, Top = 30, Width = 250 };
			_grpVote.Controls.Add(_lblVoterId);

			_grpVote.Controls.Add(new Label { Text = "Интервал, мс:", Left = 15, Top = 70, Width = 90 });
			_numInterval = new NumericUpDown
			{
				Left = 105,
				Top = 67,
				Width = 80,
				Minimum = 50,
				Maximum = 60000,
				Increment = 50,
				Value = 300
			};
			_grpVote.Controls.Add(_numInterval);

			_grpVote.Controls.Add(new Label { Text = "Число избирателей:", Left = 200, Top = 70, Width = 120 });
			_numVoters = new NumericUpDown
			{
				Left = 320,
				Top = 67,
				Width = 80,
				Minimum = 1,
				Maximum = 100000,
				Value = 100
			};
			_grpVote.Controls.Add(_numVoters);

			_btnAutoStart = new Button { Text = "Авто: старт", Left = 415, Top = 65, Width = 110, Enabled = false };
			_btnAutoStart.Click += (s, e) => StartAuto();
			_grpVote.Controls.Add(_btnAutoStart);

			_btnAutoStop = new Button { Text = "Авто: стоп", Left = 535, Top = 65, Width = 110, Enabled = false };
			_btnAutoStop.Click += (s, e) => StopAuto();
			_grpVote.Controls.Add(_btnAutoStop);

			_lblAutoProgress = new Label { Text = "Автоматически отправлено: 0", Left = 655, Top = 70, Width = 100 };
			_grpVote.Controls.Add(_lblAutoProgress);

			_lblStats = new Label
			{
				Text = "Статистика сервера: нет данных",
				Left = 15,
				Top = 110,
				Width = 730,
				Height = 60
			};
			_grpVote.Controls.Add(_lblStats);

			// --- Журнал ---
			_txtLog = new RichTextBox
			{
				Dock = DockStyle.Fill,
				ReadOnly = true,
				BackColor = Color.White,
				Font = new Font("Consolas", 9f)
			};
			_grpLog.Controls.Add(_txtLog);

			Controls.Add(_grpConn);
			Controls.Add(_grpVote);
			Controls.Add(_grpLog);

			MenuStrip _menu = new MenuStrip();
			ToolStripMenuItem _miHelp = new ToolStripMenuItem("Справка");
			_miHelp.DropDownItems.Add("Руководство пользователя", null, (s, e) => ShowHelp());
			_miHelp.DropDownItems.Add("О программе", null, (s, e) => ShowAbout());
			_menu.Items.Add(_miHelp);
			MainMenuStrip = _menu;
			Controls.Add(_menu);
		}

		// ---------- Подключение ----------

		private void ToggleConnection()
		{
			if (_conn.Connected) { Disconnect(); return; }
			Connect();
		}

		private void Connect()
		{
			if (!int.TryParse(_txtPort!.Text.Trim(), out int _port) || _port < 1 || _port > 65535)
			{ MessageBox.Show("Некорректный порт."); return; }

			if (!int.TryParse(_txtStationId!.Text.Trim(), out int _stationId) || _stationId < 1)
			{ MessageBox.Show("Некорректный номер участка."); return; }

			try { _conn.Connect(_txtHost!.Text.Trim(), _port); }
			catch (Exception _ex)
			{
				MessageBox.Show("Не удалось подключиться: " + _ex.Message, "Ошибка",
					MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}

			this._stationId = _stationId;
			_voterSeq = 0;

			_conn.Send(new Frame
			{
				Command = Protocol.Command.Register,
				Payload = Payloads.BuildRegister(_stationId, _txtStationName!.Text.Trim())
			});

			Log("Подключено к " + _txtHost.Text.Trim() + ":" + _port +
				", отправлена регистрация участка №" + _stationId);
			_btnConnect!.Text = "Отключиться";
			_lblStatus!.Text = "Ожидание подтверждения регистрации...";
			_lblStatus.ForeColor = Color.DarkOrange;
		}

		private void Disconnect()
		{
			StopAuto();
			try
			{
				if (_stationId >= 0)
					_conn.Send(new Frame
					{
						Command = Protocol.Command.Bye,
						Payload = Payloads.BuildBye(_stationId)
					});
			}
			catch { /* соединение уже могло разорваться */ }

			_conn.Close();
			SetConnectedState(false);
			Log("Соединение закрыто");
		}

		private void SetConnectedState(bool connected)
		{
			_btnConnect!.Text = connected ? "Отключиться" : "Подключиться";
			_txtHost!.Enabled = _txtPort!.Enabled = _txtStationId!.Enabled = _txtStationName!.Enabled = !connected;
			if (!connected)
			{
				_cmbCandidates!.Enabled = _btnVote!.Enabled = false;
				_btnAutoStart!.Enabled = _btnAutoStop!.Enabled = false;
				_lblStatus!.Text = "Не подключено";
				_lblStatus.ForeColor = Color.DarkRed;
			}
		}

		// ---------- Обработка кадров сервера ----------

		private void HandleFrame(Frame f)
		{
			switch (f.Command)
			{
				case Protocol.Command.RegisterOk:
					{
						(int _stationId, List<(int id, string name)>? _list) = Payloads.ParseRegisterOk(f.Payload);
						_candidates.Clear();
						_cmbCandidates!.Items.Clear();

						foreach ((int _id, string? _name) in _list)
						{
							_candidates.Add(new KeyValuePair<int, string>(_id, _name));
							_cmbCandidates.Items.Add(_name);
						}
						if (_cmbCandidates.Items.Count > 0) _cmbCandidates.SelectedIndex = 0;

						_cmbCandidates.Enabled = _btnVote!.Enabled = _btnAutoStart!.Enabled = true;
						_lblStatus!.Text = "Зарегистрирован участок №" + _stationId;
						_lblStatus.ForeColor = Color.DarkGreen;
						Log("Регистрация подтверждена. Кандидаты: " +
							string.Join(", ", _list.ConvertAll(c => c.name)));
						break;
					}

				case Protocol.Command.VoteOk:
					{
						string _voterId = Payloads.ParseVoteOk(f.Payload);
						double _rtt = (DateTime.Now - _voteSentAt).TotalMilliseconds;
						_lblStatus!.Text = "Последний отклик сервера: " + _rtt.ToString("F1") + " мс";
						if (!_autoRunning)
							Log("Голос " + _voterId + " принят (отклик " + _rtt.ToString("F1") + " мс)");
						break;
					}

				case Protocol.Command.VoteRejected:
					{
						(string? _voterId, Protocol.RejectReason _reason) = Payloads.ParseVoteRej(f.Payload);
						string _text = _reason switch
						{
							Protocol.RejectReason.UnknownCandidate => "неизвестный кандидат",
							Protocol.RejectReason.DuplicateVote => "повторный голос",
							Protocol.RejectReason.InvalidStation => "некорректный участок",
							_ => "некорректные данные"
						};
						Log("Голос " + _voterId + " отклонён: " + _text);
						break;
					}

				case Protocol.Command.Stats:
					{
						(long _total, long _rejected, int _online, List<(int id, int votes)>? _per) = Payloads.ParseStats(f.Payload);
						List<string> _parts = new List<string>(_per.Count);
						foreach ((int _id, int _votes) in _per)
						{
							KeyValuePair<int, string> _cand = _candidates.FirstOrDefault(c => c.Key == _id);
							string _name = string.IsNullOrEmpty(_cand.Value) ? ("#" + _id) : _cand.Value;
							_parts.Add(_name + ": " + _votes);
						}
						_lblStats!.Text = "Всего голосов: " + _total +
										 "; отклонено: " + _rejected +
										 "; участков на связи: " + _online + "\r\n" +
										 string.Join("; ", _parts);
						break;
					}

				case Protocol.Command.Error:
					{
						(int _code, string? _msg) = Payloads.ParseError(f.Payload);
						Log("Ошибка сервера [" + _code + "]: " + _msg);
						break;
					}

				case Protocol.Command.Pong:
					break;
			}
		}

		// ---------- Голосование ----------

		private void SendVote()
		{
			if (!_conn.Connected) { Log("Нет соединения с сервером"); return; }
			if (_cmbCandidates!.SelectedIndex < 0 || _candidates.Count == 0) return;

			int _candidateId = _candidates[_cmbCandidates.SelectedIndex].Key;
			string _candidateName = _candidates[_cmbCandidates.SelectedIndex].Value;
			string _voterId = "S" + _stationId + "-" + (++_voterSeq);

			_voteSentAt = DateTime.Now;
			_conn.Send(new Frame
			{
				Command = Protocol.Command.Vote,
				Payload = Payloads.BuildVote(_stationId, _voterId, _candidateId)
			});
			_lblVoterId!.Text = "Избиратель: " + _voterId;

			if (!_autoRunning)
				Log("Отправлен голос " + _voterId + " за «" + _candidateName + "»");
		}

		private void StartAuto()
		{
			if (!_conn.Connected) { Log("Нет соединения с сервером"); return; }

			_autoSent = 0;
			_autoTarget = (int)_numVoters!.Value;
			_autoRunning = true;
			_btnAutoStart!.Enabled = false;
			_btnAutoStop!.Enabled = true;
			_autoTimer.Interval = (int)_numInterval!.Value;
			_autoTimer.Start();

			Log("Авторежим: " + _autoTarget + " избирателей, интервал " + _autoTimer.Interval + " мс");
		}

		private void AutoTick()
		{
			if (_autoSent >= _autoTarget) { StopAuto(); return; }
			SendVote();
			_autoSent++;
			_lblAutoProgress!.Text = "Автоматически отправлено: " + _autoSent;
		}

		private void StopAuto()
		{
			if (!_autoRunning) return;
			_autoTimer.Stop();
			_autoRunning = false;
			_btnAutoStart!.Enabled = _conn.Connected;
			_btnAutoStop!.Enabled = false;
			Log("Авторежим остановлен (отправлено " + _autoSent + ")");
		}

		// ---------- Вспомогательные ----------

		private void InvokeSafe(Action action)
		{
			if (InvokeRequired) BeginInvoke(action);
			else action();
		}

		private void Log(string text)
		{
			if (_txtLog!.TextLength > 200000) _txtLog.Clear();
			_txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss.fff") + "] " + text + Environment.NewLine);
		}

		private static void ShowHelp()
		{
			MessageBox.Show(
				"Клиент имитатора системы подсчёта голосов (терминал участковой комиссии).\n\n" +
				"1. Задайте IP и порт сервера, номер и название участка, нажмите «Подключиться».\n" +
				"2. После подтверждения регистрации станет доступен список кандидатов.\n" +
				"3. «Отдать голос» — отправить один голос выбранному кандидату.\n" +
				"4. «Авто: старт» — имитация потока избирателей: программа отправит заданное\n" +
				"   число голосов с заданным интервалом.\n" +
				"5. В строке состояния отображается время отклика сервера на последний голос.\n" +
				"6. В блоке статистики — периодически рассылаемые сервером итоги.\n" +
				"7. Каждые 5 секунд клиент отправляет PING (контроль соединения).\n\n" +
				"Транспорт: TCP. Протокол: бинарные кадры с контрольной суммой CRC-32.",
				"Руководство пользователя");
		}

		private static void ShowAbout()
		{
			MessageBox.Show(
				"Имитатор системы подсчёта голосов на выборах (клиент)\n" +
				"Расчётно-графическое задание по курсу\n" +
				"«Проектирование систем реального времени»\n\n" +
				"Разработали: студенты группы ПМИМ-51:\n" +
				"\tБуданцев Д.;\n\tКошелев К;\n\tСтрижов В\n"+
				"Год: 2026\n" +
				"Среда разработки: Microsoft Visual Code, C# (.NET, WinForms)\n" +
				"Взаимодействие с сервером: TCP, бинарный протокол с контрольными суммами",
				"О программе");
		}
	}
}
