using System;
using System.Collections.Generic;
using System.IO;
using WF.Sample.Domain;
using WF.Sample.Business.Plugins.Abstract;

namespace WF.Sample.Business.Plugins
{
    public class AuditRepository : IAuditRepository
    {
        private List<AuditRecord> _auditRecords = new List<AuditRecord>();

        public void Save(AuditRecord record, string logFileName)
        {
            _auditRecords.Add(record);

            string exeDir = AppContext.BaseDirectory;
            string filePath = Path.Combine(exeDir, logFileName);

            string textToWrite = $"[{DateTime.UtcNow:O}] {record.ToString()}";

            File.AppendAllText(filePath, textToWrite + Environment.NewLine);
        }
    }
}
