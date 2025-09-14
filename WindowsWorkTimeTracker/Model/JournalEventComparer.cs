using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WindowsWorkTimeTracker.Model
{
    public class JournalEventComparer : IComparer<JournalEvent>
    {
        public int Compare(JournalEvent x, JournalEvent y)
        {
            if (x.EventTime > y.EventTime)
                return -1;
            else 
                return 1;
        }
    }
}
