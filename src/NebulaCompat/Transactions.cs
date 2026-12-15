using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DSP_Battle
{
    internal static class Transactions
    {
        internal enum ActionKind : byte { Reset, Decision, Roll, Choose, Abort }

        private sealed class Ticket
        {
            internal long Id;
            internal int Revision, Index;
            internal ActionKind Kind;
            internal long Deadline;
            internal bool Settled, Accepted;
            internal readonly Dictionary<int, int> Costs = new Dictionary<int, int>();
        }

        private static readonly Dictionary<ushort, Ticket> tickets = new Dictionary<ushort, Ticket>();
        private static readonly Dictionary<int, (int count, int inc)> paid = new Dictionary<int, (int, int)>();
        private static long serial, awaiting, retryAt;
        private static Ticket requested;
        private static PlayerAction_Death respawn;
        private static int respawnMode;

        internal static void Register()
        {
            MP.RegisterRelay("revive", 1, (r, player) =>
            {
                int mode = r.ReadByte();
                if (mode != 2 && mode != 3) return;
                bool approved = Relic.resurrectCoinCount > 0 && !GameMain.data.gameDesc.isSandboxMode;
                if (approved) Relic.resurrectCoinCount--;
                if (!MP.Send("revive", w => w.Write(approved), player) && approved) Relic.resurrectCoinCount++;
                MP.Publish();
            });
            MP.RegisterPacket("revive", r =>
            {
                var action = respawn;
                respawn = null;
                if (!r.ReadBoolean() || action == null || GameMain.mainPlayer.isAlive) return;
                Relic.isUsingResurrectCoin = true;
                GameMain.mainPlayer.deathCount--;
                action.Respawn(respawnMode);
            });
            MP.RegisterRelay("allocate", 4 * (1 + SkillPoints.skillCountL + SkillPoints.skillCountR), (r, _) =>
            {
                if (r.ReadInt32() != ProgressSync.SkillRevision) return;
                var left = new int[SkillPoints.skillCountL];
                var right = new int[SkillPoints.skillCountR];
                for (int i = 0; i < left.Length; i++) left[i] = r.ReadInt32();
                for (int i = 0; i < right.Length; i++) right[i] = r.ReadInt32();
                SkillPoints.Allocate(left, right);
            });
            MP.RegisterRelay("action", 9, Prepare);
            MP.RegisterPacket("quote", Pay);
            MP.RegisterRelay("paid", 9, Settle);
            MP.RegisterPacket("result", r =>
            {
                if (r.ReadInt64() != awaiting || awaiting == 0) return;
                if (!r.ReadBoolean()) Refund();
                paid.Clear();
                awaiting = 0;
                requested = null;
            });
            MP.RegisterPacket("reward", r => Grant(0, r.ReadInt32(), r.ReadInt32()));
        }

        internal static void Revive(PlayerAction_Death action, int mode)
        {
            if (respawn != null || Relic.resurrectCoinCount <= 0) return;
            respawn = action;
            respawnMode = mode;
            if (!MP.Request("revive", w => w.Write((byte)mode))) respawn = null;
        }

        internal static bool WaitingForRevive => respawn != null;

        internal static void Allocate(int[] left, int[] right)
        {
            MP.Request("allocate", w =>
            {
                w.Write(ProgressSync.SkillRevision);
                foreach (int n in left) w.Write(n);
                foreach (int n in right) w.Write(n);
            });
        }

        internal static void Grant(ushort player, int item, int count)
        {
            if (player == 0)
            {
                GameMain.mainPlayer.TryAddItemToPackage(item, count, 0, true);
                Utils.UIItemUp(item, count);
            }
            else MP.Send("reward", w => { w.Write(item); w.Write(count); }, player);
        }

        private static int Revision(ActionKind kind) => kind == ActionKind.Reset ? ProgressSync.SkillRevision :
            kind == ActionKind.Decision ? ProgressSync.EventRevision : ProgressSync.RelicRevision;

        internal static void Request(ActionKind kind, int index = 0)
        {
            if (!MP.IsClient || !MP.Ready || awaiting != 0) return;
            requested = new Ticket { Kind = kind, Index = index, Revision = Revision(kind) };
            MP.Request("action", w => { w.Write((byte)kind); w.Write(index); w.Write(Revision(kind)); });
        }

        // 报价和结算共用同一份校验，主机从当前事件和技能表重算所需物品。
        private static bool Validate(Ticket t)
        {
            if (t.Revision != Revision(t.Kind)) return false;
            t.Costs.Clear();
            switch (t.Kind)
            {
                case ActionKind.Reset:
                    int price = UISkillPointsWindow.ResetCost();
                    if (price <= 0) return false;
                    t.Costs.Add(6006, price);
                    return true;
                case ActionKind.Decision:
                    var rec = EventSystem.recorder;
                    if (rec == null || rec.protoId <= 0 || rec.decodeTimeSpend < rec.decodeTimeNeed ||
                        !EventSystem.protos.TryGetValue(rec.protoId, out var proto) || (uint)t.Index >= proto.decisionLen) return false;
                    foreach (int i in proto.decisionRequestNeed[t.Index])
                    {
                        if (EventRecorder.RequestKind(rec.requestId[i], out int id) == 1)
                        {
                            if (rec.requestCount[i] <= 0) continue;
                            t.Costs.TryGetValue(id, out int n);
                            t.Costs[id] = n + rec.requestCount[i];
                        }
                        else if (rec.requestMeet[i] < rec.requestCount[i]) return false;
                    }
                    return true;
                case ActionKind.Roll:
                    if (!UIRelic.ChoiceReady) return false;
                    if (Relic.rollCount > 0) t.Costs.Add(5201, Relic.basicMatrixCost << Relic.rollCount);
                    return true;
                case ActionKind.Choose:
                    if (!UIRelic.ChoiceReady || (uint)t.Index >= Relic.alternateRelics.Length) return false;
                    int code = Relic.alternateRelics[t.Index];
                    return code >= 0 || Relic.HaveRelic((-code - 1) / 100, (-code - 1) % 100);
                case ActionKind.Abort:
                    return UIRelic.ChoiceReady;
                default:
                    return false;
            }
        }

        private static void Prepare(BinaryReader r, ushort player)
        {
            var t = new Ticket { Kind = (ActionKind)r.ReadByte(), Index = r.ReadInt32(), Revision = r.ReadInt32() };
            if (tickets.TryGetValue(player, out var old) && !old.Settled && old.Deadline > GameMain.gameTick) return;
            if (!Validate(t)) return;
            if (t.Costs.Count == 0)
            {
                Execute(t, player);
                return;
            }
            t.Id = ++serial;
            t.Deadline = GameMain.gameTick + 600;
            tickets[player] = t;
            MP.Send("quote", w =>
            {
                w.Write(t.Id);
                w.Write((byte)t.Kind);
                w.Write(t.Index);
                w.Write(t.Revision);
                w.Write(t.Costs.Count);
                foreach (var entry in t.Costs) { w.Write(entry.Key); w.Write(entry.Value); }
            }, player);
        }

        private static void Pay(BinaryReader r)
        {
            long id = r.ReadInt64();
            if (awaiting != 0 || requested == null) return;
            var t = requested;
            bool match = (ActionKind)r.ReadByte() == t.Kind && r.ReadInt32() == t.Index && r.ReadInt32() == t.Revision && Validate(t);
            var bag = GameMain.mainPlayer.package;
            if (match && r.ReadInt32() == t.Costs.Count)
            {
                var remaining = new Dictionary<int, int>(t.Costs);
                for (int i = 0; i < t.Costs.Count; i++)
                {
                    int item = r.ReadInt32(), amount = r.ReadInt32();
                    if (!remaining.TryGetValue(item, out int need) || amount != need || bag.GetItemCount(item) < amount) match = false;
                    remaining.Remove(item);
                }
            }
            else match = false;
            if (match) Take(t.Costs);
            awaiting = id;
            if (!Acknowledge())
            {
                Refund();
                awaiting = 0;
                requested = null;
            }
        }

        internal static bool PayLocal(ActionKind kind, int index = 0)
        {
            var t = new Ticket { Kind = kind, Index = index, Revision = Revision(kind) };
            if (!Validate(t) || !Take(t.Costs)) return false;
            paid.Clear();
            return true;
        }

        private static bool Take(Dictionary<int, int> costs)
        {
            var bag = GameMain.mainPlayer.package;
            foreach (var cost in costs)
                if (bag.GetItemCount(cost.Key) < cost.Value) return false;
            foreach (var cost in costs)
            {
                int item = cost.Key, n = cost.Value;
                bag.TakeTailItems(ref item, ref n, out int inc, false);
                if (n > 0) paid[cost.Key] = (n, inc);
                if (n == cost.Value) continue;
                Refund();
                return false;
            }
            return true;
        }

        private static bool Acknowledge()
        {
            retryAt = GameMain.gameTick + 120;
            return MP.Request("paid", w => { w.Write(awaiting); w.Write(paid.Count > 0); });
        }

        private static void Settle(BinaryReader r, ushort player)
        {
            long id = r.ReadInt64();
            bool success = r.ReadBoolean();
            bool accepted = false;
            if (tickets.TryGetValue(player, out var t) && id == t.Id)
            {
                if (!t.Settled)
                {
                    t.Settled = true;
                    var quote = t.Costs.ToArray();
                    if (success && GameMain.gameTick <= t.Deadline && Validate(t) && quote.SequenceEqual(t.Costs))
                    {
                        t.Accepted = true;
                        Execute(t, player);
                    }
                }
                accepted = t.Accepted;
            }
            MP.Send("result", w => { w.Write(id); w.Write(accepted); }, player);
        }

        private static void Execute(Ticket t, ushort player)
        {
            switch (t.Kind)
            {
                case ActionKind.Reset: SkillPoints.ResetAll(); break;
                case ActionKind.Decision: EventSystem.Decision(t.Index, player); break;
                case ActionKind.Roll: UIRelic.RollNewAlternateRelics(false, true); break;
                case ActionKind.Choose: UIRelic.AcceptRemoteChoice(t.Index, player); break;
                case ActionKind.Abort: UIRelic.AbortSelection(player); break;
            }
            MP.Publish();
        }

        private static void Refund()
        {
            foreach (var item in paid)
                GameMain.mainPlayer.TryAddItemToPackage(item.Key, item.Value.count, item.Value.inc, true);
            paid.Clear();
        }

        internal static void Tick()
        {
            if (MP.IsClient && awaiting != 0 && GameMain.gameTick >= retryAt) Acknowledge();
        }

        internal static void PlayerLeft(ushort player) => tickets.Remove(player);

        internal static void Reset()
        {
            tickets.Clear();
            respawn = null;
            Relic.isUsingResurrectCoin = false;
            paid.Clear();
            requested = null;
            serial = awaiting = retryAt = 0;
        }
    }
}
