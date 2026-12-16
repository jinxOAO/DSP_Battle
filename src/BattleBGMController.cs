using DSPCore;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;


namespace DSP_Battle
{
    public class BattleBGMController
    {

        public static int musicState = 0;
        // 1战前, 每次播放完更换一个新的战前bgm继续播放； 2交战，从头播放，反复播放循环节。3接近结束（任意一方80%消灭），从头播放，反复播放循环节。 4之前阶段的音乐不再循环，要将其播放到结尾，之后变为0，切换回游戏原本bgm。
        public static int musicCnt = 0;
        public static bool isOverriding => Bgm.IsOverriding;
        public static int currentGroup = -1;
        public static int currentMusic = -1;
        public static int nextMusic = -1;
        public static string[] index2NameMap = new string[] { "pre_1", "loop_1", "fin_1", "pre_2", "loop_2", "pre_3", "loop_3", "fin_3", "pre_4", "loop_4", "fin_4", "pre_5", "loop_5", "fin_5", "pre_6", "loop_6", "fin_6",
        "Track7", "Track9", "Track10", "Track39", "TrackA1", "TrackE1", "TrackU1", "TrackU2"};
        public static Dictionary<string, int> name2IndexMap = new Dictionary<string, int>();
        public static List<int> finMusics = new List<int> { 2, 7, 10, 13, 16 };
        private static readonly AudioBank Bgm = ModResources.AudioBank(DspBattlePlugin.GUID, "DSP_Battle.battlebgm", index2NameMap);
        public static List<float> musicBPM = new List<float> { 100, 176, 180, 180, 180, 200, 200 };
        public static int beforeBattleBgmBeginNum = 17;
        public static bool nextPlayFinishMusic = false;

        public static int takeDamageCountdown = 0;
        public static float volumeBasic = 0.4f;
        public static float volumeFactor
        {
            get => Bgm.VolumeScale;
            set => Bgm.VolumeScale = value;
        }

        static BattleBGMController()
        {
            Bgm.VolumeScale = volumeBasic;
            Lifecycle.OnDestroyed(Bgm.Unload);
        }

        internal static void SetEnabled(bool enabled)
        {
            if (!enabled) Bgm.Unload();
            InitWhenLoad();
            Configs.enableBattleBGM = enabled;
            if (enabled) InitAudioSources();
        }

        public static void InitAudioSources()
        {
            if (!Configs.enableBattleBGM || Bgm.IsLoaded) return;
            if (!Bgm.Load())
            {
                Configs.enableBattleBGM = false;
                return;
            }
            musicCnt = Bgm.Count;
            name2IndexMap.Clear();
            for (int i = 0; i < index2NameMap.Length; i++)
            {
                name2IndexMap[index2NameMap[i]] = i;
                if (index2NameMap[i] == "fin_1")
                    name2IndexMap["fin_2"] = i;
            }
        }

        public static void InitWhenLoad()
        {
            Bgm.Reset();

            currentGroup = -1;
            currentMusic = -1;
            nextMusic = -1;
            nextPlayFinishMusic = false;
            takeDamageCountdown = 0;
        }

        public static void BGMLogicUpdate()
        {
            if (!Configs.enableBattleBGM || !Bgm.IsLoaded) return;
            if (!Bgm.IsOverriding && currentMusic >= 0) currentMusic = nextMusic = -1;

            // 选曲依据由 AssaultController.CalcCombatState 更新。
            if (Configs.combatState <= 1 || Configs.combatState != 3 && nextPlayFinishMusic) // 战斗结束后播放
            {
                if (nextPlayFinishMusic)
                {
                    if (currentGroup < 0 || currentMusic < 0)
                    {
                        nextPlayFinishMusic = false;
                        currentMusic = -1;
                        nextMusic = -1;
                        Bgm.RestoreVanilla();
                    }
                    else if (atBarEnd(Bgm.CurrentTime, musicBPM[currentGroup]) && name2IndexMap.ContainsKey("fin_" + currentGroup.ToString())) // 尽可能在小节末尾衔接结束的bgm
                    {
                        nextPlayFinishMusic = false;
                        nextMusic = name2IndexMap["fin_" + currentGroup.ToString()];
                    }
                }
                else if (currentMusic >= 0 && Bgm.CurrentTime >= Bgm.CurrentLength - 0.05f) // 战斗结束的音乐播放完毕，初始化
                {
                    currentMusic = -1;
                    nextMusic = -1;
                    currentGroup = Utils.RandInt(1, 7);
                    Bgm.RestoreVanilla();
                }
            }
            else if (Configs.combatState == 2) // 虫洞生成时播放，改成了有入侵警告时播放
            {
                if (!Bgm.IsOverriding) //如果之前是游戏本身的bgm，则开始战斗bgm时随机一个group
                {
                    currentGroup = Utils.RandInt(1, 7);
                }
                if (currentMusic < 0) //如果没在播放bgm
                {
                    nextMusic = Utils.RandInt(beforeBattleBgmBeginNum, musicCnt);
                }
                else if (Bgm.CurrentTime >= Bgm.CurrentLength - 0.05f) // 如果在播放，且播放完了，换随机的下一首
                {
                    nextMusic = Utils.RandInt(beforeBattleBgmBeginNum, musicCnt);
                    if (nextMusic == currentMusic)
                    {
                        nextMusic = currentMusic + 1 < musicCnt ? currentMusic + 1 : currentMusic - 1;
                    }
                }
            }
            else if (Configs.combatState == 3) // 在战斗中
            {
                if (currentGroup < 0)
                {
                    System.Random rand = new System.Random();
                    currentGroup = rand.Next(1, 7);
                }
                if (currentMusic >= beforeBattleBgmBeginNum || currentMusic < 0) // 当前播放的是虫洞刷新的bgm，或者是没播放。则下一个播放战斗中的循环节之前的音频
                {
                    nextMusic = name2IndexMap["pre_" + currentGroup.ToString()];
                }
                else if (finMusics.Contains(currentMusic) && atBarEnd(Bgm.CurrentTime, musicBPM[currentGroup]))
                {
                    nextMusic = name2IndexMap["loop_" + currentGroup.ToString()];
                }
                else if (index2NameMap[currentMusic][0] == 'p' && Bgm.CurrentTime >= Bgm.CurrentLength - 0.05f) // 已处在播放战斗中的音频中， 如果循环节之前的音频播放完毕，则跳转到循环节
                {
                    nextMusic = name2IndexMap["loop_" + currentGroup.ToString()];
                }
            }

            //启动或更新bgm
            if (currentMusic != nextMusic)
                PlayNext();

            //bgm淡入淡出逻辑
            Bgm.Update();

            if (takeDamageCountdown > 0)
                Interlocked.Add(ref takeDamageCountdown, -1);
        }

        public static void PlayerTakeDamage()
        {
            Interlocked.Exchange(ref takeDamageCountdown, 45 * 60);
        }


        [HarmonyPostfix]
        [HarmonyPatch(typeof(SkillSystem), "DeterminePlanetATFieldRaytestInStar", new Type[] { typeof(int),typeof(ERayTestSkillType), typeof(int), typeof(VectorLF3), typeof(VectorLF3),typeof(int) }, new ArgumentType[] { ArgumentType.Normal, ArgumentType.Normal,ArgumentType.Normal, ArgumentType.Ref,ArgumentType.Ref, ArgumentType.Normal})]
        [HarmonyPatch(typeof(SkillSystem), "DeterminePlanetATFieldRaytestInStar", new Type[] { typeof(int), typeof(ERayTestSkillType), typeof(int), typeof(VectorLF3), typeof(Vector3), typeof(int) }, new ArgumentType[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Ref, ArgumentType.Ref, ArgumentType.Normal })]
        public static void VerifyPlayerPlanetWillTakeDamage(int __result)
        {
            if (GameMain.data.localPlanet != null)
            {
                if (__result == GameMain.data.localPlanet.id)
                    Interlocked.Exchange(ref takeDamageCountdown, 45 * 60);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayerAction_Combat), "ShootTarget")]
        public static void PlayerDoDamage()
        {
            Interlocked.Add(ref takeDamageCountdown, 4 * 60);
            if (takeDamageCountdown > 30 * 60)
                Interlocked.Exchange(ref takeDamageCountdown, 45 * 60);
        }
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayerAction_Combat), "Shoot_Missile")]
        public static void ShootMissileCompensation()
        {
            if (takeDamageCountdown < 30 * 60)
                Interlocked.Add(ref takeDamageCountdown, -30);
        }
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayerAction_Combat), "Shoot_Cannon_Local")]
        public static void ShootCannonLocalCompensation()
        {
            if (takeDamageCountdown < 30 * 60)
                Interlocked.Add(ref takeDamageCountdown, -30);
        }
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayerAction_Combat), "Shoot_Cannon_Space")]
        public static void ShootCannonSpaceCompensation()
        {
            if (takeDamageCountdown < 30 * 60)
                Interlocked.Add(ref takeDamageCountdown, -30);
        }

        public static void PlayNext(float fade = 0f)
        {
            if (nextMusic < 0 || nextMusic >= musicCnt) return;
            bool loop = index2NameMap[nextMusic][0] == 'l';
            float startTime = nextMusic >= beforeBattleBgmBeginNum ? 0.3f : 0f;
            if (Bgm.Play(nextMusic, fade, loop, startTime))
                currentMusic = nextMusic;
        }

        public static void SetWaveFinished()
        {
            if (currentMusic >= 0 && currentMusic < musicCnt)
            {
                Bgm.SetLoop(false);
            }
            nextPlayFinishMusic = true;
        }

        public static bool atBarEnd(float time, float bpm)
        {
            float barLength = 60f / bpm * 4;
            float dif = time / barLength - (int)(time / barLength);
            return (dif <= 0.02f || dif >= barLength - 0.03f);
        }

    }
}
