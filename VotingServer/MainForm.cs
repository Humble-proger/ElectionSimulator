namespace VotingServer
{
	using System;
	using System.Drawing;
	using System.Linq;
	using System.Windows.Forms;
	using Core;
	using VotingCommon.DTOs;

	public class MainForm : Form
	{
		private readonly TcpServer _server = new TcpServer();
		private readonly Timer _uiTimer = new Timer();

		private TextBox? _txtPort;
		private TextBox? _txtCandidates;
		private NumericUpDown? _numStatsPeriod;
		private CheckBox? _chkDuplicates;
		private Button? _btnStart;
		private Button? _btnStop;
		private Label? _lblStatus;

		private DataGridView? _gridStations;
		private RichTextBox? _txtLog;

		private DataGridView? _gridResults;
		private Label? _lblTotals;

		public MainForm()
		{
			Text = "Сервер имитатора системы подсчёта голосов";
			ClientSize = new Size(900, 600);
			MinimumSize = new Size(800, 500);

			BuildTabs();
			BuildMenu();

			_server.logMessage += OnServerLog;

			_uiTimer.Interval = 500;
			_uiTimer.Tick += (s, e) => RefreshView();
			_uiTimer.Start();
		}

		// ---------- Интерфейс ----------

		private void BuildMenu()
		{
			MenuStrip _menu = new MenuStrip();
			ToolStripMenuItem _miHelp = new ToolStripMenuItem("Справка");
			_miHelp.DropDownItems.Add("Руководство пользователя", null, (s, e) => ShowHelp());
			_miHelp.DropDownItems.Add("О программе", null, (s, e) => ShowAbout());
			_menu.Items.Add(_miHelp);
			MainMenuStrip = _menu;
			Controls.Add(_menu);
		}

		private void BuildTabs()
		{
			TabControl _tabs = new TabControl { Dock = DockStyle.Fill };
			TabPage _tabSettings = new TabPage("Настройки");
			TabPage _tabMonitor = new TabPage("Мониторинг");
			TabPage _tabResults = new TabPage("Результаты");
			_tabs.TabPages.AddRange(new[] { _tabSettings, _tabMonitor, _tabResults });

			// --- Настройки ---
			_tabSettings.Controls.Add(new Label { Text = "Порт сервера:", Left = 15, Top = 22, Width = 110 });
			_txtPort = new TextBox { Left = 130, Top = 19, Width = 80, Text = "5000" };
			_tabSettings.Controls.Add(_txtPort);

			_tabSettings.Controls.Add(new Label
			{
				Text = "Список кандидатов (по одному в строке):",
				Left = 15,
				Top = 55,
				Width = 300
			});
			_txtCandidates = new TextBox
			{
				Left = 15,
				Top = 80,
				Width = 420,
				Height = 160,
				Multiline = true,
				ScrollBars = ScrollBars.Vertical,
				Text = "Кандидат А\r\nКандидат Б\r\nКандидат В"
			};
			_tabSettings.Controls.Add(_txtCandidates);

			_tabSettings.Controls.Add(new Label
			{
				Text = "Период рассылки статистики, мс:",
				Left = 15,
				Top = 255,
				Width = 230
			});
			_numStatsPeriod = new NumericUpDown
			{
				Left = 250,
				Top = 252,
				Width = 100,
				Minimum = 100,
				Maximum = 60000,
				Increment = 100,
				Value = 1000
			};
			_tabSettings.Controls.Add(_numStatsPeriod);

			_chkDuplicates = new CheckBox
			{
				Text = "Запрещать повторные голоса (проверка по ID избирателя)",
				Left = 15,
				Top = 285,
				Width = 420,
				Checked = true
			};
			_tabSettings.Controls.Add(_chkDuplicates);

			_btnStart = new Button { Text = "Запустить сервер", Left = 15, Top = 320, Width = 150 };
			_btnStart.Click += (s, e) => StartServer();
			_tabSettings.Controls.Add(_btnStart);

			_btnStop = new Button { Text = "Остановить", Left = 180, Top = 320, Width = 120, Enabled = false };
			_btnStop.Click += (s, e) => StopServer();
			_tabSettings.Controls.Add(_btnStop);

			_lblStatus = new Label
			{
				Text = "Сервер остановлен",
				Left = 15,
				Top = 360,
				Width = 400,
				ForeColor = Color.DarkRed
			};
			_tabSettings.Controls.Add(_lblStatus);

			// --- Мониторинг ---
			_gridStations = new DataGridView
			{
				Dock = DockStyle.Top,
				Height = 220,
				ReadOnly = true,
				AllowUserToAddRows = false,
				SelectionMode = DataGridViewSelectionMode.FullRowSelect,
				AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
			};
			_gridStations.Columns.Add("cId", "№ участка");
			_gridStations.Columns.Add("cName", "Название");
			_gridStations.Columns.Add("cVotes", "Отправлено голосов");
			_gridStations.Columns.Add("cOnline", "Состояние");
			_gridStations.Columns.Add("cLast", "Последняя активность");

			_txtLog = new RichTextBox
			{
				Dock = DockStyle.Fill,
				ReadOnly = true,
				BackColor = Color.White,
				Font = new Font("Consolas", 9f)
			};

			SplitContainer _split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
			_split.Panel1.Controls.Add(_gridStations);
			_split.Panel2.Controls.Add(_txtLog);
			_tabMonitor.Controls.Add(_split);

			// --- Результаты ---
			_gridResults = new DataGridView
			{
				Dock = DockStyle.Fill,
				ReadOnly = true,
				AllowUserToAddRows = false,
				AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
			};
			_gridResults.Columns.Add("rName", "Кандидат");
			_gridResults.Columns.Add("rVotes", "Голосов");
			_gridResults.Columns.Add("rPercent", "Доля, %");

			_lblTotals = new Label
			{
				Dock = DockStyle.Top,
				Height = 30,
				Text = "Всего голосов: 0",
				Font = new Font("Segoe UI", 10f, FontStyle.Bold)
			};
			_tabResults.Controls.Add(_gridResults);
			_tabResults.Controls.Add(_lblTotals);

			Controls.Add(_tabs);
		}

		// ---------- Управление сервером ----------

		private void StartServer()
		{
			if (!int.TryParse(_txtPort!.Text.Trim(), out int _port) || _port < 1 || _port > 65535)
			{
				MessageBox.Show("Некорректный номер порта.", "Ошибка",
					MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}

			List<string> _names = _txtCandidates!.Lines.Where(l => l.Trim().Length > 0).ToList();
			if (_names.Count < 2)
			{
				MessageBox.Show("Введите не менее двух кандидатов (по одному в строке).", "Ошибка",
					MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}

			_server.Model.Configure(_names);
			_server.Model.CheckDuplicates = _chkDuplicates!.Checked;
			_server.Port = _port;
			_server.StatsPeriodMs = (int)_numStatsPeriod!.Value;

			try { _server.Start(); }
			catch (Exception _ex)
			{
				MessageBox.Show("Не удалось запустить сервер: " + _ex.Message, "Ошибка",
					MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}

			_btnStart!.Enabled = false;
			_btnStop!.Enabled = true;
			_txtPort.Enabled = _txtCandidates.Enabled = _numStatsPeriod.Enabled = _chkDuplicates.Enabled = false;
			_lblStatus!.Text = "Сервер работает, порт " + _port;
			_lblStatus.ForeColor = Color.DarkGreen;
		}

		private void StopServer()
		{
			_server.Stop();
			_btnStart!.Enabled = true;
			_btnStop!.Enabled = false;
			_txtPort!.Enabled = _txtCandidates!.Enabled = _numStatsPeriod!.Enabled = _chkDuplicates!.Enabled = true;
			_lblStatus!.Text = "Сервер остановлен";
			_lblStatus.ForeColor = Color.DarkRed;
		}

		// ---------- Обновление интерфейса ----------

		private void RefreshView()
		{
			List<StationInfo> _stations = _server.Model.GetStations();
			_gridStations!.Rows.Clear();
			foreach (StationInfo _s in _stations)
			{
				_gridStations.Rows.Add(
					_s.Id, _s.Name, _s.VotesSent,
					_s.Online ? "на связи" : "отключена",
					_s.LastActivity.ToString("HH:mm:ss"));
			}

			List<Candidate> _candidates = _server.Model.GetCandidates();
			long _total = _server.Model.TotalVotes;
			_gridResults!.Rows.Clear();
			foreach (Candidate _c in _candidates)
			{
				double _percent = _total > 0 ? 100.0 * _c.Votes / _total : 0.0;
				_gridResults.Rows.Add(_c.Name, _c.Votes, _percent.ToString("F1"));
			}
			_lblTotals!.Text = "Всего голосов: " + _total +
							  "; отклонено: " + _server.Model.RejectedVotes +
							  "; кандидатов: " + _candidates.Count;
		}

		private void OnServerLog(string text)
		{
			if (InvokeRequired) { BeginInvoke(new Action<string>(OnServerLog), text); return; }
			if (_txtLog!.TextLength > 200000) _txtLog.Clear();
			_txtLog.AppendText(text + Environment.NewLine);
		}

		// ---------- Справка ----------

		private void ShowHelp()
		{
			MessageBox.Show(
				"Сервер имитатора системы подсчёта голосов.\n\n" +
				"1. На вкладке «Настройки» задайте порт, список кандидатов, период рассылки\n" +
				"   статистики и режим проверки повторных голосов.\n" +
				"2. Нажмите «Запустить сервер».\n" +
				"3. Подключите клиентов (участковые комиссии). Вкладка «Мониторинг»\n" +
				"   показывает подключённые участки и журнал событий.\n" +
				"4. Вкладка «Результаты» отображает текущие итоги подсчёта.\n" +
				"5. Статистика автоматически рассылается всем клиентам с заданным периодом.\n\n" +
				"Транспорт: TCP. Протокол: бинарные кадры (version=0x01, command, flags,\n" +
				"checksumType, length, payload, checksum). Контрольная сумма по умолчанию — CRC-32\n" +
				"Руководство пользователя");
		}

		private void ShowAbout()
		{
			MessageBox.Show(
				"Имитатор системы подсчёта голосов на выборах (сервер)\n" +
				"Расчётно-графическое задание по курсу\n" +
				"«Проектирование систем реального времени»\n\n" +
				"Разработали: студенты группы ПМИМ-51:\n" +
				"\tБуданцев Д.;\n\tКошелев К;\n\tСтрижов В\n"+
				"Год: 2026\n" +
				"Среда разработки: Microsoft Visual Code, C# (.NET, WinForms)\n" +
				"Взаимодействие с клиентами: TCP, бинарный протокол с контрольными суммами",
				"О программе");
		}
	}
}
