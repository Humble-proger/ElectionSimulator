namespace VotingServer.Core
{
	using System.Net.Sockets;
	using System.Threading;
	using VotingCommon.Core;

	internal class ClientSession
    {
		private readonly TcpClient _client;
        private readonly NetworkStream _stream;
        private readonly TcpServer _server;
        private readonly object _writeLock = new object();
        private Thread? _thread;

        public int StationId { get; private set; } = -1;

        public ClientSession(TcpClient client, TcpServer server)
        {
            _client = client;
            _client.NoDelay = true;
            _stream = client.GetStream();
            _server = server;
        }

        public void Start()
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "SessionThread" };
            _thread.Start();
        }

        private void Run()
        {
            try
            {
                while (true)
                {
                    Frame? _frame = FrameCodec.ReadFrom(_stream);
                    if (_frame == null) break; // чистое закрытие
                    Handle(_frame);
                }
            }
            catch (Exception _ex)
            {
                _server.Log("Сессия: " + _ex.Message);
            }
            finally
            {
                Close();
                if (StationId >= 0)
                {
                    _server.Model.UnregisterStation(StationId);
                    _server.Log("Станция " + StationId + " отключилась");
                }
                _server.RemoveSession(this);
            }
        }

        private void Handle(Frame f)
        {
            switch (f.Command)
            {
                case Protocol.Command.Register:
                {
                    (int _id, string? _name) = Payloads.ParseRegister(f.Payload);
                    StationId = _id;
                    _server.Model.RegisterStation(_id, _name);
                    Send(new Frame
                    {
                        Command = Protocol.Command.RegisterOk,
                        Payload = _server.Model.BuildRegisterOkPayload(_id)
                    });
                    _server.Log($"Станция {_id} ({_name}) зарегистрирована");
                    break;
                }

                case Protocol.Command.Vote:
                {
                    if (StationId < 0)
                    {
                        SendError(1, "not registered");
                        return;
                    }
                    (int _, string? _voterId, int _candidateId) = Payloads.ParseVote(f.Payload);
                    if (_server.Model.TryVote(StationId, _voterId, _candidateId, out string? _reason))
                    {
                        Send(new Frame
                        {
                            Command = Protocol.Command.VoteOk,
                            Payload = Payloads.BuildVoteOk(_voterId)
                        });
                    }
                    else
                    {
                        Send(new Frame
                        {
                            Command = Protocol.Command.VoteRejected,
                            Payload = Payloads.BuildVoteRej(_voterId, MapReason(_reason))
                        });
                    }
                    break;
                }

                case Protocol.Command.Ping:
                    _server.Model.TouchStation(StationId);
                    Send(new Frame { Command = Protocol.Command.Pong, Payload = Payloads.Empty });
                    break;

                case Protocol.Command.Bye:
                    _server.Model.UnregisterStation(StationId);
                    _server.Log("Станция " + StationId + " завершила работу");
                    Close();
                    break;

                default:
                    SendError(2, "unknown command");
                    break;
            }
        }

        private static Protocol.RejectReason MapReason(string? reason) => reason switch
        {
            "неизвестный кандидат" => Protocol.RejectReason.UnknownCandidate,
            "повторный голос"      => Protocol.RejectReason.DuplicateVote,
            _                      => Protocol.RejectReason.InvalidPayload
        };

        private void SendError(int code, string msg)
        {
            Send(new Frame
            {
                Command = Protocol.Command.Error,
                Payload = Payloads.BuildError(code, msg)
            });
        }

        public void TrySend(Frame frame)
        {
            try { Send(frame); } catch { Close(); }
        }

        public void Send(Frame frame)
        {
            byte[] _bytes = FrameCodec.Encode(frame);
            lock (_writeLock) _stream.Write(_bytes, 0, _bytes.Length);
        }

        public void Close()
        {
            try { _client.Close(); } catch { }
        }
    }
}
