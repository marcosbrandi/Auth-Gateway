using AuthGateway.Domain;
using AuthGateway.Infrastructure;

namespace AuthGateway.Issuer;

/// <summary>
/// Append-only security audit (item 8): minimized events, never tokens or
/// secrets. Callers add the event to the same DbContext save as the action
/// it records whenever the action itself writes, so audit and action commit
/// atomically (item 11E).
/// </summary>
public static class SecurityAudit
{
    public static void Record(
        AuthGatewayDbContext db, string eventType, string outcome,
        Guid? accountId = null, string? actor = null,
        string? targetType = null, string? targetId = null, string? safeMetadata = null)
    {
        db.SecurityAuditEvents.Add(new SecurityAuditEvent
        {
            EventType = eventType,
            Outcome = outcome,
            AccountId = accountId,
            Actor = actor,
            TargetType = targetType,
            TargetId = targetId,
            SafeMetadata = safeMetadata,
            OccurredAt = DateTimeOffset.UtcNow
        });
    }
}

/// <summary>
/// Fixed-window attempt limiter partitioned by account/client + IP for the
/// credential-bearing endpoints (login, token), on top of the global per-IP
/// limiter. In-memory per instance; a shared store belongs to the
/// operations phase.
/// </summary>
public sealed class AttemptLimiter
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, (DateTimeOffset WindowStart, int Count)> _windows = new();

    public bool TryAcquire(string key, int limit, TimeSpan window)
    {
        var now = DateTimeOffset.UtcNow;
        lock (_gate)
        {
            if (_windows.Count > 4096)
            {
                foreach (var stale in _windows.Where(w => now - w.Value.WindowStart >= window)
                             .Select(w => w.Key).ToList())
                {
                    _windows.Remove(stale);
                }
            }
            if (!_windows.TryGetValue(key, out var entry) || now - entry.WindowStart >= window)
            {
                _windows[key] = (now, 1);
                return true;
            }
            if (entry.Count >= limit)
            {
                return false;
            }
            _windows[key] = (entry.WindowStart, entry.Count + 1);
            return true;
        }
    }
}
