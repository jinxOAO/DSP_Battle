using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DSP_Battle
{
    internal static class DropletSync
    {
        internal const string StatePacket = "droplets";
        private const int Interval = 6;
        private const int Slots = 24;
        private static int tick;
        private static bool reporting, sentActive;
        private static readonly Dictionary<ushort, Fleet> fleets = new Dictionary<ushort, Fleet>();
        private static readonly Dictionary<int, Trail> trails = new Dictionary<int, Trail>();
        private static readonly List<int> expired = new List<int>();

        internal sealed class Fleet
        {
            internal readonly ushort Owner;
            internal readonly Droplet[] Units = new Droplet[Slots];
            internal readonly List<int> Charge = new List<int>(new int[Slots]);
            internal readonly EnemySorterSpace Sorter = new EnemySorterSpace(-1, EEnemySearchMode.NearMechaCurStar);
            internal StarData Star;
            internal PlanetData Planet;
            internal VectorLF3 Position;
            internal double Energy, Spent, Restored;
            internal int Updated, Lost;
            internal bool AttackRelay;

            internal Fleet(ushort player)
            {
                Owner = player;
                Sorter.Remote = this;
                for (int i = 0; i < Slots; i++) Units[i] = new Droplet(i) { Remote = this };
            }

            internal void Simulate()
            {
                Sorter.GameTick(tick, true);
                int available = (int)(Energy / (Relic.HaveRelic(1, 4) ? 50000000 : 100000000));
                for (int i = 0; i < Slots; i++)
                {
                    var d = Units[i];
                    if (d.state < 0) continue;
                    if (Charge[i] < Droplets.warpRushNeed) Charge[i]++;
                    d.Update(d.state != 2 && d.state != 3 || available-- > 0);
                    if ((Lost & (1 << i)) != 0) d.SetEmpty();
                }
                if (tick % Interval == 0) FlushCost();
            }

            internal void FlushCost()
            {
                if (Spent == 0 && Restored == 0 && Lost == 0) return;
                if (MP.Send("dropletCost", w => { w.Write(Spent); w.Write(Restored); w.Write(Lost); }, Owner))
                {
                    Spent = Restored = 0;
                    Lost = 0;
                }
            }
        }

        internal static void Register()
        {
            MP.RegisterPacket(StatePacket, Read);
            MP.RegisterRelay("fleet", 41, ReceiveFleet);
            MP.RegisterPacket("dropletCost", r =>
            {
                Droplets.ForceConsumeMechaEnergy(r.ReadDouble());
                Droplets.RestoreMechaEnergy(r.ReadDouble());
                int lost = r.ReadInt32();
                var modules = GameMain.mainPlayer.mecha.spaceCombatModule?.moduleFleets;
                if (modules == null) return;
                for (int i = 0; i < Slots && i / 3 < modules.Length; i++)
                    if ((lost & (1 << i)) != 0 && HasDroplet(modules[i / 3], i % 3))
                        modules[i / 3].ClearFighterCount(i % 3);
            });
        }

        private static bool HasDroplet(ModuleFleet fleet, int i) => fleet.fighters != null && i < fleet.fighters.Length
            && fleet.fighters[i].itemId == BattleProtos.DropletId && fleet.fighters[i].count > 0;

        private static void ReportFleet()
        {
            var mecha = GameMain.mainPlayer.mecha;
            var module = mecha.spaceCombatModule;
            var star = GameMain.localStar;
            int mask = 0, forced = 0;
            if (star != null && module?.moduleFleets != null && module.moduleEnabled)
            {
                for (int i = 0; i < Slots && i / 3 < module.moduleFleets.Length; i++)
                {
                    var fleet = module.moduleFleets[i / 3];
                    if (!fleet.fleetEnabled || !HasDroplet(fleet, i % 3))
                    {
                        Droplets.dropletPool[i].forceLaunchState = 0;
                        continue;
                    }
                    mask |= 1 << i;
                    if (Droplets.dropletPool[i].forceLaunchState > 0) forced |= 1 << i;
                }
            }
            if (mask == 0 && !reporting) return;
            reporting = mask != 0;
            MP.Request("fleet", w =>
            {
                w.Write(mask);
                if (mask == 0) return;
                w.Write(forced);
                w.Write(star.index);
                w.Write(GameMain.localPlanet?.id ?? 0);
                VectorLF3 pos = GameMain.mainPlayer.uPosition - star.uPosition;
                w.Write((float)pos.x); w.Write((float)pos.y); w.Write((float)pos.z);
                w.Write(mecha.coreEnergy);
                w.Write(module.attackRelay);
            });
        }

        private static void ReceiveFleet(BinaryReader r, ushort sender)
        {
            int mask = r.ReadInt32();
            if (mask == 0) { PlayerLeft(sender); return; }
            int forced = r.ReadInt32(), starIndex = r.ReadInt32(), planetId = r.ReadInt32();
            var pos = new VectorLF3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            double energy = r.ReadDouble();
            bool relay = r.ReadBoolean();
            int count = Mathf.Min(Slots, GameMain.mainPlayer.mecha.spaceCombatModule.fleetCount * 3);
            if (!GameMain.history.TechUnlocked(BattleProtos.BosonTechId) || (uint)mask >= 1 << count || (forced & ~mask) != 0 || (uint)starIndex >= GameMain.galaxy.starCount
                || !(pos.magnitude < 2400000) || !(energy >= 0 && energy < 1e16)) return;
            var star = GameMain.galaxy.stars[starIndex];
            PlanetData planet = null;
            if (planetId != 0)
            {
                if (planetId / 100 != star.id || planetId % 100 == 0) return;
                planet = GameMain.galaxy.PlanetById(planetId);
                if (planet == null || planet.star != star || !((star.uPosition + pos - planet.uPosition).magnitude < planet.realRadius + 2000)) return;
            }
            if (!fleets.TryGetValue(sender, out var fleet)) fleets[sender] = fleet = new Fleet(sender);
            else if (tick - fleet.Updated < 3) return;
            bool moved = star != fleet.Star;
            fleet.Updated = tick;
            fleet.Star = star;
            fleet.Planet = planet;
            fleet.Position = star.uPosition + pos;
            fleet.Energy = energy;
            fleet.AttackRelay = relay;
            if (moved)
            {
                fleet.Sorter.starIndex = starIndex;
                fleet.Sorter.SearchAndSort();
            }
            for (int i = 0; i < Slots; i++)
            {
                var d = fleet.Units[i];
                if (moved || (mask & (1 << i)) == 0) d.SetEmpty();
                if ((mask & (1 << i)) == 0) continue;
                d.SetActive();
                int next = (forced >> i) & 1;
                if (next == 0 && d.forceLaunchState != 0) d.Retreat();
                d.forceLaunchState = next;
            }
        }

        internal static void Tick()
        {
            tick++;
            if (MP.IsClient)
            {
                if (tick % (2 * Interval) == 0) ReportFleet();
                if (tick % Interval == 0) ClearExpired();
                return;
            }
            expired.Clear();
            foreach (var pair in fleets)
                if (tick - pair.Value.Updated > 120) expired.Add(pair.Key);
                else pair.Value.Simulate();
            foreach (int player in expired) PlayerLeft((ushort)player);
            if (tick % Interval != 0) return;
            bool active = Mask(Droplets.dropletPool) != 0;
            foreach (var fleet in fleets.Values) active |= Mask(fleet.Units) != 0;
            if (active || sentActive) MP.Send(StatePacket, Write);
            sentActive = active;
        }

        private static int Mask(Droplet[] units)
        {
            int mask = 0;
            for (int i = 0; i < Slots; i++)
                if (units[i]?.state > 0 && units[i].SwarmIndex >= 0) mask |= 1 << i;
            return mask;
        }

        internal static void Write(BinaryWriter w)
        {
            WriteFleet(w, MP.LocalPlayerId, Droplets.dropletPool);
            foreach (var fleet in fleets.Values) WriteFleet(w, fleet.Owner, fleet.Units);
            w.Write(0);
        }

        private static void WriteFleet(BinaryWriter w, ushort player, Droplet[] units)
        {
            int mask = Mask(units);
            if (mask == 0) return;
            w.Write(mask);
            w.Write(player);
            for (int i = 0; i < Slots; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                var d = units[i];
                var pos = d.GetCurrentUPos() - GameMain.galaxy.stars[d.SwarmIndex].uPosition;
                w.Write((short)d.SwarmIndex);
                w.Write((byte)d.state);
                w.Write((float)pos.x); w.Write((float)pos.y); w.Write((float)pos.z);
            }
        }

        internal static void Read(BinaryReader r)
        {
            foreach (var d in Droplets.dropletPool) d.state = 0;
            for (int mask = r.ReadInt32(); mask != 0; mask = r.ReadInt32())
            {
                ushort player = r.ReadUInt16();
                for (int i = 0; i < Slots; i++)
                {
                    if ((mask & (1 << i)) == 0) continue;
                    int star = r.ReadInt16(), state = r.ReadByte();
                    var relative = new VectorLF3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    if (GameMain.localStar?.index != star) continue;
                    if (player == MP.LocalPlayerId) Droplets.dropletPool[i].state = state;
                    int key = (player << 8) | i;
                    if (!trails.TryGetValue(key, out var trail)) trails[key] = trail = new Trail();
                    trail.Move(star, relative + GameMain.localStar.uPosition);
                }
            }
            ClearExpired(true);
        }

        private sealed class Trail
        {
            private RendererSphere pool;
            private readonly int[] ids = new int[Droplet.bulletCnt];
            private readonly VectorLF3[] offsets = new VectorLF3[Droplet.bulletCnt];
            internal int Updated;

            internal void Move(int star, VectorLF3 position)
            {
                Updated = tick;
                var next = RendererSphere.GetSphere(star);
                if (pool != next)
                {
                    Clear();
                    pool = next;
                    for (int i = 0; i < ids.Length; i++)
                    {
                        ids[i] = pool.AddBullet(new SailBullet(), 1);
                        offsets[i] = i == 0 ? VectorLF3.zero : Utils.RandPosDelta();
                    }
                }
                var first = pool.bulletPool[ids[0]];
                var start = first.maxt > 0 ? first.uBegin + (first.uEnd - first.uBegin) * Mathf.Clamp01(first.t / first.maxt) : position;
                for (int i = 0; i < ids.Length; i++)
                {
                    var offset = offsets[i] * (DysonSphere.renderPlace == ERenderPlace.Universe ? 5 : 100);
                    pool.UpdateBulletTrajectory(ids[i], start + offset, position + offset, VectorLF3.zero, 0, Interval / 60f);
                }
            }

            internal void Clear()
            {
                if (pool != null) foreach (int id in ids) pool.RemoveBullet(id);
                pool = null;
            }
        }

        private static void ClearExpired(bool packet = false)
        {
            expired.Clear();
            foreach (var pair in trails)
                if (tick - pair.Value.Updated > (packet ? 0 : 60)) expired.Add(pair.Key);
            foreach (int key in expired) { trails[key].Clear(); trails.Remove(key); }
        }

        internal static void PlayerLeft(ushort player)
        {
            if (!fleets.TryGetValue(player, out var fleet)) return;
            fleet.FlushCost();
            foreach (var unit in fleet.Units) unit.SetEmpty();
            fleets.Remove(player);
        }

        internal static void Reset()
        {
            foreach (var trail in trails.Values) trail.Clear();
            foreach (var fleet in fleets.Values)
                foreach (var unit in fleet.Units)
                    if (unit.state > 0 && GameMain.galaxy != null) unit.SetEmpty();
            trails.Clear();
            fleets.Clear();
            expired.Clear();
            tick = 0;
            reporting = sentActive = false;
        }
    }
}
