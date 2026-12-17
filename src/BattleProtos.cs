using DSPCore;
using DSP_Battle.src.Compat;
using MoreMegaStructure;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DSP_Battle
{
    static class BattleProtos
    {
        internal const string Assets = "Assets/DSPBattle/";
        private const string MegaGuid = "Gnimaerd.DSP.plugin.MoreMegaStructure";
        private const string MegaPrefix = MegaGuid + ":";
        public const int UnlockFunctionBegin = 771;
        internal static readonly int[] UpgradeTechIds = new int[8];
        internal static int MedalId, DamagePopupId, BosonTechId, ExpTechId, GuideTechId;
        internal static int DropletId, IntegratedComponentId, ScienceRocketRecipeId;
        private static int cannonTechId;
        private static readonly HashSet<int> rockets = new HashSet<int>();

        internal static void Register(ModContext mod)
        {
            Techs.OnUnlockEffect(UnlockFunctionBegin, DspBattlePlugin.GUID, (history, value, level) =>
            {
                Relic.CheckMaxRelic();
                Relic.PunishmenWhenUnlockRelicSlot();
            });
            Techs.SetUnlockEffectText(UnlockFunctionBegin, DspBattlePlugin.GUID, (tech, value) =>
                "元驱动栏位数量".Translate() + " +" + (int)(value > 0.0 ? value + 0.5 : value - 0.5));
            InitEventProtos();
            mod.Data(AddProtos, after: new[] { MegaGuid });
            mod.DataUpdates(AddRecipes, after: new[] { MegaGuid });
            mod.DataFinalFixes(data =>
            {
                data.FindItem(DropletId).DescFields = new[] { 81, 82, 80, 59, 11, 1 };
                Items.SetPropertyDisplay(DropletId, 80, DspBattlePlugin.GUID, () => "伤害".Translate(),
                    () => Relic.HaveRelic(0, 10)
                        ? (Configs.dropletAtk / 100).ToString("0.0") + "<color=#61D8FFB8> + " + (Droplets.bonusDamage / 100).ToString("0.0#") + "</color> hp"
                        : (Configs.dropletAtk / 100).ToString("0.0") + " hp");
                Items.SetPropertyDisplay(DropletId, 81, DspBattlePlugin.GUID, () => "最大耐久度".Translate(), () => "∞");
                Items.SetPropertyDisplay(DropletId, 82, DspBattlePlugin.GUID, () => "伤害类型".Translate(),
                    () => "子弹伤害类型".Translate() + "伤害类型特殊".Translate());
                TCFVPerformanceMonitor.Register(mod);
            }, after: new[] { MegaGuid });
            mod.DataPostLoad(data =>
            {
                ConfigureDroplet(data);
                CompatManager.ResolveProtos(data);
            }, after: new[] { MegaGuid, CompatManager.GB_GUID });
        }

        private static void AddProtos(ProtoPhaseContext data)
        {
            var medal = data.CreateItem("guardian_medal", preferredId: 9513).StackSize(1).Type(EItemType.Decoration)
                .Icon(Assets + "rank10").CargoColors(Color.white, new Color(0.7f, 0.4f, 0.1f)).Proto;
            medal.Name = "星河卫士奖章";
            medal.Description = "星河卫士奖章描述";
            medal.IconTag = "tcmedal";
            medal.GridIndex = 9998;
            medal.UnlockKey = -2;
            MedalId = medal.ID;
            data.RegisterLegacyId(ProtoKind.Item, "guardian_medal", 9513, "moddsv");

            var popup = data.CreateItem("droplet_damage", preferredId: 9514).StackSize(100).Type(EItemType.Material)
                .Icon(Assets + "r0-10").CargoColors(Color.gray, Color.gray).Proto;
            popup.Name = "水滴伤害增加";
            popup.IconTag = "tcdamage";
            popup.GridIndex = 9999;
            DamagePopupId = popup.ID;
            data.RegisterLegacyId(ProtoKind.Item, "droplet_damage", 9514, "moddsv");

            TechProtoBuilder Tech(string key, int preferred, string name, long hash, string title = null)
            {
                var builder = data.CreateTech(key, hashNeeded: hash, preferredId: preferred).Hidden();
                builder.Proto.Name = title ?? name;
                builder.Proto.PropertyOverrideItemArray = Array.Empty<IDCNT>();
                builder.Proto.Desc = name + "描述";
                builder.Proto.Conclusion = name + "结论";
                builder.Proto.IconTag = "tc" + preferred;
                data.RegisterLegacyId(ProtoKind.Tech, key, preferred, "moddsv");
                return builder;
            }

            // 黑雾矩阵在原版走物品研究，扩展实验室矩阵的模组可改变这项判定。
            int techPosXBias = CompatManager.GB ? -8 : 0;
            bool labAcceptsFog = Array.IndexOf(LabComponent.matrixIds, 5201) >= 0;
            BosonTechId = Tech("boson_control", 1999, "玻色子操控", 72000).AsTechnology().Position(65 + techPosXBias, -7)
                .Icon(Assets + "bosontech").PreTechImplicit(1823).PreItem(5201).LabTech(labAcceptsFog).Matrix(5201, 400).Id;
            ExpTechId = Tech("provide_hash", 1998, "提供算力", 299792458000L, "提供算力名称").AsTechnology()
                .Position(65 + techPosXBias, -11).Icon(Assets + "rank10").PreItem(MedalId).Matrix(6006, 2).Id;
            if (!data.TryResolveTechId(MegaPrefix + "nicoll_dyson_beam", out cannonTechId))
                throw new InvalidOperationException("Missing MoreMegaStructure technology nicoll_dyson_beam.");
            var guide = Tech("micro_star_guidance", 1997, "微型恒星能量引导", 36000).AsTechnology().Position(69 + techPosXBias, -3)
                .PreTech(cannonTechId).PreItem(5201).LabTech(labAcceptsFog).Matrix(5201, 400).Proto;
            guide.IconPath = "icons/achievement/115";
            GuideTechId = guide.ID;

            for (int i = 0; i < UpgradeTechIds.Length; i++)
            {
                int level = i + 1;
                long hash = level == 1 ? 72000 : 36000L * level * level;
                var slot = Tech("drive_slot_" + level, 6601 + i, "元驱动挂载点位扩展", hash, "元驱动挂载点位扩展" + level)
                    .AsUpgrade().Position(9 + 4 * i, -107).Icon(Assets + "techmd").PreTechImplicit(1303)
                    .PreItem(5201).PreItem(MedalId).LabTech(labAcceptsFog).Matrix(5201, level == 1 ? 900 : level == 2 ? 1800 : 3600);
                if (i > 0) slot.PreTech(UpgradeTechIds[i - 1]);
                slot.Proto.Level = slot.Proto.MaxLevel = level;
                slot.Proto.UnlockFunctions = new[] { UnlockFunctionBegin };
                slot.Proto.UnlockValues = new[] { 1.0 };
                UpgradeTechIds[i] = slot.Id;
            }

            // 巨构在 DataUpdates 创建共享配方，并把它们挂到这里分配的科技上。
            DspBattlePlugin.Battle.ConfigureTechnology(BosonTechId, CanAssign);
            if (DFGEliteUnits.Enabled) DFGEliteUnits.Register(data);
        }

        private static MegaStructureValidationResult CanAssign(EMegaType type, StarData star)
        {
            if (type == EMegaType.StarCannon && !GameMain.history.TechUnlocked(cannonTechId))
                return new MegaStructureValidationResult(false, "先解锁恒星炮科技警告".Translate());
            if (type == EMegaType.ScienceNexus && !GameMain.history.TechUnlocked(1508) && !GameMain.history.ItemUnlocked(MegaItem("science_rocket")))
                return new MegaStructureValidationResult(false, "警告巨构科技未解锁".Translate());
            return new MegaStructureValidationResult(true);
        }

        private static int MegaItem(string key)
        {
            if (DspBattlePlugin.Battle.TryGetItemId(key, out int id)) return id;
            throw new InvalidOperationException($"Missing MoreMegaStructure item {key}.");
        }

        internal static bool IsMegaRocket(int id) => rockets.Contains(id);

        private static void AddRecipes(ProtoPhaseContext data)
        {
            var recipe = data.CreateRecipe("craft_guardian_medal", ERecipeType.Smelt, 60, preferredId: 382)
                .Input(1104, 2).Output(MedalId, 1).Handcraft().Icon(Assets + "rank10").Proto;
            recipe.Explicit = false;
            recipe.Name = "星河卫士奖章";
            recipe.Description = "星河卫士奖章描述";
            recipe.IconTag = "tcrmedal";
            recipe.GridIndex = 9998;
            data.RegisterLegacyId(ProtoKind.Recipe, "craft_guardian_medal", 382, "moddsv");

            DropletId = MegaItem(BattleService.DropletKey);
            IntegratedComponentId = MegaItem(BattleService.IntegratedComponentKey);
            if (!data.TryResolveRecipeId(MegaPrefix + "craft_science_rocket", out ScienceRocketRecipeId))
                throw new InvalidOperationException("Missing MoreMegaStructure recipe craft_science_rocket.");
            rockets.Clear();
            foreach (var key in new[] { "matter_rocket", "science_rocket", "warp_rocket", "assembly_rocket", "crystal_rocket", "cannon_rocket" })
                rockets.Add(MegaItem(key));
            BindEventItems();
        }




        // 模型挂载后才能确定水滴使用的预制体。
        private static void ConfigureDroplet(ProtoPhaseContext data)
        {
            var droplet = data.FindItem(DropletId);
            if (droplet == null) throw new InvalidOperationException($"Missing droplet item {DropletId}.");
            if (droplet.prefabDesc == null || droplet.prefabDesc == PrefabDesc.none)
                droplet.prefabDesc = new PrefabDesc();
            droplet.prefabDesc.craftUnitMaxMovementSpeed = 30000;
            droplet.prefabDesc.workEnergyPerTick = 500000;
        }

        // 在import末尾调用
        public static void UnlockTutorials(int i = -1)
        {
            if (i == -1)
            {
                for (int id = 42; id <= 44; id++)
                {
                    GameMain.history.UnlockTutorial(id);
                }
            }
            else
                GameMain.history.UnlockTutorial(i);
        }

        //public static Text infoLabel = null;
        //public static Text infoValue = null;

        //public static void InitTechInfoUIs()
        //{
        //    GameObject infoLabelObj = GameObject.Find("UI Root/Overlay Canvas/In Game/Fullscreen UIs/Tech Tree/info-panel/label");
        //    infoLabel = infoLabelObj.GetComponent<Text>();

        //    GameObject infoValueObj = GameObject.Find("UI Root/Overlay Canvas/In Game/Fullscreen UIs/Tech Tree/info-panel/value");
        //    infoValue = infoValueObj.GetComponent<Text>();

        //}


        //[HarmonyPostfix]
        //[HarmonyPatch(typeof(UITechTree), "OnPageChanged")]
        //public static void OnPageChangedPatch(ref UITechTree __instance)
        //{
        //    if (infoLabel == null)
        //        InitTechInfoUIs();

        //    if (infoLabel.text.Split('\n').Length < 38)
        //    {
        //        //infoLabel.text = infoLabel.text + "\r\n\r\n" + "子弹伤害".Translate() + "\r\n" + "相位裂解光束伤害".Translate() + "\r\n"
        //        //    + "导弹伤害".Translate() + "\r\n" + "子弹飞行速度".Translate() + "\r\n" + "导弹飞行速度".Translate() + "\r\n" + "虫洞干扰半径".Translate() + "\r\n" + "水滴控制上限".Translate();
        //        infoLabel.text = infoLabel.text + "\r\n\r\n" + "子弹相位伤害".Translate() + "\r\n" +
        //            "子弹导弹速度".Translate() + "\r\n" + "虫洞干扰半径".Translate() + "\r\n" + "水滴控制上限".Translate();
        //    }
        //}

        private static void InitEventProtos()
        {
            EventSystem.protos = new Dictionary<int, EventProto>();
            EventSystem.alterProtos = new Dictionary<int, List<int>>();
            // 1 接入点
            {
                int id = 1001; // 没有任何圣物时，获得圣物必定为此事件
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { }, new int[] { });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { }, new int[] { 19997, 24 }, new int[] { 0, 600 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 1002; // 通用圣物发现的首个事件
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { }, new int[] { });
                ep.SetDecision(0, new int[] { }, new int[] { -1, 25201 }, new int[] { 0, 100 });
                ep.SetDecision(1, new int[] { }, new int[] { 12, 21 }, new int[] { 0, 1800 });
                EventSystem.protos.Add(id, ep);
            }
            // 2
            {
                int id = 2001;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 1 }, new int[] { 300 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19999, 25 }, new int[] { 0, 3600 * 3 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2002;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 400 }, new int[] { 0 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 18101 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2003;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 9999 }, new int[] { 100 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19999, 24 }, new int[] { 0, 1800 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2004;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 11305, 30000 }, new int[] { 50, 1 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19999, 24 }, new int[] { 0, 3600 * 8 });
                ep.SetDecision(2, new int[] { 1 }, new int[] { 19999, 24 }, new int[] { 0, 1200 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2101;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 1 }, new int[] { 300 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19999, 25 }, new int[] { 0, 3600 * 3 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2102;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 400 }, new int[] { 0 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 18101 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2103;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 9999 }, new int[] { 100 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19999, 24 }, new int[] { 0, 1800 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2104;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 11305, 30000 }, new int[] { 50, 1 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19999, 24 }, new int[] { 0, 3600 * 8 });
                ep.SetDecision(2, new int[] { 1 }, new int[] { 19999, 24 }, new int[] { 0, 1200 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2201;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 1 }, new int[] { 400 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 13, 23 }, new int[] { 0, 3600 * 3 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2202;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 300 }, new int[] { 0 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 13, 21 }, new int[] { 0, 1800 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2203;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 300 }, new int[] { 0 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 14 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2204;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 89999 }, new int[] { 1000 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 13, 21 }, new int[] { 0, 1800 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2301;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 1, 1 }, new int[] { 500, 500 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 13, 23 }, new int[] { 0, 3600 * 3 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2302;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 200 }, new int[] { 0 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 13, 21 }, new int[] { 0, 3600 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2303;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 5 }, new int[] { 50 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 13, 21 }, new int[] { 0, 7200 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 2304;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 89999 }, new int[] { 10000 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 13, 21 }, new int[] { 0, 3600 });
                EventSystem.protos.Add(id, ep);
            }
            // 3
            {
                int id = 3201;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 1 }, new int[] { 300 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19999, 25 }, new int[] { 0, 3600 * 3 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 3202;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 400 }, new int[] { 0 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 18101 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 3203;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 9999 }, new int[] { 150 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19999, 24 }, new int[] { 0, 1800 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 3204;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 11305, 30000 }, new int[] { 80, 1 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19999, 24 }, new int[] { 0, 3600 * 8 });
                ep.SetDecision(2, new int[] { 1 }, new int[] { 19999, 24 }, new int[] { 0, 1200 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 3301;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 100, 100 }, new int[] { 100, 0 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 14, 6, 7 }, new int[] { 0, -25, -25 });
                ep.SetDecision(2, new int[] { 1 }, new int[] { 14 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 3302;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 9 }, new int[] { 15 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 14 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 3303;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 9999, 9996, 11305 }, new int[] { 400, 3, 500 });
                ep.SetDecision(0, new int[] { }, new int[] { -1, 25201 }, new int[] { 0, 800 });
                ep.SetDecision(1, new int[] { 2 }, new int[] { 14 }, new int[] { 0 });
                ep.SetDecision(2, new int[] { 1 }, new int[] { 14 }, new int[] { 0 });
                ep.SetDecision(3, new int[] { 0 }, new int[] { 14 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 3304;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 9995, 15201 }, new int[] { 10, 1000 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 14, 8 }, new int[] { 0, 100 });
                ep.SetDecision(2, new int[] { 1 }, new int[] { 14 }, new int[] { 0 });
                ep.SetDecision(3, new int[] { }, new int[] { 14, 2 }, new int[] { 0, -1 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 3401;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 5 }, new int[] { 0 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 14 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 3402;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 89999 }, new int[] { 30000 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 14 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 3403;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 9999, 9996, 11305 }, new int[] { 500, 5, 600 });
                ep.SetDecision(0, new int[] { }, new int[] { -1, 25201 }, new int[] { 0, 800 });
                ep.SetDecision(1, new int[] { 2 }, new int[] { 14 }, new int[] { 0 });
                ep.SetDecision(2, new int[] { 1 }, new int[] { 14 }, new int[] { 0 });
                ep.SetDecision(3, new int[] { 0 }, new int[] { 14 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 3404;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 9995, 15201 }, new int[] { 10, 1000 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 14, 8 }, new int[] { 0, 100 });
                ep.SetDecision(2, new int[] { 1 }, new int[] { 14 }, new int[] { 0 });
                ep.SetDecision(3, new int[] { }, new int[] { 14, 2 }, new int[] { 0, -1 });
                EventSystem.protos.Add(id, ep);
            }
            // 4
            {
                int id = 4201;
                var ep = new EventProto(id);
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { }, new int[] { 19999, 24, 6, 7 }, new int[] { 0, 3600 * 3, -25, -50 });
                ep.SetDecision(2, new int[] { 0 }, new int[] { 19999, 24 }, new int[] { 0, 3600 * 10 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 4301;
                var ep = new EventProto(id);
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { }, new int[] { 19998, 6, 7 }, new int[] { 0, -25, -50 });
                ep.SetDecision(2, new int[] { 0 }, new int[] { 19998 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 4302;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 30000 }, new int[] { 3 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19998 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 4303;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 9999 }, new int[] { 300 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19998 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 4304;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 1, 1 }, new int[] { 500, 500 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19998, 22 }, new int[] { 0, 3600 * 3 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 4401;
                var ep = new EventProto(id);
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { }, new int[] { 19998, 6, 7 }, new int[] { 0, -25, -50 });
                ep.SetDecision(2, new int[] { 0 }, new int[] { 19998 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 4402;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 30000 }, new int[] { 3 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19998 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 4403;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 9999 }, new int[] { 1200 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19998 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 4404;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 1, 1 }, new int[] { 800, 800 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19998, 22 }, new int[] { 0, 3600 * 3 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 4405;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 5 }, new int[] { 0 });
                ep.SetDecision(0, new int[] { }, new int[] { -1 }, new int[] { 0 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19998 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            // 8 用于衔接末尾
            {
                int id = 8101;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { }, new int[] { });
                ep.SetDecision(0, new int[] { }, new int[] { 19999, 24 }, new int[] { 0, 1200 });
                EventSystem.protos.Add(id, ep);
            }
            // 9
            {
                int id = 9997;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { }, new int[] { });
                ep.SetDecision(0, new int[] { }, new int[] { 0 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 9998;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { 15205, 15204, 15202 }, new int[] { 300, 500, 500 });
                ep.SetDecision(0, new int[] { }, new int[] { 19999, 24 }, new int[] { 0, 3600 * 5 });
                ep.SetDecision(1, new int[] { 0 }, new int[] { 19999, 24, 9 }, new int[] { 0, 3600 * 5, 3 });
                ep.SetDecision(2, new int[] { 1 }, new int[] { 19999, 24, 8 }, new int[] { 0, 3600 * 5, 25 });
                ep.SetDecision(3, new int[] { 2 }, new int[] { 19999, 24, 6, 7 }, new int[] { 0, 3600 * 5, 25, 25 });
                EventSystem.protos.Add(id, ep);
            }
            {
                int id = 9999;
                var ep = new EventProto(id);
                ep.SetRequest(new int[] { }, new int[] { });
                ep.SetDecision(0, new int[] { }, new int[] { 0 }, new int[] { 0 });
                EventSystem.protos.Add(id, ep);
            }

        }

        private static void BindEventItems()
        {
            int computer = MegaItem("quantum_computer");
            int ring = MegaItem("constraint_ring");
            int disc = MegaItem("resonance_disc");
            EventSystem.protos[4201].SetRequest(new[] { EventRecorder.ProtoRequest(1, computer) }, new[] { 10 });
            EventSystem.protos[4301].SetRequest(new[] { EventRecorder.ProtoRequest(1, computer) }, new[] { 100 });
            EventSystem.protos[4401].SetRequest(new[] { EventRecorder.ProtoRequest(1, computer) }, new[] { 200 });
            EventSystem.alterItems = new List<List<Tuple<int, int>>>();
            List<Tuple<int, int>> altItem0 = new List<Tuple<int, int>>();
            for (int i = 1101; i <= 1109; i++)
            {
                if (i != 1107 && i != 1102)
                    altItem0.Add(new Tuple<int, int>(i, 100));
            }
            for (int i = 1201; i <= 1203; i++)
            {
                altItem0.Add(new Tuple<int, int>(i, 50));
            }
            altItem0.Add(new Tuple<int, int>(1301, 50));
            EventSystem.alterItems.Add(altItem0);

            List<Tuple<int, int>> altItem1 = new List<Tuple<int, int>>
            {
                new Tuple<int, int>(1107, 200),
                new Tuple<int, int>(1119, 100),
                new Tuple<int, int>(1204, 200),
                new Tuple<int, int>(1205, 100),
                new Tuple<int, int>(1206, 100),
                new Tuple<int, int>(1303, 100),
                new Tuple<int, int>(1401, 50)
            };
            EventSystem.alterItems.Add(altItem1);

            List<Tuple<int, int>> altItem2 = new List<Tuple<int, int>>
            {
                new Tuple<int, int>(1107, 300),
                new Tuple<int, int>(1119, 200),
                new Tuple<int, int>(1124, 400),
                new Tuple<int, int>(1125, 100),
                new Tuple<int, int>(1205, 200),
                new Tuple<int, int>(1206, 200),
                new Tuple<int, int>(1303, 200),
                new Tuple<int, int>(1304, 100),
                new Tuple<int, int>(1305, 40)
            };
            EventSystem.alterItems.Add(altItem2);

            List<Tuple<int, int>> altItem3 = new List<Tuple<int, int>>
            {
                new Tuple<int, int>(1124, 500),
                new Tuple<int, int>(1125, 200),
                new Tuple<int, int>(1126, 200),
                new Tuple<int, int>(1127, 100),
                new Tuple<int, int>(1205, 400),
                new Tuple<int, int>(1206, 400),
                new Tuple<int, int>(1209, 50),
                new Tuple<int, int>(1304, 300),
                new Tuple<int, int>(1305, 100),
                new Tuple<int, int>(1402, 200),
                new Tuple<int, int>(1403, 200),
                new Tuple<int, int>(1803, 30),
                new Tuple<int, int>(ring, 50),
                new Tuple<int, int>(disc, 80),
                new Tuple<int, int>(6005, 100)
            };
            EventSystem.alterItems.Add(altItem3);


            List<Tuple<int, int>> altItem4 = new List<Tuple<int, int>>
            {
                new Tuple<int, int>(1126, 300),
                new Tuple<int, int>(1127, 200),
                new Tuple<int, int>(1205, 600),
                new Tuple<int, int>(1206, 600),
                new Tuple<int, int>(1209, 100),
                new Tuple<int, int>(1210, 300),
                new Tuple<int, int>(1304, 400),
                new Tuple<int, int>(1305, 200),
                new Tuple<int, int>(1402, 400),
                new Tuple<int, int>(1403, 400),
                new Tuple<int, int>(1804, 30),
                new Tuple<int, int>(ring, 120),
                new Tuple<int, int>(disc, 150),
                new Tuple<int, int>(computer, 50),
                new Tuple<int, int>(6005, 200),
                new Tuple<int, int>(6006, 150),
                new Tuple<int, int>(5202, 300),
                new Tuple<int, int>(5203, 200),
                new Tuple<int, int>(5204, 300),
                new Tuple<int, int>(5205, 50)
            };
            EventSystem.alterItems.Add(altItem4);

            EventSystem.maxProbabilityBy10Minutes = new List<double>
            {
                0, // 0-10
                0, // 10-20min
                0.0001, // 20-30min
                0.0002, // 30-40min
                0.0005, // 40-50min
                0.001, // 50-60min
                0.002, // 60-70min
                0.003, // 70-80min
                0.004, // 80-90min
                0.005, // 90-100min
                0.006, // 100-110min
                0.008, // 110-120min
                0.01, // 120+min
                0.01, // 120+min
                0.01, // 120+min
                0.01 // 120+min
            };
        }
    }
}
