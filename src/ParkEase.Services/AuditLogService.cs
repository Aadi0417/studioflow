using System;
using System.Threading.Tasks;
using ParkEase.Core.Entities;
using ParkEase.Core.Interfaces;
using ParkEase.Data;

namespace ParkEase.Services;

public class AuditLogService : IAuditLogService
{
    private readonly ParkEaseDbContext _context;

    public AuditLogService(ParkEaseDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(int? userId, string action, string entityType, int? entityId, string summary, string? beforeAfterJson = null)
    {
        try
        {
            var audit = new AuditLog
            {
                UserId = userId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Summary = summary,
                BeforeAfterJson = beforeAfterJson,
                OccurredAt = DateTime.UtcNow
            };

            _context.AuditLogs.Add(audit);
            await _context.SaveChangesAsync();
        }
        catch
        {
            // Logging failure must not crash business transaction
        }
    }
}
