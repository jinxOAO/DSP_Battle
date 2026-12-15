using System.IO;
using static DSP_Battle.AssaultController;

namespace DSP_Battle
{
    internal static class AssaultSync
    {
        internal static void Register()
        {
            MP.RegisterPacket("settlement", r =>
            {
                string message = string.Format("虚空入侵结束提示".Translate(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
                byte bonus = r.ReadByte();
                if (bonus != 0) message += "\n\n" + (bonus == 1 ? "虚空入侵结束提示元驱动解译" : "虚空入侵结束提示元驱动发现").Translate();
                UIDialogPatch.ShowUIDialog("虚空入侵结束".Translate(), message);
                BattleBGMController.SetWaveFinished();
            });
            MP.RegisterRelay("autoFire", 1, (reader, _) =>
            {
                if (!voidInvasionEnabled) return;
                StarCannonAutoFire.autoFireEnabled = reader.ReadBoolean();
                StarCannonAutoFire.RefreshUI();
                MP.Publish();
            });
            MP.RegisterRelay("echo", 5, (reader, _) =>
            {
                if (!Relic.HaveRelic(4, 7) || reader.ReadInt32() != Configs.totalWave) return;
                UIRelic.ChangeAssaultTime(reader.ReadBoolean());
                MP.Publish();
            });
        }

        internal static void Write(BinaryWriter w)
        {
            // 只写本模组的计时、压制和波次数据。黑雾对象由游戏同步。
            AssaultController.Export(w);
            foreach (var hive in assaultHives) w.Write(hive.targetPlanetId);
            w.Write(assaultActive);
            w.Write(StarCannonAutoFire.autoFireEnabled);
            w.Write(Configs.wavePerStar.Length);
            for (int i = 0; i < Configs.wavePerStar.Length; i++)
            {
                if (Configs.wavePerStar[i] == 0) continue;
                w.Write(i);
                w.Write(Configs.wavePerStar[i]);
            }
            w.Write(-1);
        }

        internal static void Read(BinaryReader r)
        {
            bool alerted = AlertVisible;
            bool suppressed = modifierEnabled && modifier[10] != 0;
            ClearDataArrays();
            voidInvasionEnabled = r.ReadBoolean();
            difficulty = r.ReadInt32();
            int count = r.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                var hive = new AssaultHive();
                hive.Import(r);
                assaultHives.Add(hive);
            }
            modifierEnabled = r.ReadBoolean();
            int size = r.ReadInt32();
            for (int i = 0; i < size; i++) modifier[i] = r.ReadInt32();
            timeChangedByRelic = r.ReadBoolean();
            nextRollVoidEcho = r.ReadInt32();
            foreach (var hive in assaultHives)
            {
                hive.targetPlanetId = r.ReadInt32();
                hive.UpdateIndices();
            }
            assaultActive = r.ReadBoolean();
            StarCannonAutoFire.autoFireEnabled = r.ReadBoolean();
            StarCannonAutoFire.RefreshUI();
            Configs.wavePerStar = new int[r.ReadInt32()];
            for (int star = r.ReadInt32(); star >= 0; star = r.ReadInt32()) Configs.wavePerStar[star] = r.ReadInt32();
            CalcCombatState();
            if (!alerted && AlertVisible) NotifyAssaultDetected();
            if (suppressed && (!modifierEnabled || modifier[10] == 0)) AssaultController.SetFleetsEnabled(true);
        }

        private static bool AlertVisible => assaultHives.Count > 0 && (assaultHives[0].state == EAssaultHiveState.Assemble
            || assaultHives[0].state == EAssaultHiveState.Assault);

        internal static void Tick()
        {
            if (modifierEnabled && modifier[10] != 0) AssaultController.SetFleetsEnabled(false);
            foreach (var hive in assaultHives)
                hive.hive = GameMain.spaceSector.GetHiveByAstroId(hive.oriAstroId);
        }
    }
}
