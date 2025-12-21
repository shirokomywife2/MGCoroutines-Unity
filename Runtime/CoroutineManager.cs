using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MGBF.MGRT
{
    public static class CoroutineManager
    {
        private static readonly Dictionary<string, List<MGCoroutine>> activeCoroutines = new();
        private static readonly Dictionary<MGCoroutine, string> coroutineToCategoryMap = new();

        public static void ShowCoroutines()
        {
            if (activeCoroutines.Count == 0) { Debug.Log("[CoroutineManager] 当前没有运行中的协程。"); return; }
            int totalCoroutines = activeCoroutines.Values.Sum(list => list.Count);
            Debug.Log($"[CoroutineManager] === 正在运行的协程 ({totalCoroutines} 个，分为 {activeCoroutines.Count} 个类别) ===");
            foreach (var kvp in activeCoroutines)
            {
                string category = kvp.Key;
                List<MGCoroutine> coroutineList = kvp.Value;
                Debug.Log($"\t- 类别: {category} ({coroutineList.Count} 个协程)");
            }
            Debug.Log("[CoroutineManager] ========================================");
        }

        /// <summary>
        /// 启动一个协程
        /// <param name="routine">协程的迭代器</param>
        /// <param name="categoryKey">可选，显式指名该协程的类别</param>
        /// <returns>返回该协程的控制句柄MGCoroutine</returns>
        /// </summary>
        public static MGCoroutine StartCoroutine(IEnumerator routine, string categoryKey = null)
        {
            string key = categoryKey ?? routine.GetType().Name;
            MGCoroutine c = null;

            // 1. 启动协程，绑定 CleanUp 逻辑
            c = MGCoroutineScheduler.Instance.MGStartCoroutine(Wrap(routine, () => CleanUp(c, key)));

            // 2. 更新 activeCoroutines 字典
            if (!activeCoroutines.TryGetValue(key, out List<MGCoroutine> coroutineList))
            {
                coroutineList = new List<MGCoroutine>();
                activeCoroutines.Add(key, coroutineList);
            }
            coroutineList.Add(c);

            // 3. 更新反向映射字典
            coroutineToCategoryMap[c] = key;

            return c;
        }

        /// <summary>
        /// 停止某个协程
        /// </summary>
        public static void StopCoroutine(MGCoroutine coroutine)
        {
            if (coroutine == null) return;
            if (coroutine.Task.CurrentInstruction is MGCoroutine subRoutine)
            {
                StopCoroutine(subRoutine);
            }

            if (coroutineToCategoryMap.TryGetValue(coroutine, out string categoryKey))
            {
                MGCoroutineScheduler.Instance.MGStopCoroutine(coroutine);
                CleanUp(coroutine, categoryKey);
            }
        }

        /// <summary>
        /// 停止某个类别的所有协程
        /// </summary>
        public static void StopAllCategoryCoroutines(IEnumerator routine)
        {
            StopAllCategoryCoroutines(routine?.GetType().Name);
        }
        public static void StopAllCategoryCoroutines(string keyName)
        {
            if (activeCoroutines.TryGetValue(keyName, out List<MGCoroutine> coroutines))
            {
                List<MGCoroutine> coroutinesToStop = coroutines.ToList();
                foreach (MGCoroutine c in coroutinesToStop)
                {
                    StopCoroutine(c);
                }
            }
        }

        /// <summary>
        /// 停止所有协程
        /// </summary>
        public static void StopAllCoroutines()
        {
            MGCoroutineScheduler.Instance.MGStopAllCoroutines();
            activeCoroutines.Clear();
            coroutineToCategoryMap.Clear();
        }

        /// <summary>
        /// 快进某个协程
        /// </summary>
        public static void FastForwardCoroutine(MGCoroutine coroutine)
        {
            if (coroutine == null) return;

            // 如果有子协程，先递归处理子协程的快进清理
            if (coroutine.Task.CurrentInstruction is MGCoroutine subRoutine)
            {
                FastForwardCoroutine(subRoutine);
            }

            if (coroutineToCategoryMap.TryGetValue(coroutine, out string categoryKey))
            {
                MGCoroutineScheduler.Instance.MGFastForwardCoroutine(coroutine);
                CleanUp(coroutine, categoryKey);
            }
        }

        /// <summary>
        /// 快进某个类别的所有协程
        /// </summary>
        public static void FastForwardAllCategoryCoroutines(IEnumerator routine)
        {
            FastForwardAllCategoryCoroutines(routine?.GetType().Name);
        }
        public static void FastForwardAllCategoryCoroutines(string keyName)
        {
            if (activeCoroutines.TryGetValue(keyName, out List<MGCoroutine> coroutines))
            {
                List<MGCoroutine> coroutinesToFastForward = coroutines.ToList();
                foreach (MGCoroutine c in coroutinesToFastForward)
                {
                    if (c != null && coroutineToCategoryMap.TryGetValue(c, out string categoryKey))
                    {
                        MGCoroutineScheduler.Instance.MGFastForwardCoroutine(c);
                        CleanUp(c, categoryKey);
                    }
                }
            }
        }

        /// <summary>
        /// 快进所有协程
        /// </summary>
        public static void FastForwardAllCoroutines()
        {
            MGCoroutineScheduler.Instance.MGFastForwardAllCoroutines();
            activeCoroutines.Clear();
            coroutineToCategoryMap.Clear();
        }

        /// <summary>
        /// 挂起某个协程
        /// </summary>
        public static void SuspendCoroutine(MGCoroutine coroutine)
        {
            if (coroutine == null || !coroutineToCategoryMap.TryGetValue(coroutine, out string _))
            {
                return;
            }
            MGCoroutineScheduler.Instance.MGSuspendCoroutine(coroutine);
        }

        /// <summary>
        /// 挂起某个类别的所有协程
        /// </summary>
        public static void SuspendAllCategoryCoroutines(IEnumerator routine)
        {
            SuspendAllCategoryCoroutines(routine?.GetType().Name);
        }
        public static void SuspendAllCategoryCoroutines(string keyName)
        {
            if (activeCoroutines.TryGetValue(keyName, out List<MGCoroutine> coroutines))
            {
                List<MGCoroutine> coroutinesToSuspend = coroutines.ToList();
                foreach (MGCoroutine c in coroutinesToSuspend)
                {
                    MGCoroutineScheduler.Instance.MGSuspendCoroutine(c);
                }
            }
        }

        /// <summary>
        /// 挂起所有协程
        /// </summary>
        public static void SuspendAllCoroutines()
        {
            MGCoroutineScheduler.Instance.MGSuspendAllCoroutines();
        }

        /// <summary>
        /// 恢复运行某个挂起的协程
        /// </summary>
        public static void ResumeCoroutine(MGCoroutine coroutine)
        {
            if (coroutine == null || !coroutineToCategoryMap.TryGetValue(coroutine, out string _))
            {
                return;
            }
            MGCoroutineScheduler.Instance.MGResumeCoroutine(coroutine);
        }

        /// <summary>
        /// 恢复运行某个类别所有挂起的协程
        /// </summary>
        public static void ResumeAllCategoryCoroutines(IEnumerator routine)
        {
            ResumeAllCategoryCoroutines(routine?.GetType().Name);
        }
        public static void ResumeAllCategoryCoroutines(string keyName)
        {
            if (activeCoroutines.TryGetValue(keyName, out List<MGCoroutine> coroutines))
            {
                List<MGCoroutine> coroutinesToResume = coroutines.ToList();
                foreach (MGCoroutine c in coroutinesToResume)
                {
                    MGCoroutineScheduler.Instance.MGResumeCoroutine(c);
                }
            }
        }

        /// <summary>
        /// 恢复运行所有挂起的协程
        /// </summary>
        public static void ResumeAllCoroutines()
        {
            MGCoroutineScheduler.Instance.MGResumeAllCoroutines();
        }

        /// <summary>
        /// 是否存在某个类别的协程（无论这些协程是在运行或在被挂起中）
        /// </summary>
        public static bool IsCategoryRunning(IEnumerator routine)
        {
            return IsCategoryRunning(routine?.GetType().Name);
        }
        public static bool IsCategoryRunning(string name)
        {
            if (activeCoroutines.ContainsKey(name))
            {
                return true;
            }
            return false;
        }

        private static void CleanUp(MGCoroutine coroutine, string categoryKey)
        {
            if (coroutine == null) return;
            if(coroutineToCategoryMap.TryGetValue(coroutine, out string _))
            {
                coroutineToCategoryMap.Remove(coroutine);
            }
            if (activeCoroutines.TryGetValue(categoryKey, out List<MGCoroutine> coroutineList))
            {
                coroutineList.Remove(coroutine);
                if (coroutineList.Count == 0)
                {
                    activeCoroutines.Remove(categoryKey);
                }
            }
        }

        private static IEnumerator Wrap(IEnumerator routine, Action onEnd)
        {
            yield return routine;
            onEnd?.Invoke();
        }
    }
}