using HarmonyLib;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DSP_Battle
{
    // 水滴独占的轨迹池和绘制缓冲区，按恒星延迟创建。
    public class RendererSphere
    {
        public static List<RendererSphere> dropletSpheres = new List<RendererSphere>();

        public readonly int starIndex;
        public int randSeed;
        public SailBullet[] bulletPool;
        public int bulletCapacity;
        public int bulletCursor = 1;
        public int[] bulletRecycle;
        public int bulletRecycleCursor;
        public Material bulletMaterial;
        public readonly object bullet_pool_lock = new object();

        private ComputeBuffer bulletBuffer;

        public RendererSphere(int starIndex)
        {
            this.starIndex = starIndex;
            randSeed = GameMain.galaxy != null && starIndex >= 0 && starIndex < GameMain.galaxy.starCount
                ? GameMain.galaxy.stars[starIndex].seed
                : 0;
            bulletCapacity = 128;
            bulletPool = new SailBullet[bulletCapacity];
            bulletRecycle = new int[bulletCapacity];
            bulletCursor = 1;
            bulletRecycleCursor = 0;
            if (global::Configs.builtin.sailBulletMaterial != null)
            {
                bulletMaterial = UnityEngine.Object.Instantiate(global::Configs.builtin.sailBulletMaterial);
                bulletMaterial.SetColor("_Color0", new Color(0, 1, 1, 1));
            }
        }

        public static void InitAll()
        {
            DestroyAll();
            int starCount = GameMain.galaxy != null ? GameMain.galaxy.starCount : 0;
            List<RendererSphere> spheres = new List<RendererSphere>(starCount);
            for (int i = 0; i < starCount; i++)
            {
                spheres.Add(null);
            }
            dropletSpheres = spheres;
        }

        public static void EnsureInit()
        {
            if (GameMain.galaxy == null) return;
            if (dropletSpheres == null || dropletSpheres.Count != GameMain.galaxy.starCount)
                InitAll();
        }

        public static RendererSphere GetSphere(int starIndex)
        {
            if (starIndex < 0 || GameMain.galaxy == null || starIndex >= GameMain.galaxy.starCount)
                return null;
            EnsureInit();
            if (starIndex >= dropletSpheres.Count)
                return null;
            return dropletSpheres[starIndex] ??= new RendererSphere(starIndex);
        }

        public static void DestroyAll()
        {
            if (dropletSpheres != null)
            {
                for (int i = 0; i < dropletSpheres.Count; i++)
                {
                    dropletSpheres[i]?.Destroy();
                }
                dropletSpheres.Clear();
            }
            dropletSpheres = new List<RendererSphere>();
        }

        public void Destroy()
        {
            lock (bullet_pool_lock)
            {
                if (bulletBuffer != null)
                {
                    bulletBuffer.Release();
                    bulletBuffer = null;
                }
                if (bulletMaterial != null)
                {
                    UnityEngine.Object.Destroy(bulletMaterial);
                    bulletMaterial = null;
                }
                bulletPool = new SailBullet[0];
                bulletRecycle = new int[0];
                bulletCapacity = 0;
                bulletCursor = 1;
                bulletRecycleCursor = 0;
            }
        }

        private void SetBulletCapacity(int newBulletCapacity)
        {
            if (newBulletCapacity < 128) newBulletCapacity = 128;
            SailBullet[] oldPool = bulletPool;
            int[] oldRecycle = bulletRecycle;
            int oldCapacity = bulletCapacity;
            bulletPool = new SailBullet[newBulletCapacity];
            bulletRecycle = new int[newBulletCapacity];
            if (oldPool != null)
                Array.Copy(oldPool, bulletPool, Math.Min(oldCapacity, newBulletCapacity));
            if (oldRecycle != null)
                Array.Copy(oldRecycle, bulletRecycle, Math.Min(bulletRecycleCursor, newBulletCapacity));
            bulletCapacity = newBulletCapacity;
        }

        public int AddBullet(SailBullet bullet, int orbitId = 0)
        {
            lock (bullet_pool_lock)
            {
                int num;
                if (bulletRecycleCursor > 0)
                {
                    num = bulletRecycle[--bulletRecycleCursor];
                }
                else
                {
                    num = bulletCursor++;
                    if (num >= bulletCapacity)
                        SetBulletCapacity(bulletCapacity * 2);
                }
                float num2 = bullet.maxt * 0.15f;
                if (num2 > 1f)
                {
                    num2 = Mathf.Log(num2) + 1f;
                    num2 = Mathf.Log(num2) + 1f;
                }
                bullet.uEnd += RandomTable.SphericNormal(ref randSeed, num2 * 150f);
                bullet.uEndVel += (Vector3)RandomTable.SphericNormal(ref randSeed, (double)num2 * 0.48);
                bulletPool[num] = bullet;
                bulletPool[num].id = num;
                bulletPool[num].state = orbitId;
                return num;
            }
        }

        private void RemoveBulletLocked(int id)
        {
            if (id <= 0 || id >= bulletCapacity) return;
            if (bulletPool[id].id != 0)
            {
                bulletPool[id].SetEmpty();
                bulletRecycle[bulletRecycleCursor++] = id;
            }
        }

        public void RemoveBullet(int id)
        {
            lock (bullet_pool_lock)
            {
                RemoveBulletLocked(id);
            }
        }

        public void UpdateBulletTrajectory(int id, VectorLF3 uBegin, VectorLF3 uEnd, VectorLF3 uEndVel, float t, float maxt)
        {
            lock (bullet_pool_lock)
            {
                if (id <= 0 || id >= bulletCapacity || bulletPool[id].id != id) return;
                ref SailBullet bullet = ref bulletPool[id];
                bullet.uBegin = uBegin;
                bullet.uEnd = uEnd;
                bullet.uEndVel = uEndVel;
                bullet.t = t;
                bullet.maxt = maxt;
            }
        }

        public void BulletGameTick(long time)
        {
            float dt = 0.016666668f;
            GameData gameData = GameMain.data;
            VectorLF3 relativePos = gameData != null ? gameData.relativePos : VectorLF3.zero;
            Quaternion relativeRot = gameData != null ? gameData.relativeRot : Quaternion.identity;
            ERenderPlace place = DysonSphere.renderPlace;
            VectorLF3 starPos = GameMain.galaxy != null && starIndex >= 0 && starIndex < GameMain.galaxy.starCount
                ? GameMain.galaxy.stars[starIndex].uPosition
                : VectorLF3.zero;
            lock (bullet_pool_lock)
            {
                for (int i = 1; i < bulletCursor; i++)
                {
                    if (bulletPool[i].id != i) continue;
                    ref SailBullet bullet = ref bulletPool[i];
                    bullet.t += dt;
                    if (bullet.state > 0 && bullet.t > bullet.maxt) bullet.t = bullet.maxt;
                    // 轨迹由水滴或客户端插值对象持有，只有持有者负责归还编号。
                    switch (place)
                    {
                        case ERenderPlace.Universe:
                            bullet.rBegin = Maths.QInvRotateLF(relativeRot, bullet.uBegin - relativePos);
                            bullet.rEnd = Maths.QInvRotateLF(relativeRot, bullet.uEnd - relativePos);
                            break;
                        case ERenderPlace.Starmap:
                            bullet.rBegin = (bullet.uBegin - UIStarmap.viewTargetStatic) * 0.00025;
                            bullet.rEnd = (bullet.uEnd - UIStarmap.viewTargetStatic) * 0.00025;
                            break;
                        case ERenderPlace.Dysonmap:
                            bullet.rBegin = (bullet.uBegin - starPos) * 0.00025;
                            bullet.rEnd = (bullet.uEnd - starPos) * 0.00025;
                            break;
                    }
                }
            }
        }

        public void DrawPost(ERenderPlace place)
        {
            Material material = bulletMaterial;
            if (material == null) return;
            lock (bullet_pool_lock)
            {
                if (bulletCursor <= 1 || bulletPool.Length == 0) return;
                int capacity = bulletPool.Length;
                if (bulletBuffer == null || bulletBuffer.count != capacity)
                {
                    if (bulletBuffer != null) bulletBuffer.Release();
                    bulletBuffer = new ComputeBuffer(capacity, 112, ComputeBufferType.Default);
                }
                bulletBuffer.SetData(bulletPool);
                material.SetBuffer("_BulletBuffer", bulletBuffer);
                material.SetInt("_Global_DS_RenderPlace", (int)place);
                material.SetPass(0);
                Graphics.DrawProceduralNow(MeshTopology.Quads, bulletCursor * 8);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameMain), "Start")]
        public static void GameStartPatch()
        {
            DestroyAll();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameMain), "OnDestroy")]
        public static void GameDestroyPatch()
        {
            DestroyAll();
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ThreadManager), "ProcessFrame")]
        public static bool BeforeGameTick()
        {
            EnsureInit();
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ThreadManager), "ProcessFrame")]
        public static void RSphereGameTick(long frameCounter)
        {
            foreach (var sphere in dropletSpheres)
                sphere?.BulletGameTick(frameCounter);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameLogic), "DrawPost")]
        public static void DrawPatch1()
        {
            if (dropletSpheres == null || dropletSpheres.Count <= 0) return;
            if (GameMain.localStar != null && DysonSphere.renderPlace == ERenderPlace.Universe)
            {
                int index = GameMain.localStar.index;
                if (index >= 0 && index < dropletSpheres.Count)
                    dropletSpheres[index]?.DrawPost(ERenderPlace.Universe);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(StarmapCamera), "OnPostRender")]
        public static void DrawPatch2(StarmapCamera __instance)
        {
            if (dropletSpheres == null || dropletSpheres.Count <= 0) return;
            if (GameMain.localStar != null && __instance != null && __instance.uiStarmap != null && __instance.uiStarmap.viewStarSystem != null && !UIStarmap.isChangingToMilkyWay && DysonSphere.renderPlace == ERenderPlace.Starmap)
            {
                int index = GameMain.localStar.index;
                if (index >= 0 && index < dropletSpheres.Count)
                    dropletSpheres[index]?.DrawPost(ERenderPlace.Starmap);
            }
        }
    }
}
