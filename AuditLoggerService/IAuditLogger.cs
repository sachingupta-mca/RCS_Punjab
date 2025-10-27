using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuditLoggerService
{
    public interface IAuditLogger
    {
        Task LogAsync(string table, string operation, object? oldData, object? newData, Guid? userId);
    }
}
