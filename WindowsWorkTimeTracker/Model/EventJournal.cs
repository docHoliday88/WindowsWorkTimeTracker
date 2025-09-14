using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WindowsWorkTimeTracker.Util;

namespace WindowsWorkTimeTracker.Model
{
    public class EventJournal : ModelObject
    {
        private ObservableCollection<JournalEvent> JournalEvents { get; set; }

        private List<JournalEvent> _JournalEvents { get; set; }

        public ReadOnlyObservableCollection<JournalEvent> ReadOnlyJournalEvents
        {
            get { return new ReadOnlyObservableCollection<JournalEvent>(JournalEvents); }
        }

        public void AddNewEvent(JournalEvent newEvent)
        {
            _JournalEvents.Add(newEvent);
            _JournalEvents.Sort(new JournalEventComparer());
            RefreshObsCol();
        }

        public void AddEventRange(IEnumerable<JournalEvent> events)
        {
            _JournalEvents.AddRange(events);
            _JournalEvents.Sort(new JournalEventComparer());
            RefreshObsCol();
        }

        private void RefreshObsCol()
        {
            JournalEvents.Clear();
            JournalEvents.AddRange(_JournalEvents);
        }

        public void DeleteEvent(JournalEvent eventToDelete)
        {
            _JournalEvents.Remove(eventToDelete);
            RefreshObsCol();
        }

        public void DeleteEvent(string eventID)
        {
            JournalEvent journalevent = _JournalEvents.FirstOrDefault(ev => ev.ID == eventID);
            if(journalevent != null)
                _JournalEvents.Remove(journalevent);
            RefreshObsCol();
        }

        public EventJournal(string id = "")
        {
            if (id == "")
                ID = Guid.NewGuid().ToString();
            else
                ID = id;

            _JournalEvents = new List<JournalEvent>();
            JournalEvents = new ObservableCollection<JournalEvent>(_JournalEvents);
        }

        public EventJournal(IEnumerable<JournalEvent> events, string id = "") : this(id)
        {
            AddEventRange(events);
        }
    }
}
