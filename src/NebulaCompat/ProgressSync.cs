using System;
using System.IO;
using static DSP_Battle.Relic;

namespace DSP_Battle
{
    internal static class ProgressSync
    {
        internal static int SkillRevision, RelicRevision, EventRevision;
        private static bool initialized;

        internal static void Reset()
        {
            SkillRevision = RelicRevision = EventRevision = 0;
            initialized = false;
            Bonuses.Reset();
        }

        internal static void Write(BinaryWriter w)
        {
            Rank.Export(w);
            w.Write(Rank.lastHash);
            w.Write(Rank.nextEnqueueExpTech);
            w.Write(SkillRevision);
            SkillPoints.Export(w);
            Bonuses.Write(w);
        }

        internal static void Read(BinaryReader r)
        {
            int oldRank = Rank.rank;
            Rank.rank = r.ReadInt32();
            Rank.exp = r.ReadInt32();
            Rank.maxRankHistory = r.ReadInt32();
            Rank.lastHash = r.ReadInt64();
            Rank.nextEnqueueExpTech = r.ReadBoolean();
            int revision = r.ReadInt32();
            SkillPoints.totalPoints = r.ReadInt32();
            ReadLevels(r, SkillPoints.skillLevelL);
            ReadLevels(r, SkillPoints.skillLevelR);
            Bonuses.Read(r);
            if (!initialized || revision != SkillRevision || Rank.rank != oldRank)
            {
                if (initialized && Rank.rank > oldRank) UIRank.UIPromotionNotify();
                SkillRevision = revision;
                UISkillPointsWindow.ClearTempLevelAdded();
                SkillPoints.RefreshInGameData();
                SkillPoints.RefreshMiningConsumption();
                SkillPoints.RefreshCargoAccIncTable();
                UIRank.ForceRefreshAll();
            }
            initialized = true;
        }

        private static void ReadLevels(BinaryReader r, int[] levels)
        {
            int count = r.ReadInt32();
            if (count != levels.Length) throw new InvalidDataException("Invalid skill count");
            for (int i = 0; i < count; i++) levels[i] = r.ReadInt32();
        }

        internal static void WriteRelics(BinaryWriter w)
        {
            Relic.Export(w);
            w.Write(relicHoldMax);
            w.Write(RelicRevision);
            w.Write(UIRelic.ChoiceReady);
            w.Write(rollCount);
            foreach (int id in alternateRelics) w.Write(id);
            foreach (int value in modifierByEvent) w.Write(value);
            w.Write(Droplets.bonusDamage);
            w.Write(Droplets.bonusDamageLimit);
        }

        internal static void ReadRelics(BinaryReader r)
        {
            bool changed = false;
            for (int i = 0; i < relics.Length; i++)
            {
                int bits = r.ReadInt32();
                changed |= relics[i] != bits;
                relics[i] = bits;
            }
            relic0_2Version = r.ReadInt32();
            relic0_2Charge = r.ReadInt32();
            relic0_2CanActivate = r.ReadInt32();
            minShieldPlanetId = r.ReadInt32();
            recordRelics.Clear();
            int count = r.ReadInt32();
            for (int i = 0; i < count; i++) recordRelics.Add(r.ReadInt32());
            autoConstructMegaStructureCountDown = r.ReadInt32();
            autoConstructMegaStructurePPoint = r.ReadInt32();
            trueDamageActive = r.ReadInt32();
            bansheesVeilFactor = r.ReadInt32();
            bansheesVeilIncreaseCountdown = r.ReadInt32();
            aegisOfTheImmortalCooldown = r.ReadInt32();
            resurrectCoinCount = r.ReadInt32();
            int slots = r.ReadInt32();
            changed |= slots != relicHoldMax;
            relicHoldMax = slots;
            int revision = r.ReadInt32();
            bool open = r.ReadBoolean();
            rollCount = r.ReadInt32();
            for (int i = 0; i < alternateRelics.Length; i++) alternateRelics[i] = r.ReadInt32();
            for (int i = 0; i < modifierByEvent.Length; i++) modifierByEvent[i] = r.ReadInt32();
            Droplets.bonusDamage = r.ReadInt32();
            Droplets.bonusDamageLimit = r.ReadInt32();
            if (changed || !MP.Ready)
            {
                RefreshConfigs();
                RelicFunctionPatcher.CheckSolarSailLife();
                UIRelic.RefreshSlotsWindowUI();
            }
            if (open != canSelectNewRelic)
            {
                canSelectNewRelic = open;
                if (open)
                {
                    UIRelic.OpenSelectionWindow();
                    UIRelic.ShowSlots();
                }
                else UIRelic.CloseSelectionWindow();
            }
            else if (open && revision != RelicRevision) UIRelic.RefreshSelectionWindowUI();
            RelicRevision = revision;
        }

        internal static void WriteStars(BinaryWriter w)
        {
            w.Write(starIndexWithMaxLuminosity);
            foreach (StarData star in GameMain.galaxy.stars) w.Write(star.luminosity);
        }

        internal static void ReadStars(BinaryReader r)
        {
            starIndexWithMaxLuminosity = r.ReadInt32();
            foreach (StarData star in GameMain.galaxy.stars) star.luminosity = r.ReadSingle();
            alreadyRecalcDysonStarLumin = false;
            RelicFunctionPatcher.TryRecalcDysonLumin();
        }

        internal static void WriteEvent(BinaryWriter w)
        {
            w.Write(EventRevision);
            EventSystem.Exprot(w);
        }

        internal static void ReadEvent(BinaryReader r)
        {
            int revision = r.ReadInt32();
            var recorder = EventSystem.recorder;
            int old = recorder.protoId;
            recorder.Import(r, true);
            EventSystem.tickFromLastRelic = r.ReadInt32();
            EventSystem.probabilityForNewEvent = r.ReadDouble();
            EventSystem.neverStartTheFirstEvent = r.ReadInt32();
            RefreshLocalItems();
            if (old != recorder.protoId || revision != EventRevision)
            {
                if (recorder.protoId <= 0) UIEventSystem.OnClose();
                else if (old <= 0) UIEventSystem.OnOpen();
                UIEventSystem.RefreshESWindow(true);
            }
            EventRevision = revision;
        }

        internal static void RefreshLocalItems()
        {
            var rec = EventSystem.recorder;
            for (int i = 0; i < rec.requestLen; i++)
                if (EventRecorder.RequestKind(rec.requestId[i], out int id) == 1)
                    rec.requestMeet[i] = Math.Min(rec.requestCount[i], GameMain.mainPlayer.package.GetItemCount(id));
        }
    }
}
