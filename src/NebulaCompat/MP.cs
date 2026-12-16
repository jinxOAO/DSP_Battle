using DSPCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static DSP_Battle.DspBattlePlugin;

namespace DSP_Battle
{
    internal static class MP
    {
        private const string Protocol = "3";
        private const string Prefix = GUID + ".mp" + Protocol + ".";
        private const string AutoFire = Prefix + "autoFire";
        private const string Snapshot = "snapshot";
        private static readonly Dictionary<ushort, long> requests = new Dictionary<ushort, long>();
        private static readonly Dictionary<ushort, long> snapshotTicks = new Dictionary<ushort, long>();
        private static readonly Dictionary<string, long> received = new Dictionary<string, long>();
        private static readonly List<Section> sections = new List<Section>();
        private static long room, sequence, baseline;
        private static ModContext mod;
        private static HostCommand<long> requestSnapshot;
        private static bool ready, loading, clientSession, lobby;
        private static ushort assignedId;
        internal static ushort LocalPlayerId => assignedId != 0 ? assignedId : Multiplayer.Session.LocalPlayerId;
        private static int refreshIn;
        internal static bool Active => Multiplayer.IsMultiplayerActive;
        internal static bool IsClient => Multiplayer.IsClient;
        internal static bool IsHost => Multiplayer.IsHost;
        internal static bool Ready => !loading && !DSPGame.IsMenuDemo && GameMain.isRunning && (!IsClient || ready);

        private sealed class Section
        {
            internal string Name;
            internal Action<BinaryWriter> Write;
            internal Action<BinaryReader> Read;
            internal byte[] Last;
        }

        internal static void Register(ModContext context)
        {
            mod = context;
            // 开局和入侵由主机决定，本地偏好随时可改，握手只比较模组与协议版本。
            mod.RegisterModSyncWhenWorldReady(Configs.versionString + "/" + Protocol, WriteJoin, ReadJoin);
            var assault = RegisterSection("assault", AssaultSync.Write, AssaultSync.Read);
            mod.RegisterStateChange(AutoFire, reader =>
            {
                if (!Ready || !AssaultController.voidInvasionEnabled || reader.BaseStream.Length != sizeof(long) + 1
                    || reader.ReadInt64() != room) return false;
                byte value = reader.ReadByte();
                if (value > 1) return false;
                StarCannonAutoFire.autoFireEnabled = value != 0;
                StarCannonAutoFire.RefreshUI();
                // DSPCore 转发时排除发起者。下一份主机快照也要确认两次发布之间的连续切换。
                if (IsHost) assault.Last = null;
                return true;
            });
            Multiplayer.OnSessionChanged(session =>
            {
                if (session.IsActive)
                {
                    clientSession |= session.IsClient;
                    if (session.LocalPlayerId != 0) assignedId = session.LocalPlayerId;
                    if (session.IsHost) EnsureRoom();
                    return;
                }
                if (!clientSession) BombSync.EndSession();
                Reset();
                if (!clientSession && GameMain.isRunning && GameMain.mainPlayer?.mecha != null) Bonuses.Adopt();
                assignedId = 0;
                lobby = false;
                if (clientSession)
                {
                    AssaultController.assaultHives.Clear();
                    AssaultController.voidInvasionEnabled = AssaultController.assaultActive = false;
                    AssaultController.modifierEnabled = StarCannonAutoFire.autoFireEnabled = false;
                    EventSystem.recorder = null;
                    EventSystem.tickFromLastRelic = 0;
                    EventSystem.probabilityForNewEvent = 0;
                    Relic.canSelectNewRelic = false;
                    Relic.rollCount = Relic.resurrectCoinCount = Relic.trueDamageActive = 0;
                    Array.Clear(Relic.modifierByEvent, 0, Relic.modifierByEvent.Length);
                    for (int i = 0; i < Relic.alternateRelics.Length; i++) Relic.alternateRelics[i] = -1;
                    Array.Clear(Relic.relics, 0, Relic.relics.Length);
                    Relic.recordRelics.Clear();
                    Array.Clear(SkillPoints.skillLevelL, 0, SkillPoints.skillLevelL.Length);
                    Array.Clear(SkillPoints.skillLevelR, 0, SkillPoints.skillLevelR.Length);
                    Rank.rank = Rank.exp = Rank.maxRankHistory = SkillPoints.totalPoints = 0;
                    RelicFunctionPatcher.RefreshMegaStructures();
                    RelicFunctionPatcher.RefreshCargoAccIncTable();
                    Configs.combatState = 0;
                    BombSync.Reset();
                    RendererSphere.DestroyAll();
                    WormholeRenderer.Reset();
                    clientSession = false;
                }
            });
            Multiplayer.OnPlayerLeft(player =>
            {
                snapshotTicks.Remove(player);
                requests.Remove(player);
                BombSync.PlayerLeft(player);
                DropletSync.PlayerLeft(player);
            });
            Lifecycle.OnBeforeLoad(_ => loading = true);
            Lifecycle.OnAfterLoad(() => loading = false);
            Lifecycle.OnNewGame(() => loading = false);
            requestSnapshot = mod.RegisterHostCommand<long>("mp" + Protocol + "." + Snapshot, (requestRoom, player) =>
            {
                if (requestRoom != room || !IsRemotePlayer(player)) return;
                if (snapshotTicks.TryGetValue(player, out long last) && GameMain.gameTick - last < 60) return;
                snapshotTicks[player] = GameMain.gameTick;
                Send(Snapshot, w => { w.Write(player); WriteState(w); }, player);
            });
            RegisterPacket(Snapshot, reader =>
            {
                assignedId = reader.ReadUInt16();
                ReadState(reader);
                ready = true;
                refreshIn = 0;
            });
            RegisterSection("progress", ProgressSync.Write, ProgressSync.Read);
            RegisterSection("relics", ProgressSync.WriteRelics, ProgressSync.ReadRelics);
            RegisterSection("stars", ProgressSync.WriteStars, ProgressSync.ReadStars);
            RegisterSection("event", ProgressSync.WriteEvent, ProgressSync.ReadEvent);
            RegisterSection("bombs", BombSync.Write, BombSync.Read);
            AssaultSync.Register();
            Transactions.Register();
            ProductionSync.Register();
            BombSync.Register();
            DropletSync.Register();
        }

        private static Section RegisterSection(string name, Action<BinaryWriter> write, Action<BinaryReader> read)
        {
            var section = new Section { Name = name, Write = write, Read = read };
            sections.Add(section);
            RegisterPacket(name, read);
            return section;
        }

        internal static void Reset()
        {
            if (!IsHost || !lobby) room = 0;
            baseline = 0;
            ready = false;
            refreshIn = 0;
            sequence = 0;
            received.Clear();
            requests.Clear();
            snapshotTicks.Clear();
            foreach (var section in sections) section.Last = null;
            Transactions.Reset();
            ProductionSync.Reset();
            DropletSync.Reset();
            ProgressSync.Reset();
        }

        private static void EnsureRoom()
        {
            if (room == 0) room = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 0);
        }

        private static void WriteJoin(BinaryWriter w)
        {
            EnsureRoom();
            w.Write(room);
            w.Write(sequence);
            // 房主仍在选星界面时只交换协议和房间号，等游戏开始后再发完整快照。
            lobby = DSPGame.IsMenuDemo || !GameMain.isRunning || GameMain.data?.spaceSector == null
                || GameMain.mainPlayer?.mecha == null || EventSystem.recorder == null || Configs.wavePerStar == null;
            if (!lobby) WriteState(w);
        }

        private static void ReadJoin(BinaryReader r)
        {
            clientSession = true;
            room = r.ReadInt64();
            baseline = r.ReadInt64();
            // DSPCore 已执行 IntoOtherSave。首帧再向主机补取载入期间的变化和本机编号。
            refreshIn = 1;
            if (r.BaseStream.Position < r.BaseStream.Length) ReadState(r);
        }

        private static void WriteState(BinaryWriter w)
        {
            foreach (var section in sections) section.Write(w);
            DropletSync.Write(w);
        }

        private static void ReadState(BinaryReader r)
        {
            foreach (var section in sections) section.Read(r);
            DropletSync.Read(r);
        }

        internal static void Tick(long tick)
        {
            if (!Active || loading || DSPGame.IsMenuDemo || !GameMain.isRunning || GameMain.data?.spaceSector == null
                || GameMain.galaxy?.stars == null || GameMain.galaxy.starCount == 0 || GameMain.mainPlayer?.mecha == null
                || GameMain.history == null || GameMain.data.dysonSpheres == null || EventSystem.recorder == null) return;
            if (IsClient)
            {
                if (refreshIn > 0 && --refreshIn == 0)
                {
                    refreshIn = 180;
                    requestSnapshot.Invoke(room);
                }
                if (!ready) return;
                AssaultSync.Tick();
                ProgressSync.RefreshLocalItems();
            }
            if (IsHost) lobby = false;
            DropletSync.Tick();
            if (IsHost && tick % 15 == 0) ProductionSync.Flush();
            if (IsHost && tick % 30 == 0) Publish();
        }

        internal static void Publish()
        {
            if (!IsHost || !Ready) return;
            foreach (var section in sections)
            {
                byte[] data = Multiplayer.Write(section.Write);
                if (section.Last != null && data.SequenceEqual(section.Last)) continue;
                if (Send(section.Name, w => w.Write(data))) section.Last = data;
            }
        }

        internal static bool SendAutoFire(bool enabled)
        {
            if (!Ready || !AssaultController.voidInvasionEnabled) return false;
            if (IsHost) EnsureRoom();
            return Multiplayer.SendStateChange(AutoFire, w =>
            {
                w.Write(room);
                w.Write(enabled);
            });
        }

        internal static bool Request(string name, Action<BinaryWriter> write)
        {
            return IsClient && Ready && room != 0 && Multiplayer.SendHostRelay(Prefix + name, Encode(write));
        }

        private static bool IsRemotePlayer(ushort player)
        {
            if (!IsHost || !Ready || room == 0 || player == 0 || player == LocalPlayerId) return false;
            var players = Multiplayer.Session.Players;
            return players.Count == 0 || players.Contains(player);
        }

        internal static void RegisterRelay(string name, int maxBytes, Action<BinaryReader, ushort> handle)
        {
            mod.RegisterHostRelay(Prefix + name, (bytes, context) =>
            {
                ushort player = context.SenderPlayerId;
                if (context.IsLocalEcho || context.SenderIsHost || bytes.Length < 16 || bytes.Length > 16 + maxBytes
                    || !IsRemotePlayer(player)) return;
                try
                {
                    Multiplayer.Read(bytes, r =>
                    {
                        if (r.ReadInt64() != room) return;
                        long number = r.ReadInt64();
                        requests.TryGetValue(player, out long last);
                        if (number <= last) return;
                        requests[player] = number;
                        handle(r, player);
                    });
                }
                catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is FormatException)
                {
                    Diagnostics.Warn(GUID, name, ex.Message);
                }
            });
        }

        private static byte[] Encode(Action<BinaryWriter> write)
        {
            EnsureRoom();
            return Multiplayer.Write(w => { w.Write(room); w.Write(++sequence); write(w); });
        }

        internal static bool Send(string name, Action<BinaryWriter> write, ushort player = 0)
        {
            if (!IsHost) return false;
            byte[] bytes = Encode(write);
            return player == 0 ? Multiplayer.SendPacket(Prefix + name, bytes) : Multiplayer.SendPacketToPlayer(player, Prefix + name, bytes);
        }

        internal static bool SendPlanet(string name, Action<BinaryWriter> write, int planetId)
        {
            return IsHost && Multiplayer.SendPacket(Prefix + name, Encode(write), MultiplayerSendTarget.Planet, planetId);
        }

        internal static void RegisterPacket(string name, Action<BinaryReader> handle)
        {
            mod.RegisterPacket(Prefix + name, (bytes, context) =>
            {
                if (!IsClient || !context.SenderIsHost || context.IsLocalEcho || bytes.Length < 16) return;
                if (name == Snapshot ? refreshIn == 0 || loading || !GameMain.isRunning : !Ready) return;
                Multiplayer.Read(bytes, r =>
                {
                    if (r.ReadInt64() != room) return;
                    long number = r.ReadInt64();
                    received.TryGetValue(name, out long last);
                    if (number <= last || number <= baseline) return;
                    if (name == Snapshot)
                    {
                        if (sections.Any(s => received.TryGetValue(s.Name, out long newer) && newer > number)) return;
                        foreach (var section in sections) received[section.Name] = number;
                        received[DropletSync.StatePacket] = number;
                    }
                    received[name] = number;
                    handle(r);
                });
            });
        }
    }
}
