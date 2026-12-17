using BepInEx;
using BepInEx.Logging;
using DSPCore;
using MoreMegaStructure;
using DSP_Battle.src.Compat;
using HarmonyLib;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace DSP_Battle
{
    [BepInPlugin(GUID, "DSP_Battle", Configs.versionString)]
    [BepInDependency(DSPCorePlugin.PluginGuid)]
    [BepInDependency(CompatManager.UniverseGenTweak_GUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(CompatManager.GB_GUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("Gnimaerd.DSP.plugin.MoreMegaStructure")]
    public class DspBattlePlugin : BaseUnityPlugin
    {
        public const string GUID = "com.ckcz123.DSP_Battle";
        internal static BattleService Battle { get; private set; }

        public static System.Random randSeed = new System.Random();
        public static ManualLogSource logger;
        public static OptionEntry<int> starCannonRenderLevel;
        public static OptionEntry<bool> enableBattleBGM;
        public static OptionEntry<float> battleBGMVolume;
        public static OptionEntry<int> voidInvasionMaxFrequency;
        public static OptionEntry<bool> newYearFirework;
        public static OptionEntry<bool> fastStart;
        public static OptionEntry<bool> invasionActiveByDefault;

        public static bool isControlDown = false;
        public static bool isShiftDown = false;

        public static bool playerInvincible = false;

        public static GameObject mainLogo = null;
        public static GameObject escLogo = null;
        public static Texture2D logoTexture = null;
        public static Texture2D escLogoTexture = null;

        public void Awake()
        {
            logger = Logger;
            Configs.Init(Config);
            var mod = DspCore.Bind(this);
            mod.Localization.LoadResourceAssemblyByLanguage(
                "DSP_Battle.Resource.dll",
                "DSP_Battle.Resource.Locale.",
                defaultLanguage: "zh-CN");
            mod.SetDisplayName("TCFV.ModTitle");
            mod.BlockCompetitiveUpload();
            if (!Interop.TryGetService<BattleService>(out var battle, BattleService.ServiceId))
                throw new InvalidOperationException("MoreMegaStructure battle.v1 service is unavailable.");
            Battle = battle;
            CompatManager.Init();
            mod.MountAssetBundle("dspbattletex", BattleProtos.Assets, "assets/dspbattle/");
            BattleProtos.Register(mod);
            RelicFunctionPatcher.RegisterProliferators(mod);
            // 两个模组都完成读档后再应用加成，避免巨构重置会话时清除倍率。
            Lifecycle.OnAfterLoad(RelicFunctionPatcher.RefreshMegaStructures);
            Lifecycle.OnNewGame(RelicFunctionPatcher.RefreshMegaStructures);
            mod.RegisterSiloAmmoOverride("fortress", StarFortressSilo.SelectRocket);
            mod.KeyBind(GUID + ":event", "打开解译事件链", CompatManager.GB ? "Ctrl+BackQuote" : "BackQuote", () =>
            {
                if (!VFInput.inputing) UIEventSystem.OnEventButtonClick();
            });
            mod.KeyBind(GUID + ":skills", "TCFV.OpenSkills", "L", () =>
            {
                if (!VFInput.inputing) UISkillPointsWindow.Switch();
            });
            mod.Save(Export, Import, IntoOtherSave, CoreLoadOrder.Postload, new DspModSaveImport(Import)
            {
                BeforeGameImport = _ => Saves.ActivateLegacyProtoIds(GUID, "moddsv")
            });

            RegisterOptions(mod);
            NewGameOption.Register(mod);
            MP.Register(mod);
            CombatHooks.Register(new CombatHooks(GUID)
            {
                BeforeDamage = RelicFunctionPatcher.DamageObjectPrePatch,
                BeforeLocalDamage = RelicFunctionPatcher.DamageGroundObjectByLocalCasterPrePatch,
                BeforeRemoteDamage = RelicFunctionPatcher.DamageGroundObjectByRemoteCastPrePatch,
                BeforeZeroHp = EventSystem.ZeroHpInceptor,
                BeforeLoadAmmo = RelicFunctionPatcher.LoadAmmoPatch,
            });
            Harmony.CreateAndPatchAll(typeof(DspBattlePlugin));

            Harmony.CreateAndPatchAll(typeof(NewGameOption));
            Harmony.CreateAndPatchAll(typeof(Droplets));
            Harmony.CreateAndPatchAll(typeof(RendererSphere));
            Harmony.CreateAndPatchAll(typeof(UIRank));
            Harmony.CreateAndPatchAll(typeof(Rank));
            Harmony.CreateAndPatchAll(typeof(BattleBGMController));
            Harmony.CreateAndPatchAll(typeof(Relic));
            Harmony.CreateAndPatchAll(typeof(RelicFunctionPatcher));
            Harmony.CreateAndPatchAll(typeof(StarFortress));
            Harmony.CreateAndPatchAll(typeof(UIStarFortress));
            Harmony.CreateAndPatchAll(typeof(DropletFleetPatchers));
            Harmony.CreateAndPatchAll(typeof(EventSystem));
            Harmony.CreateAndPatchAll(typeof(AssaultController));
            Harmony.CreateAndPatchAll(typeof(UIAssaultAlert));
            Harmony.CreateAndPatchAll(typeof(UIEscMenuPatch));
            Harmony.CreateAndPatchAll(typeof(UIHiveNamePatcher));
            Harmony.CreateAndPatchAll(typeof(WormholeRenderer));
            Harmony.CreateAndPatchAll(typeof(UIEnemyBriefInfoPatcher));
            Harmony.CreateAndPatchAll(typeof(PlanetBombing));
            Harmony.CreateAndPatchAll(typeof(UIPlanetBombing));
            Harmony.CreateAndPatchAll(typeof(UIMechaEnergyPatcher));
            Harmony.CreateAndPatchAll(typeof(StarCannonAutoFire));
            Harmony.CreateAndPatchAll(typeof(UITechPatch));
            if (DFGEliteUnits.Enabled)
                Harmony.CreateAndPatchAll(typeof(DFGEliteUnits));

            EvolveData.levelExps[100] = int.MaxValue; // 防止出现除以0的错误
        }

        private static void RegisterOptions(ModContext mod)
        {
            var options = mod.OptionsSection("config");
            OptionUi Label(string key, int order) => new OptionUi(DisplayName: key)
            {
                Order = order,
                CanReset = true,
                Tooltip = key + ".Desc",
            };

            starCannonRenderLevel = options.BindIntRange("StarCannonRenderLevel", 2,
                "[0-3] Higher Level will provide more star cannon effect and particles but might decrease the UPS and FPS when star cannon is firing. 更高的设置会提供更多的恒星炮特效，但可能会在恒星炮开火时降低帧率，反之则可能提高开火时的帧率。",
                0, 3);
            enableBattleBGM = options.BindBool("EnableBattleBGM", true,
                "TCFV.Option.EnableBattleBGM.Desc", Label("TCFV.Option.EnableBattleBGM", 1));
            battleBGMVolume = options.BindFloatRange("BattleBGMVolume", 1f,
                "TCFV.Option.BattleBGMVolume.Desc", 0f, 2f,
                Label("TCFV.Option.BattleBGMVolume", 2), step: 0.05f);
            voidInvasionMaxFrequency = options.BindIntRange("voidInvasionMaxFrequency", 1,
                "TCFV.Option.VoidInvasionMaxFrequency.Desc",
                1, 3, Label("TCFV.Option.VoidInvasionMaxFrequency", 3));
            newYearFirework = options.BindBool("NewYearFirework", true,
                "TCFV.Option.NewYearFirework.Desc", Label("TCFV.Option.NewYearFirework", 4));
            fastStart = options.BindBool("FastStart", true,
                "TCFV.Option.FastStart.Desc", Label("TCFV.Option.FastStart", 5));
            invasionActiveByDefault = options.BindBool("InvasionActiveByDefault", false,
                "TCFV.Option.InvasionActiveByDefault.Desc", Label("TCFV.Option.InvasionActiveByDefault", 6));

            MoreMegaStructure.StarCannon.renderLevel = starCannonRenderLevel.Value;
            starCannonRenderLevel.Changed += value => MoreMegaStructure.StarCannon.renderLevel = value;
            Configs.enableBattleBGM = enableBattleBGM.Value;
            enableBattleBGM.Changed += BattleBGMController.SetEnabled;
            void SetVolume(float value) => BattleBGMController.volumeFactor = BattleBGMController.volumeBasic * value;
            SetVolume(battleBGMVolume.Value);
            battleBGMVolume.Changed += SetVolume;
        }

        private void OnDestroy() => CombatHooks.Remove(GUID);

        public void Start()
        {
            BattleBGMController.InitAudioSources();
        }

        public void Update()
        {
            if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl))
            {
                isControlDown = true;
                UIStarFortress.RefreshSetBtnText();
            }
            if (Input.GetKeyUp(KeyCode.LeftControl) || Input.GetKeyUp(KeyCode.RightControl))
            {
                isControlDown = false;
                UIStarFortress.RefreshSetBtnText();
            }
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
            {
                isShiftDown = true;
                UIStarFortress.RefreshSetBtnText();
            }
            if (Input.GetKeyUp(KeyCode.LeftShift) || Input.GetKeyUp(KeyCode.RightShift))
            {
                isShiftDown = false;
                UIStarFortress.RefreshSetBtnText();
            }
            if (Input.GetKeyDown(KeyCode.UpArrow) && UIDevConsole.consoleObj != null && UIDevConsole.consoleObj.activeSelf)
            {
                DevConsole.PrevCommand();
            }
            if (Input.GetKeyDown(KeyCode.DownArrow) && UIDevConsole.consoleObj != null && UIDevConsole.consoleObj.activeSelf)
            {
                DevConsole.NextCommand();
            }
            if(UIRelic.leftSlotsShowing && Input.mouseScrollDelta.y!= 0)
            {
                UIRelic.ChangePage(Input.mouseScrollDelta.y);
            }


            // dev
            if (!MP.IsClient && Configs.developerMode && isControlDown && Input.GetKeyDown(KeyCode.Z))
            {
                Relic.PrepareNewRelic();
                int planetId = 103;
                if (GameMain.localPlanet != null)
                    planetId = GameMain.localPlanet.id;
            }
            if (!MP.IsClient && Configs.developerMode && isControlDown && Input.GetKeyDown(KeyCode.B))
            {
                //PlanetBombing.purgeBombingTime = 0;
                //PlanetBombing.isPurgeBombing = !PlanetBombing.isPurgeBombing;
            }
            if (!MP.IsClient && Configs.developerMode && isControlDown && Input.GetKeyDown(KeyCode.F))
            {
                PlanetBombing.LaserSweepTest();
                //TestSkillCasts test = new TestSkillCasts();
                //test.SweepLaserMulti(ETestSkillType.SpaceLaserSweepMulti, GameMain.spaceSector, GameMain.spaceSector.skillSystem, GameMain.localPlanet?.factory, GameMain.localStar, GameMain.mainPlayer);
            }
            if (!MP.IsClient && Configs.developerMode && isControlDown && Input.GetKeyDown(KeyCode.G))
            {
                TestSkillCasts test = new TestSkillCasts();
                test.SweepLaser(ETestSkillType.SpaceLaserSweep, GameMain.spaceSector, GameMain.spaceSector.skillSystem, GameMain.localPlanet?.factory, GameMain.localStar, GameMain.mainPlayer);
            }
            if (!MP.IsClient && Configs.developerMode && isControlDown && Input.GetKeyDown(KeyCode.K))
            {
                GameMain.mainPlayer.Kill();
            }
            if (!MP.IsClient && Configs.developerMode && isControlDown && Input.GetKeyDown(KeyCode.H))
            {
                for (int i = 0; i < AssaultController.assaultHives.Count; i++)
                {
                    AssaultController.assaultHives[i].time -= 3600;
                    AssaultController.assaultHives[i].timeTillAssault -= 3600;
                }
            }
            if (!MP.IsClient && Configs.developerMode && isShiftDown && Input.GetKeyDown(KeyCode.H))
            {
                for (int i = 0; i < AssaultController.assaultHives.Count; i++)
                {
                    AssaultController.assaultHives[i].time -= 3600 * 5;
                    AssaultController.assaultHives[i].timeTillAssault -= 3600 * 5;
                }
            }
            if (!MP.IsClient && Configs.developerMode && isControlDown && Input.GetKeyDown(KeyCode.J))
            {
                AssaultController.InitNewAssault(-1);
            }
            if (!MP.IsClient && Configs.developerMode && isShiftDown && Input.GetKeyDown(KeyCode.J))
            {
                for (int i = 0; i < AssaultController.assaultHives.Count; i++)
                {
                    AssaultController.assaultHives[i].state = EAssaultHiveState.Remove;
                }
            }

            if (!MP.IsClient && playerInvincible && GameMain.mainPlayer != null)
                GameMain.mainPlayer.invincibleTicks = 60;


            UIRelic.SelectionWindowAnimationUpdate();
            UIRelic.CheckRelicSlotsWindowShowByMouse();
            UIRelic.SlotWindowAnimationUpdate();
            UIEventSystem.OnUpdate();
            BattleBGMController.BGMLogicUpdate();
            UISkillPointsWindow.Update();
            DevConsole.Update();
            UIPlanetBombing.OnUpdate();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(UIMainMenu), "_OnOpen")]
        public static void UIMainMenu_OnOpen()
        {
            UpdateLogo();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(UIMainMenu), "_OnUpdate")]
        public static void UIMainMenu_OnUpdate()
        {
            UpdateLogo();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(UIEscMenu), "_OnOpen")]
        public static void UIEscMenu_OnOpen()
        {
            UpdateLogo();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(UIEscMenu), "_OnUpdate")]
        public static void UIEscMenu_OnUpdate()
        {
            UpdateLogo();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameOption), "Apply")]
        public static void UpdateGameOption_Apply()
        {
            UpdateLogo();
        }

        /// <summary>
        /// 用于拦截Esc键按下时优先关闭已打开的窗口（如果有），而非打开esc菜单
        /// </summary>
        /// <returns></returns>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(GameMain), "LateUpdate")]
        public static bool EscLogicBlocker()
        {
            UIDevConsole.EscLogic();
            UIEventSystem.EscLogic();
            UISkillPointsWindow.EscLogic();
            return true;
        }

        public static void UpdateLogo()
        {
            if(mainLogo == null)
                mainLogo = GameObject.Find("UI Root/Overlay Canvas/Main Menu/dsp-logo");
            if(escLogo == null)
                escLogo = GameObject.Find("UI Root/Overlay Canvas/In Game/Esc Menu/logo");

            
            if (logoTexture == null || escLogoTexture == null)
            {
                var iconstr = DSPGame.globalOption.languageLCID == 2052
                ? "Assets/DSPBattle/logo-cn"
                : "Assets/DSPBattle/logo-en";
                var escIconstr = DSPGame.globalOption.languageLCID == 2052
                    ? "Assets/DSPBattle/logo-cn-c"
                    : "Assets/DSPBattle/logo-en";
                if (CompatManager.GB)
                {
                    iconstr = DSPGame.globalOption.languageLCID == 2052
                    ? "Assets/DSPBattle/logogb-cn"
                    : "Assets/DSPBattle/logogb-en";
                    escIconstr = iconstr;
                    mainLogo.GetComponent<RectTransform>().sizeDelta = new Vector2(600, 250);
                    escLogo.GetComponent<RectTransform>().sizeDelta = new Vector2(600, 250);
                }
                logoTexture = Resources.Load<Sprite>(iconstr).texture;
                escLogoTexture = Resources.Load<Sprite>(escIconstr).texture;
            }
            if(mainLogo.GetComponent<RawImage>().texture != logoTexture)
                mainLogo.GetComponent<RawImage>().texture = logoTexture;
            if(escLogo.GetComponent<RawImage>().texture != escLogoTexture)
                escLogo.GetComponent<RawImage>().texture = escLogoTexture;
        }

        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        [HarmonyPatch(typeof(ThreadManager), "ProcessFrame")]
        public static void SyncFrame(long frameCounter) => MP.Tick(frameCounter);

        public void Export(BinaryWriter w)
        {
            Configs.Export(w);
            Droplets.Export(w);
            Rank.Export(w);
            Relic.Export(w);
            EventSystem.Exprot(w);
            StarFortress.Export(w);
            SkillPoints.Export(w);
            AssaultController.Export(w);

            DevConsole.Export(w);

            PlanetBombing.Export(w);
            StarCannonAutoFire.Export(w);
            PlanetBombing.ExportTail(w);
        }

        public void Import(BinaryReader r)
        {
            if (MP.IsClient)
            {
                IntoOtherSave();
                return;
            }
            MP.Reset();
            Configs.Import(r);
            Droplets.Import(r);
            Rank.Import(r);
            Relic.Import(r);
            EventSystem.Import(r);
            StarFortress.Import(r);
            SkillPoints.Import(r);
            AssaultController.Import(r);

            DevConsole.Import(r);

            PlanetBombing.Import(r);
            StarCannonAutoFire.Import(r);
            PlanetBombing.ImportTail(r);
            FinishLoad();
        }

        public void IntoOtherSave()
        {
            MP.Reset();
            Configs.IntoOtherSave();
            Droplets.IntoOtherSave();
            Rank.IntoOtherSave();
            Relic.IntoOtherSave();
            EventSystem.IntoOtherSave();
            StarFortress.IntoOtherSave();

            DevConsole.IntoOtherSave();
            SkillPoints.IntoOtherSave();
            AssaultController.IntoOtherSave();

            PlanetBombing.IntoOtherSave();
            StarCannonAutoFire.IntoOtherSave();
            FinishLoad();
        }

        private static void FinishLoad()
        {
            if (!MP.IsClient) Bonuses.Adopt();

            BattleProtos.UnlockTutorials();
            BattleBGMController.InitWhenLoad();
            RendererSphere.EnsureInit();
        }


    }
}

