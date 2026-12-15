using System.Collections.Generic;
using System.IO;

namespace DSP_Battle
{
    internal static class ProductionSync
    {
        // InternalUpdate 可在工厂工作线程执行。只记录额外产出，等逻辑帧结束再读工厂映射和发包。
        private static readonly Dictionary<(int[] register, int machine, int entity, int recipe), int> outputs = new Dictionary<(int[], int, int, int), int>();
        private static readonly Dictionary<int[], int> planets = new Dictionary<int[], int>();

        internal static void Register() => MP.RegisterPacket("smelt", Apply);

        internal static void Record(int[] register, ref AssemblerComponent machine)
        {
            if (!MP.IsHost) return;
            var key = (register, machine.id, machine.entityId, machine.recipeId);
            lock (outputs)
            {
                outputs.TryGetValue(key, out int n);
                outputs[key] = n + 1;
            }
        }

        internal static void Flush()
        {
            lock (outputs)
            {
                if (outputs.Count == 0) return;
                var stats = GameMain.statistics.production.factoryStatPool;
                var factories = GameMain.data.factories;
                planets.Clear();
                for (int i = 0; i < GameMain.data.factoryCount && i < stats.Length; i++)
                    if (factories[i] != null && stats[i]?.productRegister != null)
                        planets[stats[i].productRegister] = factories[i].planetId;
                using var stream = new MemoryStream();
                using var w = new BinaryWriter(stream);
                foreach (var entry in outputs)
                {
                    var key = entry.Key;
                    if (!planets.TryGetValue(key.register, out int planet)) continue;
                    w.Write(planet);
                    w.Write(key.machine);
                    w.Write(key.entity);
                    w.Write(key.recipe);
                    w.Write(entry.Value);
                    if (stream.Length >= 16384) SendBatch();
                }
                if (stream.Length > 0) SendBatch();
                outputs.Clear();
                planets.Clear();

                void SendBatch()
                {
                    MP.Send("smelt", writer => writer.Write(stream.GetBuffer(), 0, (int)stream.Length));
                    stream.SetLength(0);
                }
            }
        }

        private static void Apply(BinaryReader r)
        {
            while (r.BaseStream.Position < r.BaseStream.Length)
            {
                int planet = r.ReadInt32(), id = r.ReadInt32(), entity = r.ReadInt32(), recipe = r.ReadInt32(), n = r.ReadInt32();
                var factory = GameMain.galaxy.PlanetById(planet)?.factory;
                var pool = factory?.factorySystem?.assemblerPool;
                if (pool == null || (uint)id >= pool.Length) continue;
                ref var machine = ref pool[id];
                if (machine.id != id || machine.entityId != entity || machine.recipeId != recipe || machine.produced == null
                    || machine.produced.Length == 0 || machine.recipeType != ERecipeType.Smelt) continue;
                machine.produced[0] += n;
                GameMain.statistics.production.factoryStatPool[factory.index].productRegister[machine.recipeExecuteData.products[0]] += n;
            }
        }

        internal static void Reset()
        {
            lock (outputs) outputs.Clear();
            planets.Clear();
        }
    }
}
