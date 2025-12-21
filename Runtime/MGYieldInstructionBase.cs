using System;
using UnityEngine;

namespace MGBF.MGRT
{
    public abstract class MGYieldInstructionBase
    {
        public abstract bool IsDone { get; }
    }

    public class MGWaitForSeconds : MGYieldInstructionBase
    {
        private float _endTime;
        public MGWaitForSeconds(float seconds)
        {
            _endTime = Time.time + seconds;
        }
        public void AddTime(float seconds)
        {
            _endTime += seconds;
        }
        public override bool IsDone => Time.time >= _endTime;
    }

    public class MGWaitForSecondsRealtime : MGYieldInstructionBase
    {
        private float _endTime;
        public MGWaitForSecondsRealtime(float seconds)
        {
            _endTime = Time.unscaledTime + seconds;
        }
        public void AddTime(float seconds)
        {
            _endTime += seconds;
        }
        public override bool IsDone => Time.unscaledTime >= _endTime;
    }

    public class MGWaitForEndOfFrame : MGYieldInstructionBase
    {
        public override bool IsDone => true;
        public MGWaitForEndOfFrame() { }
    }

    public class MGWaitForFixedUpdate : MGYieldInstructionBase
    {
        public override bool IsDone => true;
        public MGWaitForFixedUpdate() { }
    }

    public class MGWaitUntil : MGYieldInstructionBase
    {
        public Func<bool> predicate;
        public MGWaitUntil(Func<bool> predicate)
        {
            this.predicate = predicate ?? throw new ArgumentNullException(nameof(predicate), "MGWaitUntil predicate cannot be null.");
        }
        public override bool IsDone {  get { return predicate(); } }
    }

    public class MGWaitWhile : MGYieldInstructionBase
    {
        public Func<bool> predicate;
        public MGWaitWhile(Func<bool> predicate)
        {
            this.predicate = predicate ?? throw new ArgumentNullException(nameof(predicate), "MGWaitWhile predicate cannot be null.");
        }
        public override bool IsDone { get { return !predicate(); } }
    }

}   


