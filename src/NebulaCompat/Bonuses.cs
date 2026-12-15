using System;
using System.IO;
using static DSP_Battle.SkillPoints;

namespace DSP_Battle
{
    // 原生读档和入房的科技同步已经携带当时的加成。只在同一个对象上结算之后的差额。
    internal static class Bonuses
    {
        private struct Delta
        {
            internal float walk, replicate, construction, mining, kinetic, energy, blast, magnetic;
            internal int drones, shield, rank;
        }

        private static Mecha mecha;
        private static GameHistoryData history;
        private static Delta applied;
        private static int kinetic, energy, blast;

        internal static void Reset()
        {
            mecha = null;
            history = null;
            applied = default;
            kinetic = energy = blast = 0;
        }

        private static float Penalty(int i) => AssaultController.modifierEnabled ? Math.Min(0, AssaultController.modifier[i]) / 100f : 0;

        private static Delta Current() => new Delta
        {
            walk = (Rank.rank >= 3 ? 4 : 0) + skillValuesL[0] * skillLevelL[0],
            replicate = skillValuesL[1] * skillLevelL[1] / 100f,
            drones = (int)skillValuesL[2] * skillLevelL[2],
            construction = skillValuesL[3] * skillLevelL[3],
            mining = skillValuesL[5] * skillLevelL[5] / 100f,
            shield = skillLevelR[4],
            rank = Rank.rank,
            kinetic = kinetic / 100f + Penalty(6),
            energy = energy / 100f + Penalty(7),
            blast = blast / 100f + Penalty(8),
            magnetic = (Rank.rank >= 5 ? 0.2f : 0) + Penalty(9)
        };

        internal static void Adopt()
        {
            mecha = GameMain.mainPlayer.mecha;
            history = GameMain.history;
            applied = Current();
        }

        internal static void AddDamage(int kineticPercent, int energyPercent, int blastPercent)
        {
            kinetic += kineticPercent;
            energy += energyPercent;
            blast += blastPercent;
            Apply();
        }

        internal static void Write(BinaryWriter w)
        {
            w.Write(kinetic);
            w.Write(energy);
            w.Write(blast);
            // 仅用于判断入房期间科技包是否已带入本次变化，绝不赋值给本地机甲。
            var local = GameMain.mainPlayer.mecha;
            w.Write(local.walkSpeed);
            w.Write(local.replicateSpeed);
            w.Write(local.constructionModule.droneCount);
            var h = GameMain.history;
            w.Write(h.constructionDroneSpeed);
            w.Write(h.miningSpeedScale);
            w.Write(h.kineticDamageScale);
            w.Write(h.energyDamageScale);
            w.Write(h.blastDamageScale);
            w.Write(h.magneticDamageScale);
        }

        internal static void Read(BinaryReader r)
        {
            kinetic = r.ReadInt32();
            energy = r.ReadInt32();
            blast = r.ReadInt32();
            Apply(r);
        }

        private static void Update(ref float value, float previous, float next, BinaryReader remote)
        {
            // 原生历史同步若先于本包到达，跳过这一次已包含在总值中的变化。
            if (remote != null && value == remote.ReadSingle()) return;
            if (previous != next) value = value - previous + next;
        }

        internal static void Apply(BinaryReader remote = null)
        {
            Delta next = Current();
            if (applied.rank != next.rank) RelicFunctionPatcher.RefreshStarCannonBuffs();
            var player = GameMain.mainPlayer.mecha;
            Delta previous = player == mecha ? applied : next;
            Update(ref player.walkSpeed, previous.walk, next.walk, remote);
            Update(ref player.replicateSpeed, previous.replicate, next.replicate, remote);
            if (remote == null || player.constructionModule.droneCount != remote.ReadInt32())
            {
                int diff = next.drones - previous.drones;
                player.constructionModule.droneCount += diff;
                player.constructionModule.droneAliveCount += diff;
                player.constructionModule.droneIdleCount += diff;
            }
            if (next.shield != applied.shield || (player != mecha && next.shield != 0))
                player.energyShieldEnergyRate = (long)(500 / (1f + skillValuesR[4] / 100f * next.shield));
            var h = GameMain.history;
            Delta old = h == history ? applied : next;
            Update(ref h.constructionDroneSpeed, old.construction, next.construction, remote);
            Update(ref h.miningSpeedScale, old.mining, next.mining, remote);
            Update(ref h.kineticDamageScale, old.kinetic, next.kinetic, remote);
            Update(ref h.energyDamageScale, old.energy, next.energy, remote);
            Update(ref h.blastDamageScale, old.blast, next.blast, remote);
            Update(ref h.magneticDamageScale, old.magnetic, next.magnetic, remote);
            mecha = player;
            history = h;
            applied = next;
        }
    }
}
