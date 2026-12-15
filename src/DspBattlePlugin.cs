using BepInEx;
using BepInEx.Configuration;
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
    [BepInDependency("Gnimaerd.DSP.plugin.MoreMegaStructure")]
    public class DspBattlePlugin : BaseUnityPlugin
    {
        public const string GUID = "com.ckcz123.DSP_Battle";
        internal static BattleService Battle { get; private set; }

        public static System.Random randSeed = new System.Random();
        public static ManualLogSource logger;
        private static ConfigFile config;
        public static ConfigEntry<bool> enableBattleBGM;
        public static ConfigEntry<float> battleBGMVolume;
        public static ConfigEntry<int> voidInvasionMaxFrequency;
        public static ConfigEntry<bool> newYearFirework;
        public static ConfigEntry<bool> fastStart;
        public static ConfigEntry<bool> invasionActiveByDefault;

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
            config = Config;
            Configs.Init(Config);
            var mod = DspCore.Bind(this);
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
            MegaStructures.RegisterSiloAmmoOverride(GUID + ":fortress", StarFortressSilo.SelectRocket);
            mod.KeyBind(GUID + ":event", "打开解译事件链", "BackQuote", () =>
            {
                if (!VFInput.inputing) UIEventSystem.OnEventButtonClick();
            });
            mod.Text("TCFV.OpenSkills", "打开授权面板", "Open authorization panel");
            mod.KeyBind(GUID + ":skills", "TCFV.OpenSkills", "L", () =>
            {
                if (!VFInput.inputing) UISkillPointsWindow.Switch();
            });
            Saves.Register(GUID, Export, Import, IntoOtherSave, legacyDspModSaveImport: new DspModSaveImport(Import)
            {
                BeforeGameImport = _ => Saves.ActivateLegacyProtoIds(GUID, "moddsv")
            });

            enableBattleBGM = Config.Bind<bool>("config", "EnableBattleBGM", true, "Set to false to disable the BGM switching when Icarus is in combat. 设置为false来关闭战斗时的BGM切换。");
            battleBGMVolume = Config.Bind<float>("config", "BattleBGMVolume", 1.0f, "( 0.0 - 2.0 )Control the Battle BGM's volume, will not affect the vanilla game BGM.  控制战斗音乐的音量大小，不会影响游戏默认BGM的音量。最小为0，最大为2.");
            voidInvasionMaxFrequency = Config.Bind<int>("config", "voidInvasionMaxFrequency", 1, "(1,2 or 3) Setting to 2 will ignore the dark fog difficulty, and the minimum interval for void invasion at the end of the game is 10 minutes (as before v3.2.4). Setting to 3 will make it to 5min.    将此项设置为2会无视黑雾难度系数，让游戏末期的进攻间隔最小为10min（如同v3.2.4之前的版本），设置为3则会将最小间隔设置为5min.");
            newYearFirework = config.Bind<bool>("config", "NewYearFirework", true, "");
            fastStart = config.Bind<bool>("config", "FastStart", true, "Whether fast start option is enabled by default. 快速开局选项是否默认启用。");
            invasionActiveByDefault = config.Bind<bool>("config", "InvasionActiveByDefault", false, "Whether void invasion option is enabled by default. 虚空入侵选项是否默认启用。");

            MP.Register(mod);
            Configs.enableBattleBGM = enableBattleBGM.Value;
            BattleBGMController.volumeFactor = BattleBGMController.volumeBasic * (float)Maths.Clamp(battleBGMVolume.Value, 0.0f, 2.0f);
            Harmony.CreateAndPatchAll(typeof(DspBattlePlugin));

            Harmony.CreateAndPatchAll(typeof(BattleProtos));
            Harmony.CreateAndPatchAll(typeof(NewGameOption));
            Harmony.CreateAndPatchAll(typeof(UIDialogPatch));
            Harmony.CreateAndPatchAll(typeof(Droplets));
            Harmony.CreateAndPatchAll(typeof(RendererSphere));
            Harmony.CreateAndPatchAll(typeof(PlanetEngine));
            Harmony.CreateAndPatchAll(typeof(UIRank));
            Harmony.CreateAndPatchAll(typeof(Rank));
            Harmony.CreateAndPatchAll(typeof(BattleBGMController));
            Harmony.CreateAndPatchAll(typeof(Relic));
            Harmony.CreateAndPatchAll(typeof(RelicFunctionPatcher));
            Harmony.CreateAndPatchAll(typeof(StarFortress));
            Harmony.CreateAndPatchAll(typeof(UIStarFortress));
            Harmony.CreateAndPatchAll(typeof(StationOrderFixPatch));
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

        [HarmonyPostfix]
        [HarmonyPatch(typeof(UIAbnormalityTip), "_OnInit")]
        public static void UIAbnormalityTip_OnInit(ref UIAbnormalityTip __instance, ref bool ___isWarned, ref bool ___willClose, ref float ___closeDelayTime)
        {
            ___isWarned = true;
            ___willClose = true;
            __instance.mainTweener.Play1To0Continuing();
            ___closeDelayTime = 3f;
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
            MP.Reset(false);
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
            Bonuses.Adopt();

            BattleProtos.UnlockTutorials();
            BattleBGMController.InitWhenLoad();

            if (BattleProtos.DropletId > 0) BattleProtos.ConfigureDroplet();

            if (GameMain.galaxy != null && RendererSphere.dropletSpheres.Count != GameMain.galaxy.starCount) RendererSphere.InitAll();
        }

        public void IntoOtherSave()
        {
            MP.Reset(MP.IsClient);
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
            if (!MP.IsClient) Bonuses.Adopt();

            BattleProtos.UnlockTutorials();
            BattleBGMController.InitWhenLoad();

            if (BattleProtos.DropletId > 0) BattleProtos.ConfigureDroplet();

            if (GameMain.galaxy != null && RendererSphere.dropletSpheres.Count != GameMain.galaxy.starCount) RendererSphere.InitAll();
        }


    }
}

