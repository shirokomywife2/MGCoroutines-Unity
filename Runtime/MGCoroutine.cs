using System.Collections;

namespace MGBF.MGRT
{
    public class MGCoroutine : MGYieldInstructionBase
    {
        public override bool IsDone => Task.IsFinished;
        public MGCoroutineTask Task { get; private set; }

        public MGCoroutine(MGCoroutineTask task)
        {
            Task = task;
        }
    }

    public class MGCoroutineTask
    {
        public IEnumerator Routine { get; }
        public MGCoroutineTask ParentTask { get; set; }
        public bool IsFinished { get; private set; } = false;
        public MGYieldInstructionBase CurrentInstruction { get; set; }

        public MGCoroutineTask(IEnumerator routine)
        {
            Routine = routine;
        }

        public bool MoveNext()
        {
            if (!IsFinished && Routine.MoveNext())
            {
                return true;
            }
            IsFinished = true;
            return false;
        }
    }

}

