using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace MGBF.MGRT
{
    public class MGCoroutineScheduler : MonoBehaviour
    {
        public static MGCoroutineScheduler _instance;
        public static MGCoroutineScheduler Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("MGCoroutineScheduler");
                    _instance = go.AddComponent<MGCoroutineScheduler>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private readonly List<MGCoroutineTask> _activeTasks = new();    // 当前活动协程列表
        private readonly List<MGCoroutineTask> _suspendTasks = new();   // 被挂起的协程列表

        // 启动协程
        public MGCoroutine MGStartCoroutine(IEnumerator routine)
        {
            MGCoroutineTask task = new(routine);
            _activeTasks.Add(task);
            return new MGCoroutine(task);
        }
        // 停止协程
        public bool MGStopCoroutine(MGCoroutine routine)
        {
            if (routine == null || routine.Task == null) return false;
            return StopTaskRecursive(routine.Task);
        }
        private bool StopTaskRecursive(MGCoroutineTask task)
        {
            bool removed = false;
            if (task.CurrentInstruction is MGCoroutine subRoutine)
            {
                StopTaskRecursive(subRoutine.Task);
            }
            if (_activeTasks.Remove(task))
            {
                _suspendTasks.Remove(task);
                removed = true;
            }
            return removed;
        }
        // 停止所有协程
        public void MGStopAllCoroutines()
        {
            for(int i = _activeTasks.Count - 1; i >= 0; i--)
            {
                _activeTasks.RemoveAt(i);
            }
            _suspendTasks.Clear();
        }
        // 快进协程
        public void MGFastForwardCoroutine(MGCoroutine routine)
        {
            if (routine == null || routine.Task == null) return;
            FastForwardTaskRecursive(routine.Task);
        }
        private void FastForwardTaskRecursive(MGCoroutineTask task)
        {
            if (task.CurrentInstruction is MGCoroutine subRoutine)
            {
                FastForwardTaskRecursive(subRoutine.Task);
            }
            if (_activeTasks.Remove(task))
            {
                _suspendTasks.Remove(task);
                while (task.MoveNext())
                {
                    // 如果在快进过程中又遇到了新的嵌套协程，继续递归
                    if (task.Routine.Current is MGCoroutine newSub)
                    {
                        FastForwardTaskRecursive(newSub.Task);
                    }
                    else if (task.Routine.Current is IEnumerator newEnum)
                    {
                        MGCoroutineTask tempTask = new(newEnum);
                        FastForwardTaskRecursive(tempTask);
                    }
                }
            }
        }
        // 快进所有协程
        public void MGFastForwardAllCoroutines()
        {
            for (int i = _activeTasks.Count - 1; i >= 0; i--)
            {
                MGCoroutineTask task = _activeTasks[i];
                _activeTasks.RemoveAt(i);

                if (_suspendTasks.Contains(task))
                {
                    _suspendTasks.Remove(task);
                }
                while (task.MoveNext()) ;
            }
        }
        // 挂起协程
        public void MGSuspendCoroutine(MGCoroutine routine)
        {
            SuspendTaskRecursive(routine.Task);
        }
        private void SuspendTaskRecursive(MGCoroutineTask task)
        {
            if (!_suspendTasks.Contains(task)) _suspendTasks.Add(task);

            if (task.CurrentInstruction is MGCoroutine sub)
            {
                SuspendTaskRecursive(sub.Task);
            }
        }
        // 挂起所有协程
        public void MGSuspendAllCoroutines()
        {
            _suspendTasks.Clear();
            foreach(MGCoroutineTask task in _activeTasks) { _suspendTasks.Add(task); }
        }
        // 恢复运行某个挂起的协程（及其嵌套的子协程）
        public bool MGResumeCoroutine(MGCoroutine routine)
        {
            if (routine == null || routine.Task == null) return false;
            return ResumeTaskRecursive(routine.Task);
        }

        private bool ResumeTaskRecursive(MGCoroutineTask task)
        {
            bool anyResumed = false;
            if (_suspendTasks.Contains(task))
            {
                _suspendTasks.Remove(task);
                anyResumed = true;
            }
            // 递归向下恢复子协程
            if (task.CurrentInstruction is MGCoroutine subRoutineHandle)
            {
                // 只要子协程链条中有任何一个被恢复了，就认为整体恢复操作是成功的
                if (ResumeTaskRecursive(subRoutineHandle.Task))
                {
                    anyResumed = true;
                }
            }

            return anyResumed;
        }
        // 恢复运行所有挂起的协程
        public void MGResumeAllCoroutines()
        {
            _suspendTasks.Clear();
        }

        private void Update()
        {
            for (int i = _activeTasks.Count - 1; i >= 0; i--)
            {
                if (_suspendTasks.Contains(_activeTasks[i]))
                {
                    HandleSuspendTask(_activeTasks[i]);
                    continue;
                }
                if (_activeTasks[i].CurrentInstruction is MGWaitForEndOfFrame || _activeTasks[i].CurrentInstruction is MGWaitForFixedUpdate)
                {
                    continue;
                }
                ProcessTask(_activeTasks[i]);
            }
        }

        private void FixedUpdate()
        {
            for (int i = _activeTasks.Count - 1; i >= 0; i--)
            {
                if (_suspendTasks.Contains(_activeTasks[i]))
                {
                    continue;
                }

                if (_activeTasks[i].CurrentInstruction is MGWaitForFixedUpdate)
                {
                    _activeTasks[i].CurrentInstruction = null;
                    ProcessTask(_activeTasks[i]);
                }
            }
        }

        private void LateUpdate()
        {
            for (int i = _activeTasks.Count - 1; i >= 0; i--)
            {
                if (_suspendTasks.Contains(_activeTasks[i]))
                {
                    continue;
                }
                if (_activeTasks[i].CurrentInstruction is MGWaitForEndOfFrame)
                {
                    _activeTasks[i].CurrentInstruction = null;
                    ProcessTask(_activeTasks[i]);
                }
            }
        }

        private void HandleSuspendTask(MGCoroutineTask task)
        {
            MGYieldInstructionBase instruction = task.CurrentInstruction;
            
            if(instruction == null)
            {
                return;
            }
            else if (instruction is MGWaitForSeconds waitForSeconds)
            {
                waitForSeconds.AddTime(Time.deltaTime);
            }
            else if (instruction is MGWaitForSecondsRealtime waitInstructionRealtime)
            {
                waitInstructionRealtime.AddTime(Time.unscaledDeltaTime);
            }
        }

        private void ProcessTask(MGCoroutineTask task)
        {
            // 如果当前有指令在等待，并且指令还没有完成，则跳过 MoveNext()
            if (task.CurrentInstruction != null && !task.CurrentInstruction.IsDone)
            {
                return;
            }

            task.CurrentInstruction = null;

            if (task.MoveNext())
            {
                // 获取新的指令
                object instruction = task.Routine.Current;

                if (instruction == null)
                {
                    return;
                }
                else if (instruction is MGWaitForSeconds waitForSeconds)
                {
                    task.CurrentInstruction = waitForSeconds;
                }
                else if(instruction is MGWaitForSecondsRealtime waitForSecondsRealtime)
                {
                    task.CurrentInstruction = waitForSecondsRealtime;
                }
                else if(instruction is MGWaitForEndOfFrame waitForEndOfFrame)
                {
                    task.CurrentInstruction = waitForEndOfFrame;
                }
                else if(instruction is MGWaitForFixedUpdate waitForFixedUpdate)
                {
                    task.CurrentInstruction = waitForFixedUpdate;
                }
                else if(instruction is MGWaitUntil waitUntil)
                {
                    task.CurrentInstruction = waitUntil;
                }
                else if(instruction is MGWaitWhile waitWhile)
                {
                    task.CurrentInstruction = waitWhile;
                }
                else if (instruction is MGCoroutine subRoutineHandle)
                {
                    task.CurrentInstruction = subRoutineHandle;
                    subRoutineHandle.Task.ParentTask = task;
                    return;
                }
                else if (instruction is IEnumerator subRoutineEnumerator)
                {
                    MGCoroutineTask innerTask = new(subRoutineEnumerator);
                    MGCoroutine subRoutine = new(innerTask);
                    innerTask.ParentTask = task;
                    _activeTasks.Add(innerTask);
                    task.CurrentInstruction = subRoutine;
                    return;
                }
                else if (instruction is YieldInstruction)
                {
                    Debug.LogError("<color=yellow>[MGRS:MGCoroutineScheduler]</color> UnityEngine.Coroutine的指令无法在此生效，请使用MGCoroutine相关指令代替");
                }
                else
                {
                    Debug.LogError("<color=yellow>[MGRS:MGCoroutineScheduler]</color> 使用了未知的指令");
                }
            }
            else
            {
                MGCoroutineTask parentTask = task.ParentTask; // 检查是否有父任务需要恢复
                _activeTasks.Remove(task);

                if (parentTask != null)
                {
                    // 子任务完成，父任务恢复。
                    parentTask.CurrentInstruction = null;
                }
            }
        }
    }
}


