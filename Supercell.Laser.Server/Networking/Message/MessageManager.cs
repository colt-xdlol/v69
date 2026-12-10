namespace Supercell.Laser.Server.Networking.Message;
public static class MessageManager
{
    public static void Dispatch(int id, byte[] payload, Connection connection, ref ClientAvatar avatar, Matchmaking matchmaking)
    {
        var reader = new Stream(payload);
        switch (id)
        {
            case 10100:
                connection.Send(new ServerHelloMessage(connection.crypto.Session));
                return;
            case 10101:
                if (avatar.Id != 0) throw new InvalidDataException("Already logged in");
                var login = LoginMessage.Decode(payload);
                if (login.MajorVersion != 69) throw new InvalidDataException("Expected V69 client");
                avatar = V69PlayerRepository.Login(login.AccountId, login.Token);
                connection.Send(new LoginOkMessage(avatar));
                connection.Send(new OwnHomeDataMessage(avatar));
                // Unopened Mega Boxes: the client opens them from this list (command 228).
                if (avatar.Home.RandomRewards.Count > 0) connection.Send(new RandomRewardsMessage(avatar));
                OnlineRooms.Instance.Register(connection, avatar);
                return;
            case 10108:
                connection.Send(new KeepAliveServerMessage());
                return;
        }

        if (avatar.Id == 0)
            return;
        switch (id)
        {
            case 10555:
                if (Interlocked.Increment(ref connection.ReceivedBattlePackets) <= 3)
                    Logger.Info($"V69 battle input: player={avatar.Id}, bytes={payload.Length}");
                ArenaBattles.Input(connection, payload);
                break;
            case 10177: // V70 ClientInfo: strings at +90/+98 and a VInt at +a0.
                if (payload.Length != 0)
                {
                    reader.readString();
                    reader.readString();
                    reader.readVInt();
                }
                bool udpSent = Battles.SendConnectionInfo(connection, avatar.Id);
                Logger.Info($"Battle UDP info request: player={avatar.Id}, activeBattle={udpSent}");
                break;
            case 10107: // ClientCapabilities; no response is required.
                connection.ClientPing = reader.readVInt();
                break;
            case 14366: // PlayerStatus, distinct from TeamCreate.
                OnlineRooms.Instance.SetStatus(connection, reader.readVInt());
                break;
            case 10212:
                AvatarNameHandler.Change(payload, connection, avatar);
                OnlineRooms.Instance.Refresh(connection);
                break;
            case 14102:
                new HomeMode(avatar, new HomeGameListener(connection)).ExecuteTurn(payload);
                OnlineRooms.Instance.Refresh(connection);
                break;
            case 12541: // TeamCreate
                reader.readLong();
                int roomType = reader.readVInt();
                int eventSlot = reader.readVInt();
                reader.readVInt();
                // V70 sends -1 when creating a room without an explicitly selected event.
                var roomEvent = eventSlot is -1 or 0 ? Configuration.Instance.Events.Slots.FirstOrDefault() :
                    Configuration.Instance.Events.Slots.FirstOrDefault(e => e.Slot == eventSlot);
                bool created = roomEvent != null && !matchmaking.searching() &&
                    OnlineRooms.Instance.Create(connection, avatar, roomType, Csv.firstLocation(roomEvent.Mode));
                Logger.Info($"Room create: player={avatar.Id}, type={roomType}, slot={eventSlot}, accepted={created}");
                if (!created && !OnlineRooms.Instance.Contains(connection))
                    connection.Enqueue(new Supercell.Laser.Logic.Message.Team.TeamLeftMessage(1));
                break;
            case 14881: // TeamRequestJoin: origin ID, room ID
                reader.readLong();
                int[] roomId = reader.readLong();
                if (!matchmaking.searching() && !OnlineRooms.Instance.Join(connection, avatar,
                    ((ulong)(uint)roomId[0] << 32) | (uint)roomId[1]) && !OnlineRooms.Instance.Contains(connection))
                    connection.Enqueue(new Supercell.Laser.Logic.Message.Team.TeamLeftMessage(1));
                break;
            case 14365:
                int[] invitedId = reader.readLogicLong();
                int invitedSlot = reader.readVInt();
                bool invited = OnlineRooms.Instance.Invite(connection,
                    ((ulong)(uint)invitedId[0] << 32) | (uint)invitedId[1], invitedSlot);
                Logger.Info($"Room invite: player={avatar.Id}, accepted={invited}");
                break;
            case 14479:
                int response = reader.readVInt();
                int[] invitationRoom = reader.readLong();
                reader.readBoolean(); // mute preference is not persisted yet
                bool responded = !matchmaking.searching() && OnlineRooms.Instance.Respond(connection, avatar,
                    ((ulong)(uint)invitationRoom[0] << 32) | (uint)invitationRoom[1], response);
                Logger.Info($"Room invitation response: player={avatar.Id}, response={response}, accepted={responded}");
                if (!responded && !OnlineRooms.Instance.Contains(connection))
                    connection.Enqueue(new Supercell.Laser.Logic.Message.Team.TeamLeftMessage(1));
                break;
            case 14353:
                OnlineRooms.Instance.Leave(connection);
                break;
            case 14355:
                OnlineRooms.Instance.SetReady(connection, reader.readBoolean());
                break;
            case 14361:
                OnlineRooms.Instance.SetStatus(connection, reader.readVInt());
                break;
            case 14362:
                reader.readVInt();
                int newSlot = reader.readVInt();
                var newEvent = Configuration.Instance.Events.Slots.FirstOrDefault(e => e.Slot == newSlot);
                if (newEvent != null) OnlineRooms.Instance.SetLocation(connection, Csv.firstLocation(newEvent.Mode));
                break;
            case 14363:
                int[] location = reader.readDataReference();
                int modifierCount = reader.readVInt();
                if (modifierCount < 0 || modifierCount > 30) throw new InvalidDataException("Invalid room modifiers");
                for (int i = 0; i < modifierCount; i++) reader.readVInt();
                if (location[0] == 15 && modifierCount == 0) OnlineRooms.Instance.SetLocation(connection, location[1]);
                break;
            case 18977:
                Logger.Info($"Matchmaking request: player={avatar.Id}, bytes={payload.Length}");
                reader.readVInt();
                reader.readDataReference();
                int slot = reader.readVInt();
                int count = reader.readVInt();
                if (count < 0 || count > 128)
                    throw new InvalidDataException("Invalid matchmaking roster size");
                for (int i = 0; i < count; i++)
                    reader.readDataReference();
                reader.readVInt();
                if (!OnlineRooms.Instance.StartMatchmaking(connection, avatar, matchmaking, slot))
                {
                    Logger.Warning($"Matchmaking rejected: player={avatar.Id}, slot={slot}, searching={matchmaking.searching()}, playing={Battles.playing(avatar.Id)}");
                    connection.Send(new MatchmakingCancelledMessage());
                }
                break;
            case 14106:
                matchmaking.cancel();
                break;
            case 14456:
                ArenaBattles.Leave(connection);
                connection.Send(new OwnHomeDataMessage(avatar));
                if (avatar.Home.RandomRewards.Count > 0) connection.Send(new RandomRewardsMessage(avatar));
                break;
            case 15081:
                connection.Send(new PlayerProfileMessage(avatar));
                break;
            case 14600:
                AvatarNameHandler.Check(payload, connection);
                break;
            case 14403:
                reader.readBoolean();
                int type = reader.readVInt();
                int[] brawler = reader.readDataReference();
                int extra = reader.readVInt();
                connection.Send(new LeaderboardMessage(type, brawler, extra, V69PlayerRepository.GetLeaderboard(Configuration.Instance.Leaderboard.Size)));
                break;
            case 10618:
                // Unknown V70 message: retain a bounded sample to identify its schema instead of guessing an action.
                Logger.Warning($"Unknown V70 message 10618: player={avatar.Id}, length={payload.Length}, sample={Convert.ToHexString(payload.AsSpan(0, Math.Min(payload.Length, 32)))}");
                break;
            case 38101:
                Logger.Warning($"Unknown V69 message 38101: player={avatar.Id}, length={payload.Length}, sample={Convert.ToHexString(payload.AsSpan(0, Math.Min(payload.Length, 32)))}");
                break;
            default:
                Logger.Warning($"Unhandled message {id} from player {avatar.Id}");
                break;
        }
    }
}
