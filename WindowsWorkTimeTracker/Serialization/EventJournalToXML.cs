using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WindowsWorkTimeTracker.Model;

namespace WindowsWorkTimeTracker.Serialization
{
    [Obsolete]
    public static class EventJournalToXML
    {
        [Obsolete]
        public static bool ExportEventJournalToXML(string filePath, EventJournal eventJournal, out Exception possibleException)
        {
            try
            {
                Serialization.GenericSerialization.ExportObjectsToXml(filePath, eventJournal.ReadOnlyJournalEvents);
                possibleException = null;
                return true;
            }
            catch(Exception ex)
            {
                possibleException = ex;
                return false;
            }
        }
    }
}
