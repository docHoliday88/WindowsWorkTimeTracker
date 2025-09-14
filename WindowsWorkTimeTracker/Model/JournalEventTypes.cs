using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WindowsWorkTimeTracker.Model
{
    public enum JournalEventTypes
    {
        SystemBooted,
        SystemOrSessionShutDown,
        SystemSuspended,
        SystemLocked,
        SystemResumed,
        WorkSessionStarted,
        WorkSessionPaused,
        WorkSessionResumed,
        WorkSessionFinished,
        TrackerStarted,
        TrackerStopped
    }
}
