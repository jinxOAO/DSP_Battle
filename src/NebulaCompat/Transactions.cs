using DSPCore;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DSP_Battle
{
    internal static class Transactions
    {
        internal enum ActionKind : byte { Reset, Decision, Roll, Choose, Abort }
        private const int CostBytes = 2 * sizeof(int);

        private sealed class Ticket
        {
            internal int Revision, Index;
            internal ActionKind Kind;
            internal string DeliveryKey;
            internal readonly SortedDictionary<int, int> Costs = new SortedDictionary<int, int>();
        }

        private static readonly Dictionary<ushort, Ticket> tickets = new Dictionary<ushort, Ticket>();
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
            MP.RegisterRelay("action", 9 + byte.MaxValue * CostBytes, Prepare);
            MP.RegisterPacket("rewardTip", r => Utils.UIItemUp(r.ReadInt32(), r.ReadInt32()));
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
            else if (MP.IsHost)
            {
                string key = tickets.TryGetValue(player, out var t) ? t.DeliveryKey : DeliveryKey(player);
                Multiplayer.RequestGivePlayerItem(player, item, count, onResult: result =>
                {
                    CheckDelivery(result);
                    if (result.AnyTransferred && result.ActualCount <= count)
                        MP.Send("rewardTip", w => { w.Write(item); w.Write(result.ActualCount); }, player);
                }, reconnectDeliveryKey: key);
            }
        }

        private static void CheckDelivery(PlayerInventoryResult result)
        {
            // 背包和配送栏放不下的物品由游戏抛出，重复发放会复制物品。
            if (result.Status == PlayerInventoryResultStatus.Disconnected || result.Status == PlayerInventoryResultStatus.Unavailable)
                Diagnostics.Warn(DspBattlePlugin.GUID, "delivery",
                    $"玩家 {result.PlayerId} 的物品 {result.ItemId} × {result.RequestedCount} 未送达，{result.Status}");
        }

        // DSPCore 重连时按用户名查找待领物品，断线后已无法通过玩家编号查询。
        private static string DeliveryKey(ushort player)
        {
            if (Multiplayer.TryGetPlayerInventory(player, out var bag) && !string.IsNullOrWhiteSpace(bag.Username))
                return bag.Username;
            return Multiplayer.TryGetPlayerState(player, out var state) ? state.Username : null;
        }

        private static int Revision(ActionKind kind) => kind == ActionKind.Reset ? ProgressSync.SkillRevision :
            kind == ActionKind.Decision ? ProgressSync.EventRevision : ProgressSync.RelicRevision;

        internal static void Request(ActionKind kind, int index = 0)
        {
            if (!MP.IsClient || !MP.Ready) return;
            var t = LocalQuote(kind, index);
            if (t == null) return;
            MP.Request("action", w =>
            {
                w.Write((byte)kind);
                w.Write(index);
                w.Write(t.Revision);
                foreach (var cost in t.Costs) { w.Write(cost.Key); w.Write(cost.Value); }
            });
        }

        private static Ticket LocalQuote(ActionKind kind, int index)
        {
            var t = new Ticket { Kind = kind, Index = index, Revision = Revision(kind) };
            if (!Validate(t)) return null;
            foreach (var cost in t.Costs)
                if (GameMain.mainPlayer.package.GetItemCount(cost.Key) < cost.Value) return null;
            return t;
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
            if (tickets.ContainsKey(player)) return;
            var t = new Ticket { Kind = (ActionKind)r.ReadByte(), Index = r.ReadInt32(), Revision = r.ReadInt32() };
            if (!Validate(t) || r.BaseStream.Length - r.BaseStream.Position != t.Costs.Count * CostBytes) return;
            foreach (var cost in t.Costs)
                if (r.ReadInt32() != cost.Key || r.ReadInt32() != cost.Value) return;
            if (t.Costs.Count == 0)
            {
                Execute(t, player);
                return;
            }

            t.DeliveryKey = DeliveryKey(player);
            tickets.Add(player, t);
            var quote = t.Costs.ToArray();
            var receipts = new List<PlayerInventoryResult>(quote.Length);
            long deadline = GameMain.gameTick + 600;
            foreach (var cost in quote)
                Multiplayer.RequestTakePlayerItem(player, cost.Key, cost.Value, Settle);

            void Settle(PlayerInventoryResult result)
            {
                // 切档后丢弃旧回执。玩家离线时 DSPCore 也会回调，已确认的扣款仍要退还。
                if (!MP.IsHost || !tickets.TryGetValue(player, out var current) || current != t) return;
                receipts.Add(result);
                if (receipts.Count != quote.Length) return;
                try
                {
                    bool paid = receipts.All(p => p.Status == PlayerInventoryResultStatus.Succeeded
                        && p.ActualCount == p.RequestedCount && p.RemainingCount == 0);
                    if (paid && MP.Ready && GameMain.gameTick <= deadline && Validate(t) && quote.SequenceEqual(t.Costs))
                    {
                        Execute(t, player);
                        return;
                    }

                    foreach (var p in receipts)
                    {
                        if (!p.AnyTransferred || p.ActualCount > p.RequestedCount) continue;
                        int inc = (int)System.Math.Min(p.ActualInc, (long)p.ActualCount * Cargo.kIncLevelMax);
                        Multiplayer.RequestGivePlayerItem(player, p.ItemId, p.ActualCount, inc, CheckDelivery,
                            reconnectDeliveryKey: t.DeliveryKey);
                    }
                }
                finally
                {
                    tickets.Remove(player);
                }
            }
        }

        internal static bool PayLocal(ActionKind kind, int index = 0)
        {
            var t = LocalQuote(kind, index);
            if (t == null) return false;
            var paid = new List<(int item, int count, int inc)>();
            var bag = GameMain.mainPlayer.package;
            foreach (var cost in t.Costs)
            {
                int item = cost.Key, n = cost.Value;
                bag.TakeTailItems(ref item, ref n, out int inc, false);
                if (n > 0) paid.Add((cost.Key, n, inc));
                if (n == cost.Value) continue;
                foreach (var payment in paid)
                    GameMain.mainPlayer.TryAddItemToPackage(payment.item, payment.count, payment.inc, true);
                return false;
            }
            return true;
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

        internal static void Reset()
        {
            tickets.Clear();
            respawn = null;
            Relic.isUsingResurrectCoin = false;
        }
    }
}
