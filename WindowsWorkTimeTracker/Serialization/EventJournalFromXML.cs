using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WindowsWorkTimeTracker.Model;

namespace WindowsWorkTimeTracker.Serialization
{
    [Obsolete]
    public static class EventJournalFromXML
    {
        [Obsolete]
        /// <summary>
        /// Returns null if loading fails.
        /// </summary>
        /// <param name="filePath"></param>
        /// <returns></returns>
        public static EventJournal LoadEventJournalFromXMLFile(string filePath)
        {
            List<object> loadedData;

            if(Serialization.GenericDeserialization.TryLoadObjectsFromXml(filePath, out loadedData))
            {
                EventJournal loadedJournal = new EventJournal();
                foreach(object journalEvent in loadedData)
                {
                    loadedJournal.AddNewEvent((JournalEvent)journalEvent);
                }

                return loadedJournal;
            }
            else
            {
                return null;
            }
        }
    }
}
