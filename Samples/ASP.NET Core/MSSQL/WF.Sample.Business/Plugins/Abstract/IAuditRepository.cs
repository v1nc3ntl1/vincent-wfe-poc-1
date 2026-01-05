using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WF.Sample.Domain;

namespace WF.Sample.Business.Plugins.Abstract
{
    public interface IAuditRepository
    {
        void Save(AuditRecord record, string logFileName);
    }
}
