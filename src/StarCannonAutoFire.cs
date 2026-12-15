using HarmonyLib;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace DSP_Battle
{
    public class StarCannonAutoFire
    {
        public static Sprite checkboxOnSprite;
        public static Sprite checkboxOffSprite;
        public static GameObject autoFireObj = null;
        public static Image autoFireCheckboxImg;

        public static bool autoFireEnabled = false;

        public static void InitUIWhenLoad()
        {
            if (autoFireObj != null)
                return;

            GameObject parentTopBar = GameObject.Find("UI Root/Overlay Canvas/In Game/Windows/Dyson Sphere Editor/screen/star-cannon-state-text");
            if (parentTopBar == null)
            {
                Utils.Log("Fail to find parent UI.");
                return;
            }
            GameObject oriCheckbox = GameObject.Find("UI Root/Overlay Canvas/In Game/Windows/Dyson Sphere Editor/Dyson Editor Control Panel/hierarchy/swarm/display-group/display-toggle-2/checkbox-editor");

            autoFireObj = GameObject.Instantiate(oriCheckbox, parentTopBar.transform);
            autoFireObj.transform.localScale = Vector3.one;
            autoFireObj.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
            autoFireObj.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.5f);
            autoFireObj.GetComponent<RectTransform>().anchoredPosition3D = new Vector3(-70, -30, 0);
            autoFireCheckboxImg = autoFireObj.GetComponent<Image>();

            checkboxOnSprite = Resources.Load<Sprite>("ui/textures/sprites/icons/checkbox-on");
            checkboxOffSprite = Resources.Load<Sprite>("ui/textures/sprites/icons/checkbox-off");

            GameObject autoFireTextObj = autoFireObj.transform.Find("in-editor-text").gameObject;
            autoFireTextObj.GetComponent<RectTransform>().anchoredPosition3D = new Vector3(20, 0, 0);
            autoFireTextObj.GetComponent<Text>().color = new Color(1, 1, 1, 0.811f);
            autoFireTextObj.GetComponent<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
            autoFireTextObj.GetComponent<Localizer>().stringKey = "恒星炮自动开火";
            autoFireObj.GetComponent<UIButton>().tips.tipTitle = "恒星炮自动开火";
            autoFireObj.GetComponent<UIButton>().tips.tipText = "恒星炮自动开火说明";
            autoFireObj.GetComponent<UIButton>().tips.corner = 3;
            autoFireObj.GetComponent<UIButton>().tips.width = 266;


            autoFireObj.GetComponent<Button>().onClick.RemoveAllListeners();
            autoFireObj.GetComponent<Button>().onClick.AddListener(() => { OnAutoFireCheckboxClick(); });
            autoFireObj.SetActive(false);
            autoFireObj.SetActive(true);
        }

        public static void OnAutoFireCheckboxClick()
        {
            if (MP.IsClient)
            {
                MP.Request("autoFire", w => w.Write(!autoFireEnabled));
                return;
            }
            autoFireEnabled = !autoFireEnabled;
            MP.Publish();
            RefreshUI();
        }


        [HarmonyPostfix]
        [HarmonyPatch(typeof(UIDysonEditor), "_OnOpen")]
        public static void RefreshUI()
        {
            if(autoFireObj == null)
            {
                return;
            }

            if (autoFireEnabled)
                autoFireCheckboxImg.sprite = checkboxOnSprite;
            else
                autoFireCheckboxImg.sprite = checkboxOffSprite;

            if (AssaultController.voidInvasionEnabled)
                autoFireObj.SetActive(true);
            else
                autoFireObj.SetActive(false);
        }

        public static void CheckAutoFire()
        {
            if (MP.IsClient) return;
            if (!autoFireEnabled || AssaultController.assaultHives.Count == 0) return;
            int target = AssaultController.assaultHives[0].starIndex;
            var star = GameMain.galaxy.StarById(target + 1);
            if (star == null || star.displayName.TrimEnd().EndsWith("#N", StringComparison.OrdinalIgnoreCase)) return;
            DspBattlePlugin.Battle.TryFire(target);
        }

        public static void Export(BinaryWriter w)
        {
            w.Write(autoFireEnabled ? 1 : 0);
        }

        public static void Import(BinaryReader r)
        {
            InitUIWhenLoad();
            if(Configs.versionWhenImporting <30251114)
            {
                IntoOtherSave();
            }
            else
            {
                autoFireEnabled = r.ReadInt32() > 0;
            }
            RefreshUI();
        }


        public static void IntoOtherSave()
        {
            InitUIWhenLoad();
            autoFireEnabled = false;
            RefreshUI();
        }
    }
}
