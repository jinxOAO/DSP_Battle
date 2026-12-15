using System;
using HarmonyLib;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Random = System.Random;

namespace DSP_Battle
{
    public static class Utils
    {
        private static readonly Func<object, object> Clone = AccessTools.MethodDelegate<Func<object, object>>(
            AccessTools.Method(typeof(object), "MemberwiseClone"));

        internal static T ShallowCopy<T>(T source) where T : class => (T)Clone(source);

        static int seed = Environment.TickCount;

        static readonly ThreadLocal<Random> randSeed =
            new ThreadLocal<Random>(() => new Random(Interlocked.Increment(ref seed)));

        static Random rd = new Random();

        public static int Rand()
        {
            return randSeed.Value.Next();
        }


        public static VectorLF3 RandPosDelta()
        {
            return new VectorLF3(randSeed.Value.NextDouble() - 0.5, randSeed.Value.NextDouble() - 0.5, randSeed.Value.NextDouble() - 0.5);
        }

        /// <summary>
        /// Do not use this in update.
        /// </summary>
        /// <param name="Seed"></param>
        /// <returns></returns>
        public static VectorLF3 RandPosDelta(int Seed)
        {
            System.Random rand = new System.Random(Seed);
            Seed = RandNext();
            return new VectorLF3(rand.NextDouble() - 0.5, rand.NextDouble() - 0.5, rand.NextDouble() - 0.5);
        }

        public static int RandInt(int min, int max)
        {
            return randSeed.Value.Next(min, max);
        }

        
        public static int RandNext()
        {
            return randSeed.Value.Next();
        }

        public static double RandDouble()
        {
            return randSeed.Value.NextDouble();
        }


        public static double RandDoubleBySeedDelta(int delta)
        {
            return RandDouble();
        }

        public static int RandIntBySeedDelta(int min, int max, int delta)
        {
            return RandInt(min, max);
        }

        public static void Check(int num = 0, string str = "check ")
        {
            DspBattlePlugin.logger.LogInfo(str + num.ToString());
        }

        public static void Log(string str, int perFrame = 1, int isWarning = 0)
        {
            if (GameMain.instance.timei % perFrame == 0)
            {
                if (isWarning > 0)
                {
                    DspBattlePlugin.logger.LogWarning(str);
                }
                else
                {
                    DspBattlePlugin.logger.LogInfo(str);
                }
            }
        }

        public static string KMGFormat(long num)
        {
            if (num >= 1000000000000000)
            {
                return (num * 1.0 / 1000000000000000).ToString("G3") + " P";
            }
            else if (num >= 1000000000000)
            {
                return (num * 1.0 / 1000000000000).ToString("G3") + " T";
            }
            else if (num >= 1000000000)
            {
                return (num * 1.0 / 1000000000).ToString("G3") + " G";
            }
            else if (num >= 1000000)
            {
                return (num * 1.0 / 1000000).ToString("G3") + " M";
            }
            else if (num >= 1000)
            {
                return (num * 1.0 / 1000).ToString("G3") + " k";
            }
            else
            {
                return num.ToString();
            }
        }

        internal static readonly AccessTools.FieldRef<UIButton, float> EnterTime = AccessTools.FieldRefAccess<UIButton, float>("enterTime");
        internal static readonly AccessTools.FieldRef<UIButton, MonoBehaviour> Tip = AccessTools.FieldRefAccess<UIButton, MonoBehaviour>("tip");
        private delegate UIItemupNode CreateNode(UIItemup tips, int itemId, out bool reused);
        private static readonly CreateNode CreateItemNode = AccessTools.MethodDelegate<CreateNode>(AccessTools.Method(typeof(UIItemup), "CreateNode"));
        private static readonly AccessTools.FieldRef<UIItemup, List<UIItemupNode>> ItemNodes =
            AccessTools.FieldRefAccess<UIItemup, List<UIItemupNode>>("itemups");

        public static void UIItemUp(int itemId, int upCount, float forceWidth = 300, int forceItemCount = -1)
        {
            if (GameMain.mainPlayer == null)
            {
                return;
            }
            if (UIRoot.instance == null)
            {
                return;
            }
            if (upCount <= 0)
            {
                return;
            }
            UIItemup itemupTips = UIRoot.instance.uiGame.itemupTips;
            int itemCount = GameMain.mainPlayer.package.GetItemCount(itemId);
            if (forceItemCount >= 0) itemCount = forceItemCount;
            var uiitemupNode = CreateItemNode(itemupTips, itemId, out bool reused);
            uiitemupNode.SetData(itemId, upCount, itemCount - upCount, itemCount);
            uiitemupNode.sizeTween.to = new Vector2(forceWidth, uiitemupNode.sizeTween.to.y);
            if (!reused)
            {
                ItemNodes(itemupTips).Insert(0, uiitemupNode);
                UIRoot.instance.uiGame.itemupTips.transform.SetAsLastSibling();
            }
            if (!itemupTips.active)
            {
                itemupTips._Open();
            }
        }

        public static int UIActualHeight
        {
            get
            {
                return DSPGame.globalOption.uiLayoutHeight > 0?DSPGame.globalOption.uiLayoutHeight: UICanvasScalerHandler.GetSuggestUILayoutHeight(DSPGame.globalOption.resolution.height);
            }
        }
    }
}
