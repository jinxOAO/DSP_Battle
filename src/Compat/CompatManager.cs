using DSPCore;
using System.Collections.Generic;

namespace DSP_Battle.src.Compat
{
    internal static class CompatManager
    {
        internal const string UniverseGenTweak_GUID = "org.soardev.universegentweaks";
        internal const string GB_GUID = "org.LoShin.GenesisBook";
        internal static bool UniverseGenTweak { get; private set; }
        internal static bool GB { get; private set; }
        internal static int BombItemId { get; private set; } = 1606;
        private static int fusionFuelId;
        private static readonly HashSet<int> megaBuildings = new HashSet<int>();
        private static readonly HashSet<ERecipeType> assemblyTypes = new HashSet<ERecipeType> { ERecipeType.Assemble };

        internal static void Init()
        {
            GB = PatchConditions.PluginLoaded(GB_GUID);
            UniverseGenTweak = PatchConditions.PluginLoaded(UniverseGenTweak_GUID);
        }

        internal static int RocketFuelSlot(int[] inputs)
        {
            int slot = System.Array.IndexOf(inputs, 1802);
            return slot >= 0 || fusionFuelId == 0 ? slot : System.Array.IndexOf(inputs, fusionFuelId);
        }

        internal static bool IsMegaBuilding(int id) => megaBuildings.Contains(id);
        internal static bool IsAssembly(ERecipeType type) => assemblyTypes.Contains(type);

        internal static void ResolveProtos(ProtoPhaseContext data)
        {
            if (!GB) return;
            // 创世之书的数据文件用原型名称标识建筑与炮弹，显示语言不影响 Name。
            foreach (var item in data.Access.Items())
            {
                switch (item.Name)
                {
                    case "天穹装配厂":
                    case "物质裂解塔":
                    case "埃克森美孚化工厂":
                    case "“工业先锋”精密加工中心":
                    case "物质分解设施":
                    case "“苍穹”粒子加速器":
                        megaBuildings.Add(item.ID);
                        break;
                    case "氘氦混合燃料棒":
                        fusionFuelId = item.ID;
                        break;
                    case "反物质炮弹组":
                        BombItemId = item.ID;
                        break;
                }
            }
            foreach (var type in GameEnums.GetRecipeTypes())
            {
                if (type.OwnerModGuid != GB_GUID) continue;
                if (type.DisplayName == "标准制造" || type.DisplayName == "高精度加工" || type.DisplayName == "所有制造")
                    assemblyTypes.Add((ERecipeType)(type.CustomEnumValue ?? GameEnums.CustomRecipeTypeValue));
            }
        }
    }
}
