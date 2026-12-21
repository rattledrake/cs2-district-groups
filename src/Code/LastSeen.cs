using System.Collections.Generic;

namespace DistrictGroups
{
    // The last value a consumer saw of something that moves, answering whether it has moved since
    //
    // Starts out having seen nothing, so the first check always reports a change. Tuples compare
    // item by item, so one tracker can stand for everything a single output is built from.
    internal struct LastSeen<T>
    {
        /*
            This is a mutable struct, so never hold one in a readonly field or copy it into a local.
            C# calls a method on a readonly struct field against a hidden copy, so Changed would
            remember nothing and report a change on every call.
        */
        private T m_Value;
        private bool m_HasSeen;

        // Whether current differs from the last value seen, remembering it either way.
        public bool Changed(T current)
        {
            if (m_HasSeen && EqualityComparer<T>.Default.Equals(current, m_Value))
            {
                return false;
            }

            m_Value = current;
            m_HasSeen = true;
            return true;
        }

        // Forgets the last value seen, so the next check reports a change.
        public void Reset()
        {
            m_Value = default;
            m_HasSeen = false;
        }
    }
}
