using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DSP_Battle
{
    /// <summary>
    /// 行星轰炸联机同步：按 planetId 隔离计时与状态，主机权威校验并造成伤害，
    /// 客户端只发起请求、本机消耗能量并按星球接收视觉。
    /// </summary>
    internal static class BombSync
    {
        internal const string RequestPacket = "dspbattle.bomb.req";
        internal const string HeartbeatPacket = "dspbattle.bomb.beat";
        internal const string VisualPacket = "dspbattle.bomb.vis";
        internal const string MessagePacket = "dspbattle.bomb.msg";

        private const int SnapshotVersion = 1;
        private const int SaveTailMagic = 0x424D4232;
        private const int MaxVisualEntries = 64;
        private const int RequestMinInterval = 6;
        private const int HeartbeatInterval = 30;
        private const int HeartbeatTimeout = 240;

        private const byte MsgPurgeStarted = 1;
        private const byte MsgGuideStarted = 2;
        private const byte MsgGuideStopped = 3;
        private const byte MsgNoPoints = 4;
        private const byte MsgInvalidPlanet = 5;

        internal sealed class PlanetState
        {
            public int planetId;
            public bool isPurgeBombing;
            public int purgeBombingTime;
            public int purgeCoolDown;
            public ushort purgeOwner;
            public bool isGuideBombing;
            public int guideBombingTime;
            public int guideCoolDown;
            public ushort guideOwner;

            // 仅运行时使用，不参与序列化
            public int purgeBeatFrame;
            public int guideBeatFrame;
            public Vector3 guidePosition;

            public bool HasData =>
                isPurgeBombing || isGuideBombing ||
                purgeCoolDown > 0 || guideCoolDown > 0 ||
                purgeOwner != 0 || guideOwner != 0 ||
                purgeBombingTime != 0 || guideBombingTime != 0;
        }

        private struct VisualEntry
        {
            public Vector3 pos;
            public bool purgeScale;
        }

        private static readonly Dictionary<int, PlanetState> states = new Dictionary<int, PlanetState>();
        private static readonly Dictionary<ushort, int> lastRequestFrame = new Dictionary<ushort, int>();
        private static readonly Dictionary<int, int> clientPurgeStopFrame = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> clientGuideStopFrame = new Dictionary<int, int>();

        private static readonly List<VisualEntry> visualBuffer = new List<VisualEntry>(MaxVisualEntries);
        private static bool registered;
        private static int frameCounter;
        private static int lastClientBeatFrame = -100000;
        private static byte lastClientBeatFlags;

        private static bool hasLegacy;
        private static PlanetState legacy;

        private static ushort LocalPlayerId => MP.LocalPlayerId;
        private static bool IsHost => MP.Active && MP.IsHost;
        private static bool IsClient => MP.Active && MP.IsClient;

        internal static int LocalPlanetId()
        {
            return GameMain.localPlanet != null ? GameMain.localPlanet.id : 0;
        }

        internal static PlanetState GetState(int planetId)
        {
            if (!states.TryGetValue(planetId, out PlanetState state))
            {
                state = new PlanetState { planetId = planetId };
                states[planetId] = state;
            }
            return state;
        }

        internal static PlanetState LocalState
        {
            get
            {
                ApplyLegacyIfNeeded();
                return GetState(LocalPlanetId());
            }
        }

        internal static void Register()
        {
            if (registered) return;
            registered = true;
            MP.RegisterPacket(VisualPacket, OnVisualPacket);
            MP.RegisterPacket(MessagePacket, OnMessagePacket);
            MP.RegisterRelay(RequestPacket, 18, OnHostRequest);
            MP.RegisterRelay(HeartbeatPacket, 17, OnHostHeartbeat);
        }

        internal static void EndSession()
        {
            foreach (var state in states.Values)
            {
                if (state.isPurgeBombing && state.purgeOwner != LocalPlayerId) StopPurgeState(state);
                if (state.isGuideBombing && state.guideOwner != LocalPlayerId) StopGuideState(state);
                state.purgeOwner = state.guideOwner = 0;
            }
            lastRequestFrame.Clear();
            visualBuffer.Clear();
        }

        internal static void Reset()
        {
            states.Clear();
            visualBuffer.Clear();
            lastRequestFrame.Clear();
            clientPurgeStopFrame.Clear();
            clientGuideStopFrame.Clear();
            hasLegacy = false;
            legacy = null;
            frameCounter = 0;
            lastClientBeatFrame = -100000;
            lastClientBeatFlags = 0;
        }

        internal static void SetLegacyState(bool isPurge, int purgeTime, int purgeCd, bool isGuide, int guideTime, int guideCd)
        {
            hasLegacy = true;
            legacy = new PlanetState
            {
                isPurgeBombing = isPurge,
                purgeBombingTime = purgeTime,
                purgeCoolDown = purgeCd,
                isGuideBombing = isGuide,
                guideBombingTime = guideTime,
                guideCoolDown = guideCd
            };
        }

        private static void ApplyLegacyIfNeeded()
        {
            if (!hasLegacy) return;
            if (GameMain.localPlanet == null) return;
            hasLegacy = false;
            PlanetState old = legacy;
            legacy = null;
            if (old == null) return;
            int planetId = GameMain.localPlanet.id;
            PlanetState state = GetState(planetId);
            state.isPurgeBombing = old.isPurgeBombing;
            state.purgeBombingTime = old.purgeBombingTime;
            state.purgeCoolDown = old.purgeCoolDown;
            state.isGuideBombing = old.isGuideBombing;
            state.guideBombingTime = old.guideBombingTime;
            state.guideCoolDown = old.guideCoolDown;
            if (state.isPurgeBombing) state.purgeOwner = LocalPlayerId;
            if (state.isGuideBombing) state.guideOwner = LocalPlayerId;
        }

        internal static void Write(BinaryWriter w)
        {
            w.Write(SnapshotVersion);
            List<PlanetState> list = new List<PlanetState>();
            foreach (PlanetState state in states.Values)
            {
                if (state != null && state.HasData) list.Add(state);
            }
            list.Sort((a, b) => a.planetId.CompareTo(b.planetId));
            w.Write(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                PlanetState state = list[i];
                w.Write(state.planetId);
                byte flags = 0;
                if (state.isPurgeBombing) flags |= 1;
                if (state.isGuideBombing) flags |= 2;
                w.Write(flags);
                w.Write(state.purgeBombingTime);
                w.Write(state.purgeCoolDown);
                w.Write(state.purgeOwner);
                w.Write(state.guideBombingTime);
                w.Write(state.guideCoolDown);
                w.Write(state.guideOwner);
            }
        }

        internal static void Read(BinaryReader r)
        {
            int version = r.ReadInt32();
            if (version != SnapshotVersion) return;
            int count = r.ReadInt32();
            if (count < 0 || count > 100000) return;
            Dictionary<int, PlanetState> loaded = new Dictionary<int, PlanetState>(count);
            for (int i = 0; i < count; i++)
            {
                int planetId = r.ReadInt32();
                byte flags = r.ReadByte();
                PlanetState state = new PlanetState
                {
                    planetId = planetId,
                    isPurgeBombing = (flags & 1) != 0,
                    purgeBombingTime = r.ReadInt32(),
                    purgeCoolDown = r.ReadInt32(),
                    purgeOwner = r.ReadUInt16(),
                    isGuideBombing = (flags & 2) != 0,
                    guideBombingTime = r.ReadInt32(),
                    guideCoolDown = r.ReadInt32(),
                    guideOwner = r.ReadUInt16()
                };
                if (IsClient)
                {
                    if (clientGuideStopFrame.TryGetValue(planetId, out int guideStopFrame))
                    {
                        if (frameCounter - guideStopFrame < 180)
                        {
                            if (state.isGuideBombing && state.guideOwner == LocalPlayerId)
                            {
                                state.isGuideBombing = false;
                                state.guideBombingTime = 0;
                                state.guideOwner = 0;
                            }
                        }
                        else
                        {
                            clientGuideStopFrame.Remove(planetId);
                        }
                    }
                    if (clientPurgeStopFrame.TryGetValue(planetId, out int purgeStopFrame))
                    {
                        if (frameCounter - purgeStopFrame < 180)
                        {
                            if (state.isPurgeBombing && state.purgeOwner == LocalPlayerId)
                            {
                                state.isPurgeBombing = false;
                                state.purgeOwner = 0;
                            }
                        }
                        else
                        {
                            clientPurgeStopFrame.Remove(planetId);
                        }
                    }
                }
                loaded[planetId] = state;
            }
            states.Clear();
            foreach (KeyValuePair<int, PlanetState> kv in loaded)
            {
                states[kv.Key] = kv.Value;
            }
            hasLegacy = false;
            legacy = null;
        }

        internal static void WriteSaveTail(BinaryWriter w)
        {
            w.Write(SaveTailMagic);
            Write(w);
        }

        internal static void ReadSaveTail(BinaryReader r)
        {
            Stream stream = r.BaseStream;
            if (stream == null || !stream.CanSeek) return;
            if (stream.Position + 4 > stream.Length) return;
            long pos = stream.Position;
            if (r.ReadInt32() != SaveTailMagic)
            {
                stream.Position = pos;
                return;
            }
            Read(r);
            // 玩家编号只在当前会话有效。读档时本地星球可继续引导，远端引导则进入冷却。
            foreach (var state in states.Values)
            {
                bool local = state.planetId == LocalPlanetId();
                if (state.isPurgeBombing) state.purgeOwner = LocalPlayerId;
                if (!state.isGuideBombing) continue;
                if (local) state.guideOwner = LocalPlayerId;
                else StopGuideState(state);
            }
        }

        internal static void Tick()
        {
            if (MP.Active && !MP.Ready) return;
            frameCounter++;

            ApplyLegacyIfNeeded();

            if (!MP.Active || MP.IsHost)
            {
                TickGift();
            }
            else
            {
                PlanetBombing.fireWorkCountDown = 0;
                PlanetBombing.LastFrameLocalPlanetNotNull = false;
            }

            if (IsHost)
            {
                TickHost();
            }
            else if (IsClient)
            {
                TickClient();
            }
            else
            {
                TickSingle();
            }

            foreach (PlanetState state in states.Values)
            {
                if (state.purgeCoolDown > 0) state.purgeCoolDown--;
                if (state.guideCoolDown > 0) state.guideCoolDown--;
            }
        }

        private static void TickSingle()
        {
            int localPlanetId = LocalPlanetId();
            foreach (PlanetState state in states.Values)
            {
                if (state.planetId <= 0 || state.planetId == localPlanetId) continue;
                if (state.isPurgeBombing) StopPurgeState(state);
                if (state.isGuideBombing)
                {
                    StopGuideState(state);
                    UIRealtimeTip.Popup("太阳轰炸已终止".Translate());
                }
            }

            if (localPlanetId > 0)
            {
                PlanetState state = GetState(localPlanetId);
                SimulateState(state, null);
                if (state.isGuideBombing && state.guideOwner == LocalPlayerId && ConsumeGuideEnergy(state))
                {
                    StopGuideState(state);
                    UIRealtimeTip.Popup("太阳轰炸已终止".Translate());
                }
            }
        }

        private static void TickHost()
        {
            ushort localId = LocalPlayerId;
            int localPlanetId = LocalPlanetId();
            var visuals = visualBuffer;
            foreach (PlanetState state in states.Values)
            {
                if (state.planetId <= 0) continue;

                if (state.planetId != localPlanetId)
                {
                    if (state.isPurgeBombing && state.purgeOwner == localId) StopPurgeState(state);
                    if (state.isGuideBombing && state.guideOwner == localId)
                    {
                        StopGuideState(state);
                        UIRealtimeTip.Popup("太阳轰炸已终止".Translate());
                    }
                }

                if (state.isPurgeBombing && state.purgeOwner != 0 && state.purgeOwner != localId &&
                    frameCounter - state.purgeBeatFrame > HeartbeatTimeout)
                {
                    StopPurgeState(state);
                }
                if (state.isGuideBombing && state.guideOwner != 0 && state.guideOwner != localId &&
                    frameCounter - state.guideBeatFrame > HeartbeatTimeout)
                {
                    ushort owner = state.guideOwner;
                    StopGuideState(state);
                    Notify(owner, MsgGuideStopped);
                }

                if (!state.isPurgeBombing && !state.isGuideBombing) continue;
                if (!IsValidPlanet(state.planetId))
                {
                    if (state.isPurgeBombing) StopPurgeState(state);
                    if (state.isGuideBombing) StopGuideState(state);
                    continue;
                }

                visuals.Clear();
                SimulateState(state, visuals);
                SendVisual(state.planetId, visuals);
                if (state.isGuideBombing && state.guideOwner == localId && state.planetId == localPlanetId &&
                    ConsumeGuideEnergy(state))
                {
                    StopGuideState(state);
                    UIRealtimeTip.Popup("太阳轰炸已终止".Translate());
                }
            }

        }

        private static void TickClient()
        {
            ushort localId = LocalPlayerId;
            int localPlanetId = LocalPlanetId();
            foreach (PlanetState state in states.Values)
            {
                if (state.planetId <= 0 || state.planetId == localPlanetId) continue;
                if (state.isPurgeBombing && state.purgeOwner == localId) ClientStopPurge(state, true);
                if (state.isGuideBombing && state.guideOwner == localId) ClientStopGuide(state, true, true);
            }

            byte beatFlags = 0;
            if (localPlanetId > 0)
            {
                PlanetState state = GetState(localPlanetId);
                if (state.isPurgeBombing && state.purgeOwner == localId)
                {
                    int prev = state.purgeBombingTime;
                    state.purgeBombingTime++;
                    ShowPurgeCountdownPopup(prev, state.purgeBombingTime);
                    if (state.purgeBombingTime > PlanetBombing.maxPurgeBombingTime)
                    {
                        state.isPurgeBombing = false;
                        state.purgeOwner = 0;
                    }
                    else
                    {
                        beatFlags |= 1;
                    }
                }
                if (state.isGuideBombing && state.guideOwner == localId)
                {
                    state.guideBombingTime++;
                    if (ConsumeGuideEnergy(state))
                    {
                        ClientStopGuide(state, true, true);
                    }
                    else
                    {
                        beatFlags |= 2;
                    }
                }
            }

            if (localPlanetId > 0 && beatFlags != 0)
            {
                if (beatFlags != lastClientBeatFlags || frameCounter - lastClientBeatFrame >= HeartbeatInterval)
                {
                    SendHeartbeat(beatFlags, localPlanetId);
                    lastClientBeatFlags = beatFlags;
                    lastClientBeatFrame = frameCounter;
                }
            }
            else
            {
                lastClientBeatFlags = 0;
            }
        }

        private static void SimulateState(PlanetState state, List<VisualEntry> visuals)
        {
            int planetId = state.planetId;
            ushort localId = LocalPlayerId;

            if (state.isPurgeBombing)
            {
                int prevTime = state.purgeBombingTime;
                state.purgeBombingTime++;
                if (state.purgeBombingTime >= 0)
                {
                    if (state.purgeBombingTime > PlanetBombing.maxPurgeBombingTime)
                    {
                        state.isPurgeBombing = false;
                        state.purgeOwner = 0;
                    }

                    float bombingPhase = state.purgeBombingTime * 1.0f /
                        (PlanetBombing.maxPurgeBombingTime * (1f - PlanetBombing.flyPurgeWaveDelayRatio));
                    float timeToEquator = Mathf.Abs(bombingPhase - 0.5f);
                    int bombFactor = (int)((0.5f - timeToEquator) * 12) + 4;
                    if (bombingPhase <= 1)
                    {
                        for (int i = 0; i < bombFactor; i++)
                        {
                            if (!PlanetBombing.GeneratePurgeTarget(planetId, bombingPhase, 0f, out Vector3 target)) continue;
                            PlanetBombing.SpawnCannonade(planetId, target, true, false, state.purgeOwner);
                            AddVisual(visuals, target, true);
                        }
                    }

                    // 低空轰炸（对飞行单位）
                    bombingPhase = (state.purgeBombingTime * 1.0f -
                        PlanetBombing.maxPurgeBombingTime * PlanetBombing.flyPurgeWaveDelayRatio) /
                        (PlanetBombing.maxPurgeBombingTime * (1f - PlanetBombing.flyPurgeWaveDelayRatio));
                    timeToEquator = Mathf.Abs(bombingPhase - 0.5f);
                    bombFactor = (int)((0.5f - timeToEquator) * 12) + 4;
                    if (bombingPhase >= 0)
                    {
                        for (int i = 0; i < bombFactor; i++)
                        {
                            if (!PlanetBombing.GeneratePurgeTarget(planetId, bombingPhase, PlanetBombing.flyPurgeHeight, out Vector3 target)) continue;
                            PlanetBombing.SpawnCannonade(planetId, target, true, false, state.purgeOwner);
                            AddVisual(visuals, target, true);
                        }
                    }

                    for (int i = 0; i < 3; i++)
                    {
                        if (!PlanetBombing.GenerateGuideTarget(planetId, false, 3f, 80f, out Vector3 target)) continue;
                        PlanetBombing.SpawnCannonade(planetId, target, false, false, state.purgeOwner);
                        AddVisual(visuals, target, false);
                    }
                }
                else if (state.purgeOwner == localId)
                {
                    ShowPurgeCountdownPopup(prevTime, state.purgeBombingTime);
                }
            }

            if (state.isGuideBombing)
            {
                state.guideBombingTime++;
                float range = 10 + 1.0f * state.guideBombingTime / 8;
                if (range > 80) range = 80;
                float strength = 3f * range * range / 6400;
                int realFactor = (int)strength;
                float over = strength - (int)strength;
                if (Utils.RandDouble() < over) realFactor++;
                Vector3 center = state.guideOwner == localId ? GameMain.mainPlayer.position : state.guidePosition;
                if (center.sqrMagnitude < 1f) return;
                for (int i = 0; i < realFactor; i++)
                {
                    if (!PlanetBombing.GenerateGuideTarget(planetId, true, 3f, range, out Vector3 target, center)) continue;
                    PlanetBombing.SpawnCannonade(planetId, target, false, false, state.guideOwner);
                    AddVisual(visuals, target, false);
                }
            }
        }

        private static void AddVisual(List<VisualEntry> visuals, Vector3 pos, bool purgeScale)
        {
            if (visuals == null) return;
            if (visuals.Count >= MaxVisualEntries) return;
            visuals.Add(new VisualEntry { pos = pos, purgeScale = purgeScale });
        }

        private static bool ConsumeGuideEnergy(PlanetState state)
        {
            if (GameMain.mainPlayer == null || GameMain.mainPlayer.mecha == null) return false;
            long energyConsumption = 0;
            int timeTillMax1 = state.guideBombingTime > PlanetBombing.energyCapCoeffGrowTime
                ? state.guideBombingTime
                : PlanetBombing.energyCapCoeffGrowTime;
            float maxEnergyCapCoefficient = (0.01f + (0.04f * timeTillMax1 / PlanetBombing.energyCapCoeffGrowTime)) / 60f;
            energyConsumption += (long)(maxEnergyCapCoefficient * GameMain.mainPlayer.mecha.coreEnergyCap);
            float tSecond = 1.0f * state.guideBombingTime / 60;
            energyConsumption += (long)(PlanetBombing.a * tSecond * tSecond + PlanetBombing.b * tSecond + PlanetBombing.guideBasicEnergyComsumption);

            GameMain.mainPlayer.mecha.coreEnergy -= energyConsumption;
            GameMain.mainPlayer.mecha.MarkEnergyChange(22, -energyConsumption);
            if (GameMain.mainPlayer.mecha.coreEnergy <= GameMain.mainPlayer.mecha.coreEnergyCap * 0.1f)
            {
                if (GameMain.mainPlayer.mecha.coreEnergy < 0)
                    GameMain.mainPlayer.mecha.coreEnergy = 0;
                return true;
            }
            return false;
        }

        private static void TickGift()
        {
            if (GameMain.localPlanet != null)
            {
                DateTime now = DateTime.Now;
                if (now.Month == 12 && now.Day == 31 && now.Hour == 23 && now.Minute == 59 && now.Second >= 58 ||
                    now.Month == 1 && now.Day == 1 && now.Hour == 0 && now.Minute == 0 && now.Second <= 59)
                {
                    PlanetBombing.fireWorkCountDown = 599;
                    if (!PlanetBombing.haveGotNewYearGift)
                    {
                        PlanetBombing.haveGotNewYearGift = true;
                        SkillPoints.totalPoints += 100;
                        UIDialogPatch.ShowUIDialog("新年快乐标题".Translate(), "新年礼物内容".Translate());
                    }
                }
                else if (!PlanetBombing.LastFrameLocalPlanetNotNull && DateTime.Today.Month == 12 && DateTime.Today.Day == 31 ||
                    !PlanetBombing.LastFrameLocalPlanetNotNull && DateTime.Today.Month == 1 && DateTime.Today.Day == 1)
                {
                    PlanetBombing.fireWorkCountDown = 900;
                }

                PlanetBombing.LastFrameLocalPlanetNotNull = true;
            }
            if (GameMain.localPlanet == null)
            {
                PlanetBombing.fireWorkCountDown = 0;
                PlanetBombing.LastFrameLocalPlanetNotNull = false;
            }

            if (PlanetBombing.fireWorkCountDown > 0 && PlanetBombing.fireWorkCountDown <= 600)
                PlanetBombing.FireworkTest();
            if (PlanetBombing.fireWorkCountDown > 0)
                PlanetBombing.fireWorkCountDown--;
        }

        private static void ShowPurgeCountdownPopup(int prevTime, int currentTime)
        {
            if (prevTime >= currentTime) return;
            if (prevTime < -60 && currentTime >= -60)
                UIRealtimeTip.Popup("<color=#ff2020><size=50>1</size></color>".Translate());
            else if (prevTime < -120 && currentTime >= -120)
                UIRealtimeTip.Popup("<color=#ff2020><size=50>2</size></color>".Translate());
            else if (prevTime < -180 && currentTime >= -180)
                UIRealtimeTip.Popup("<color=#ff2020><size=50>3</size></color>".Translate());
        }

        private static bool IsValidPlanet(int planetId)
        {
            if (planetId <= 0) return false;
            if (GameMain.galaxy == null || GameMain.galaxy.astrosData == null) return false;
            if (planetId >= GameMain.galaxy.astrosData.Length) return false;
            PlanetData planet = GameMain.galaxy.PlanetById(planetId);
            if (planet == null || planet.type == EPlanetType.Gas || planet.factory == null) return false;
            return GameMain.galaxy.astrosData[planetId].uRadius > 0f;
        }

        private static void StopPurgeState(PlanetState state)
        {
            state.isPurgeBombing = false;
            state.purgeBombingTime = 0;
            state.purgeOwner = 0;
        }

        private static void StopGuideState(PlanetState state)
        {
            state.isGuideBombing = false;
            state.guideBombingTime = 0;
            state.guideCoolDown = PlanetBombing.guideMaxCD;
            state.guideOwner = 0;
        }

        private static void ClientStopPurge(PlanetState state, bool sendRequest)
        {
            bool wasActive = state.isPurgeBombing;
            StopPurgeState(state);
            if (wasActive)
            {
                clientPurgeStopFrame[state.planetId] = frameCounter;
                if (sendRequest) SendRequest(0, 1, state.planetId);
            }
        }

        private static void ClientStopGuide(PlanetState state, bool sendRequest, bool popup)
        {
            bool wasActive = state.isGuideBombing;
            StopGuideState(state);
            if (wasActive)
            {
                clientGuideStopFrame[state.planetId] = frameCounter;
                if (popup) UIRealtimeTip.Popup("太阳轰炸已终止".Translate());
                if (sendRequest) SendRequest(1, 1, state.planetId);
            }
        }

        internal static void StartLocalPurge(int planetId)
        {
            ushort localId = LocalPlayerId;
            foreach (PlanetState state in states.Values)
            {
                if (state.isPurgeBombing && state.purgeOwner == localId && state.planetId != planetId)
                    StopPurgeState(state);
            }
            PlanetState target = GetState(planetId);
            target.isPurgeBombing = true;
            target.purgeBombingTime = -240;
            target.purgeCoolDown = PlanetBombing.purgeMaxCD;
            target.purgeOwner = localId;
            target.purgeBeatFrame = frameCounter;
        }

        internal static void StartLocalGuide(int planetId)
        {
            ushort localId = LocalPlayerId;
            foreach (PlanetState state in states.Values)
            {
                if (state.isGuideBombing && state.guideOwner == localId && state.planetId != planetId)
                    StopGuideState(state);
            }
            PlanetState target = GetState(planetId);
            target.isGuideBombing = true;
            target.guideBombingTime = 0;
            target.guideCoolDown = 0;
            target.guideOwner = localId;
            target.guideBeatFrame = frameCounter;
        }

        internal static bool OwnPurge => LocalState.isPurgeBombing && LocalState.purgeOwner == LocalPlayerId;
        internal static bool CanGuide => !LocalState.isGuideBombing || LocalState.guideOwner == LocalPlayerId;

        internal static void StopLocalPurge()
        {
            if (!OwnPurge) return;
            if (IsClient) ClientStopPurge(LocalState, true);
            else StopPurgeState(LocalState);
        }

        internal static void ClientRequestPurgeStart(int planetId)
        {
            if (!IsClient || planetId <= 0) return;
            SendRequest(0, 0, planetId);
        }

        internal static void ClientRequestGuideToggle(int planetId)
        {
            if (!IsClient || planetId <= 0 || !CanGuide) return;
            PlanetState state = GetState(planetId);
            if (state.isGuideBombing && state.guideOwner == LocalPlayerId)
            {
                ClientStopGuide(state, true, true);
            }
            else
            {
                if (GameMain.mainPlayer.mecha.coreEnergy > GameMain.mainPlayer.mecha.coreEnergyCap * 0.1)
                    SendRequest(1, 0, planetId);
            }
        }

        private static bool SendRequest(byte kind, byte action, int planetId)
        {
            if (!MP.Active || !MP.IsClient || !MP.Ready) return false;
            return MP.Request(RequestPacket, w =>
            {
                w.Write(kind);
                w.Write(action);
                w.Write(planetId);
                if (action == 0) WritePosition(w);
            });
        }

        private static void SendHeartbeat(byte flags, int planetId)
        {
            if (!MP.Active || !MP.IsClient || !MP.Ready) return;
            MP.Request(HeartbeatPacket, w =>
            {
                w.Write(flags);
                w.Write(planetId);
                WritePosition(w);
            });
        }

        private static void WritePosition(BinaryWriter w)
        {
            Vector3 pos = GameMain.mainPlayer.position;
            w.Write(pos.x);
            w.Write(pos.y);
            w.Write(pos.z);
        }

        private static bool ReadPosition(BinaryReader r, int planetId, out Vector3 pos)
        {
            pos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            float radius = GameMain.galaxy.astrosData[planetId].uRadius;
            return pos.magnitude >= radius * 0.5f && pos.magnitude <= radius + 1000f;
        }

        private static void OnHostRequest(BinaryReader r, ushort sender)
        {
            if (!IsHost) return;
            byte kind = r.ReadByte();
            byte action = r.ReadByte();
            int planetId = r.ReadInt32();
            if (sender == 0 || kind > 1 || action > 1) return;
            if (action == 0 && lastRequestFrame.TryGetValue(sender, out int lastFrame) &&
                frameCounter - lastFrame < RequestMinInterval) return;
            lastRequestFrame[sender] = frameCounter;

            if (action == 0 && !IsValidPlanet(planetId))
            {
                Notify(sender, MsgInvalidPlanet);
                return;
            }

            if (action != 0 && !states.ContainsKey(planetId)) return;
            Vector3 position = default;
            if (action == 0 && !ReadPosition(r, planetId, out position)) return;
            PlanetState state = GetState(planetId);
            if (kind == 0)
            {
                HandleHostPurgeRequest(state, action, sender);
            }
            else
            {
                HandleHostGuideRequest(state, action, sender);
                if (action == 0 && state.guideOwner == sender) state.guidePosition = position;
            }
            MP.Publish();
        }

        private static void HandleHostPurgeRequest(PlanetState state, byte action, ushort sender)
        {
            if (action == 0)
            {
                if (Rank.rank < 7) return;
                if (!PlanetBombing.purgeReadyFor(state)) return;
                if (SkillPoints.UnusedPoints() <= 0)
                {
                    Notify(sender, MsgNoPoints);
                    return;
                }
                foreach (PlanetState other in states.Values)
                {
                    if (other.isPurgeBombing && other.purgeOwner == sender && other.planetId != state.planetId)
                        StopPurgeState(other);
                }
                SkillPoints.totalPoints--;
                state.isPurgeBombing = true;
                state.purgeBombingTime = -240;
                state.purgeCoolDown = PlanetBombing.purgeMaxCD;
                state.purgeOwner = sender;
                state.purgeBeatFrame = frameCounter;
                Notify(sender, MsgPurgeStarted);
            }
            else
            {
                if (!state.isPurgeBombing) return;
                if (state.purgeOwner != sender) return;
                StopPurgeState(state);
            }
        }

        private static void HandleHostGuideRequest(PlanetState state, byte action, ushort sender)
        {
            if (action == 0)
            {
                if (state.isGuideBombing) return;
                if (state.guideCoolDown > 0) return;
                if (GameMain.history == null || !GameMain.history.TechUnlocked(BattleProtos.GuideTechId)) return;
                foreach (PlanetState other in states.Values)
                {
                    if (other.isGuideBombing && other.guideOwner == sender && other.planetId != state.planetId)
                        StopGuideState(other);
                }
                state.isGuideBombing = true;
                state.guideBombingTime = 0;
                state.guideCoolDown = 0;
                state.guideOwner = sender;
                state.guideBeatFrame = frameCounter;
                Notify(sender, MsgGuideStarted);
            }
            else
            {
                if (!state.isGuideBombing) return;
                if (state.guideOwner != sender) return;
                StopGuideState(state);
            }
        }

        private static void OnHostHeartbeat(BinaryReader r, ushort sender)
        {
            if (!IsHost || sender == 0) return;
            byte flags = r.ReadByte();
            int planetId = r.ReadInt32();
            if (!IsValidPlanet(planetId)) return;
            if (!states.TryGetValue(planetId, out PlanetState state) || !ReadPosition(r, planetId, out var position)) return;

            if (state.isPurgeBombing && state.purgeOwner == sender && (flags & 1) != 0)
            {
                state.purgeBeatFrame = frameCounter;
            }
            if (state.isGuideBombing && state.guideOwner == sender && (flags & 2) != 0)
            {
                state.guideBeatFrame = frameCounter;
                state.guidePosition = position;
            }
        }

        private static void SendVisual(int planetId, List<VisualEntry> list)
        {
            if (!MP.Active || !MP.IsHost || !MP.Ready) return;
            if (list == null || list.Count == 0) return;
            int count = Mathf.Min(list.Count, MaxVisualEntries);
            MP.SendPlanet(VisualPacket, w =>
            {
                w.Write(planetId);
                w.Write(count);
                for (int i = 0; i < count; i++)
                {
                    VisualEntry entry = list[i];
                    w.Write(entry.pos.x);
                    w.Write(entry.pos.y);
                    w.Write(entry.pos.z);
                    w.Write(entry.purgeScale ? (byte)1 : (byte)0);
                }
            }, planetId);
        }

        private static void OnVisualPacket(BinaryReader r)
        {
            if (!MP.IsClient) return;
            int planetId = r.ReadInt32();
            if (GameMain.localPlanet == null || GameMain.localPlanet.id != planetId) return;
            int count = r.ReadInt32();
            if (count < 0 || count > MaxVisualEntries) return;
            for (int i = 0; i < count; i++)
            {
                float x = r.ReadSingle();
                float y = r.ReadSingle();
                float z = r.ReadSingle();
                bool purgeScale = r.ReadByte() != 0;
                PlanetBombing.SpawnCannonade(planetId, new Vector3(x, y, z), purgeScale, true);
            }
        }

        private static void Notify(ushort player, byte msgId)
        {
            if (player == 0) return;
            if (!MP.Active || !MP.IsHost || !MP.Ready) return;
            MP.Send(MessagePacket, w => w.Write(msgId), player);
        }

        private static void OnMessagePacket(BinaryReader r)
        {
            if (!MP.IsClient) return;
            byte msgId = r.ReadByte();
            string key = null;
            switch (msgId)
            {
                case MsgPurgeStarted: key = "启动行星清洗警告"; break;
                case MsgGuideStarted: key = "启动太阳轰炸警告"; break;
                case MsgGuideStopped: key = "太阳轰炸已终止"; break;
                case MsgNoPoints: key = "授权点不足警告"; break;
                case MsgInvalidPlanet: key = "只能在行星上启动"; break;
            }
            if (key != null) UIRealtimeTip.Popup(key.Translate());
        }

        internal static void PlayerLeft(ushort playerId)
        {
            if (playerId == 0) return;
            if (MP.Active && !MP.IsHost) return;
            lastRequestFrame.Remove(playerId);
            foreach (PlanetState state in states.Values)
            {
                if (state.isPurgeBombing && state.purgeOwner == playerId) StopPurgeState(state);
                if (state.isGuideBombing && state.guideOwner == playerId) StopGuideState(state);
            }
        }
    }
}
