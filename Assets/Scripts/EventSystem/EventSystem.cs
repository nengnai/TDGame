// 用于事件分发与触发

using System;
using System.Collections.Generic;

namespace TDGameLibrary
{
    public class EventSystem<T>
    {
        private Dictionary<FGameTag, HashSet<Action<T>>> ActionMap = new();
        
        private List<(FGameTag, Action<T>)> RemoveBuffer = new();
        private bool IsTrigger = false;


        public void ListenAction(FGameTag TargetTag, Action<T> Action)
        {
            if (Action == null) return;

            if (!ActionMap.TryGetValue(TargetTag, out var Actions))
            {
                Actions = new HashSet<Action<T>>();
                ActionMap[TargetTag] = Actions;
            }

            Actions.Add(Action);
        }
        
        public static EventSystem<T> operator +(EventSystem<T> sys, (FGameTag tag, Action<T> action) pair)
        {
            sys.ListenAction(pair.tag, pair.action);
            return sys;
        }
        
        public void UnlistenAction(FGameTag TargetTag, Action<T> Action)
        {
            if (Action == null) return;
            if (!ActionMap.TryGetValue(TargetTag, out var Actions)) return;

            if (IsTrigger)
            {
                RemoveBuffer.Add((TargetTag, Action));
            }
            else
            {
                Actions.Remove(Action);
                if (Actions.Count == 0) ActionMap.Remove(TargetTag);
            }
        }
        
        public static EventSystem<T> operator -(EventSystem<T> sys, (FGameTag tag, Action<T> action) pair)
        {
            sys.UnlistenAction(pair.tag, pair.action);
            return sys;
        }


        public void TriggerAction(FGameTag TargetTag, T Value)
        {
            IsTrigger = true;
            {
                if (!ActionMap.TryGetValue(TargetTag, out var Actions)) return;

                foreach (var TargetAction in Actions)
                {
                    TargetAction.Invoke(Value);
                }
            }
            IsTrigger = false;
            foreach (var TargetRemove in RemoveBuffer)
            {
                if (!ActionMap.TryGetValue(TargetRemove.Item1, out var Actions)) return;
                Actions.Remove(TargetRemove.Item2);
                if (Actions.Count == 0) ActionMap.Remove(TargetRemove.Item1);
            }

            RemoveBuffer = new();
        }
    }
}
