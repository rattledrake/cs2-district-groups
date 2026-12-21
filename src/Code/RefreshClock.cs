using System;
using UnityEngine;

namespace DistrictGroups
{
    // A named unit of paced work, one per thing that shouldn't share a frame with the others
    //
    // Cadence-paced work holds a RefreshTimer and comes due at its phase's own
    // point inside the interval; work already marked by a dirty flag asks
    // RefreshClock.CanClean instead, which has no cadence to wait for. Every
    // phase gets a slot of the interval whether or not it uses one, so leave the
    // values contiguous from zero and add new phases at the end.
    internal enum RefreshPhase
    {
        // Group rows, and the district population sweep their totals are summed from
        Groups = 0,

        // The service buildings offered for assignment
        ServiceBuildings = 1,

        // The district and group captures every overlay subsystem reads
        OverlaySnapshot = 2,

        // The overlay's fill and border triangles
        OverlayFill = 3,

        // The overlay's baked group-name labels
        OverlayLabels = 4,

        // The visitor counts that decide which policies a park district qualifies for
        ParkPolicies = 5,
    }

    // The one cadence everything that re-reads aggregate or derived data shares,
    // and the one grant per frame that keeps paced work off each other's frames
    //
    // A phase's version is simply which interval-sized window of wall-clock time
    // it's in, so nothing has to tick the clock: a consumer holds a RefreshTimer
    // for its phase and asks it whether it's due.
    internal static class RefreshClock
    {
        private static readonly int kPhaseCount = Enum.GetValues(typeof(RefreshPhase)).Length;

        // Which frame the grant was last spent in
        private static int s_ClaimedFrame = -1;

        // Whether the phase may spend this frame cleaning the work its dirty flag says is needed
        internal static bool CanClean(RefreshPhase phase, bool isDirty)
        {
            if (!isDirty)
            {
                return false;
            }

            return TryClaimFrame(phase);
        }

        // Whether the phase may do its work this frame, spending the frame's one grant when it may
        internal static bool TryClaimFrame(RefreshPhase claimant)
        {
            if (Time.frameCount == s_ClaimedFrame)
            {
                return false;
            }

            s_ClaimedFrame = Time.frameCount;
            return true;
        }

        // Which interval-sized window of wall-clock time the phase is currently in
        internal static int VersionOf(RefreshPhase phase)
        {
            int interval = IntervalSeconds;
            float offset = interval * ((float)(int)phase / kPhaseCount);
            return (int)((Time.realtimeSinceStartup + offset) / interval);
        }

        // Clamped because the interval is a divisor above, and settings arrive
        // from a file the player can edit.
        private static int IntervalSeconds =>
            Mathf.Max(1, Mod.Settings?.RefreshRateSeconds ?? Setting.kDefaultRefreshRateSeconds);
    }

    // One consumer's place in a phase's cadence, remembering which slot of the interval it last acted on
    //
    // Hold it in a plain field rather than a readonly one, for the same reason as LastSeen.
    internal struct RefreshTimer
    {
        // Never equal to a real version, so a new timer is due the first time it's asked.
        private const int kNeverRefreshed = -1;

        private readonly RefreshPhase m_Phase;
        private int m_LastVersion;

        // A timer for the phase that is due the first time it's asked.
        public RefreshTimer(RefreshPhase phase)
        {
            m_Phase = phase;
            m_LastVersion = kNeverRefreshed;
        }

        // Whether the phase's slot of the interval has come around since this timer last acted, spending the frame when it has.
        public bool IsDue()
        {
            int version = RefreshClock.VersionOf(m_Phase);
            if (version == m_LastVersion || !RefreshClock.TryClaimFrame(m_Phase))
            {
                return false;
            }

            m_LastVersion = version;
            return true;
        }
    }
}
