using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WindowsWorkTimeTracker.Util;

namespace WindowsWorkTimeTracker.Model
{
    public class JournalEvent : ModelObject
    {
        public JournalEventTypes EventType { get; set; }
        public DateTime EventTime { get; set; }
        public JournalEvent EventDerivedFrom { get; set; }

        public override string ToString()
        {
            return EventTime.ToGermanFullString() + " " + EventType.ToString();
        }

        public string GetFullGermanTimeString
        {
            get { return EventTime.ToGermanFullString(); }
        }

        public JournalEvent()
        {

        }

        public JournalEvent(string id = "")
        {
            if (id == "")
                ID = Guid.NewGuid().ToString();
            else
                ID = id;
        }

        public JournalEvent(JournalEventTypes eventType, string id = "") : this(id)
        {
            EventType = eventType;
            EventTime = DateTime.Now;
        }

        public bool IsBeginningOfWorkOtherwiseEndOfWork()
        {
            switch (EventType)
            {
                case JournalEventTypes.SystemBooted:
                    return true;                    
                case JournalEventTypes.SystemOrSessionShutDown:
                    return false;
                case JournalEventTypes.SystemLocked:
                    return false;
                case JournalEventTypes.SystemResumed:
                    return true;                    
                case JournalEventTypes.SystemSuspended:
                    return false;
                case JournalEventTypes.TrackerStarted:
                    return true;                    
                case JournalEventTypes.TrackerStopped:
                    return false;
                case JournalEventTypes.WorkSessionStarted:
                    return true;
                case JournalEventTypes.WorkSessionResumed:
                    return true;
                case JournalEventTypes.WorkSessionPaused:
                    return false;
                case JournalEventTypes.WorkSessionFinished:
                    return false;
                default:
                    return false;                    
            }
        }

        public JournalEvent(JournalEvent eventDerivedFrom, string id = "") : this(id)
        {
            EventDerivedFrom = eventDerivedFrom;
            EventTime = EventDerivedFrom.EventTime;

            switch (EventDerivedFrom.EventType)
            {
                case JournalEventTypes.SystemBooted:
                    EventType = JournalEventTypes.WorkSessionStarted;
                    break;
                case JournalEventTypes.SystemOrSessionShutDown:
                    EventType = JournalEventTypes.WorkSessionFinished;
                    break;
                case JournalEventTypes.SystemLocked:
                    EventType = JournalEventTypes.WorkSessionPaused;
                    break;
                case JournalEventTypes.SystemResumed:
                    EventType = JournalEventTypes.WorkSessionResumed;
                    break;
                case JournalEventTypes.SystemSuspended:
                    EventType = JournalEventTypes.WorkSessionPaused;
                    break;
                case JournalEventTypes.TrackerStarted:
                    EventType = JournalEventTypes.WorkSessionStarted;
                    break;
                case JournalEventTypes.TrackerStopped:
                    EventType = JournalEventTypes.WorkSessionFinished;
                    break;
                default:
                    EventType = eventDerivedFrom.EventType;
                    break;
            }
        }
    }
}
