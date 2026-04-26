using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BiruBooru.Anki
{
    public enum AnkiCardStatus
    {
        Buried = -2,
        
        Suspended = -1,
        
        New = 0,
        
        Learn = 1,
        
        Review = 2,
        
        Relearn = 3,
    }
}