using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WindowsWorkTimeTracker.Model
{
    public enum ManuallySelectableJournalEventTypes
    {
        WorkSessionStarted,
        WorkSessionPaused,
        WorkSessionResumed,
        WorkSessionFinished
    }

    public static class JournalEventTypesTranslation
    {
        public static JournalEventTypes MapManualJournalEventType(ManuallySelectableJournalEventTypes eventType)
        {
            return (JournalEventTypes)Enum.Parse(typeof(JournalEventTypes), eventType.ToString());
        }
    }
}
