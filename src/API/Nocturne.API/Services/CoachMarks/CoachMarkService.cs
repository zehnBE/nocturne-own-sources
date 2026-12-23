using Microsoft.EntityFrameworkCore;
using Nocturne.API.Extensions;
using Nocturne.Core.Contracts.CoachMarks;
using Nocturne.Core.Models.CoachMarks;
using Nocturne.Infrastructure.Data;
using Nocturne.Infrastructure.Data.Mappers;
using Nocturne.Infrastructure.Data.Services;

namespace Nocturne.API.Services.CoachMarks;

/// <summary>
/// Persists per-user coach mark progression (unseen, seen, dismissed, completed)
/// and manages timestamp bookkeeping for <see cref="CoachMarkState"/> records.
/// </summary>
/// <seealso cref="ICoachMarkService"/>
public class CoachMarkService : ICoachMarkService
{
    private readonly INocturneDbContextFactory _contexts;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly TimeProvider _time;
    private readonly ILogger<CoachMarkService> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="CoachMarkService"/>.
    /// </summary>
    /// <param name="contexts">Opens the context each call reads and writes coach mark states through.</param>
    /// <param name="httpContextAccessor">Accessor for the current HTTP context and authenticated subject.</param>
    /// <param name="timeProvider">Clock that stamps seen and completed times.</param>
    /// <param name="logger">The logger instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when any required parameter is <see langword="null"/>.</exception>
    public CoachMarkService(
        INocturneDbContextFactory contexts,
        IHttpContextAccessor httpContextAccessor,
        TimeProvider timeProvider,
        ILogger<CoachMarkService> logger
    )
    {
        _contexts = contexts ?? throw new ArgumentNullException(nameof(contexts));
        _httpContextAccessor =
            httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        _time = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    private Guid SubjectId => _httpContextAccessor.HttpContext!.GetSubjectId()!.Value;

    /// <inheritdoc />
    public async Task<IReadOnlyList<CoachMarkState>> GetAllAsync(
        CancellationToken cancellationToken = default
    )
    {
        await using var db = await _contexts.CreateAsync(cancellationToken);
        try
        {
            var subjectId = SubjectId;

            _logger.LogDebug("Getting all coach mark states for subject {SubjectId}", subjectId);

            var entities = await db
                .CoachMarkStates.Where(e => e.SubjectId == subjectId)
                .ToListAsync(cancellationToken);

            return entities.Select(CoachMarkStateMapper.ToDomainModel).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting coach mark states");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<CoachMarkState?> GetAsync(
        string markKey,
        CancellationToken cancellationToken = default
    )
    {
        await using var db = await _contexts.CreateAsync(cancellationToken);
        var subjectId = SubjectId;
        var entity = await db.CoachMarkStates.FirstOrDefaultAsync(
            e => e.SubjectId == subjectId && e.MarkKey == markKey,
            cancellationToken
        );
        return entity is null ? null : CoachMarkStateMapper.ToDomainModel(entity);
    }

    /// <inheritdoc />
    public async Task<CoachMarkState> UpsertAsync(
        string markKey,
        string status,
        CancellationToken cancellationToken = default
    )
    {
        await using var db = await _contexts.CreateAsync(cancellationToken);
        try
        {
            var subjectId = SubjectId;

            _logger.LogDebug(
                "Upserting coach mark {MarkKey} to status {Status} for subject {SubjectId}",
                markKey,
                status,
                subjectId
            );

            var entity = await db
                .CoachMarkStates.FirstOrDefaultAsync(
                    e => e.SubjectId == subjectId && e.MarkKey == markKey,
                    cancellationToken
                );

            if (entity is not null)
            {
                ApplyStatus(entity, status);
                await db.SaveChangesAsync(cancellationToken);
                return CoachMarkStateMapper.ToDomainModel(entity);
            }

            var created = new Infrastructure.Data.Entities.CoachMarkStateEntity
            {
                Id = Guid.CreateVersion7(),
                SubjectId = subjectId,
                MarkKey = markKey,
            };
            ApplyStatus(created, status);
            db.CoachMarkStates.Add(created);

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return CoachMarkStateMapper.ToDomainModel(created);
            }
            catch (DbUpdateException)
            {
                // The frontend fires several coach-mark updates in parallel (seen +
                // completed for multiple marks in one tour step), so two requests for
                // the same (subject, mark_key) can both observe "no row" above and race
                // to INSERT. The loser violates the unique index
                // IX_coach_mark_states_subject_id_mark_key. Fold this call into an update
                // against the winning row if one now exists, otherwise rethrow.
                db.Entry(created).State = EntityState.Detached;
                var raced = await db.CoachMarkStates.FirstOrDefaultAsync(
                    e => e.SubjectId == subjectId && e.MarkKey == markKey,
                    cancellationToken
                );
                if (raced is null)
                {
                    throw;
                }

                _logger.LogWarning(
                    "Concurrent coach-mark upsert for {MarkKey}; folding into an update.",
                    markKey
                );
                ApplyStatus(raced, status);
                await db.SaveChangesAsync(cancellationToken);
                return CoachMarkStateMapper.ToDomainModel(raced);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error upserting coach mark {MarkKey} for subject",
                markKey
            );
            throw;
        }
    }

    /// <summary>
    /// Applies a status transition and the associated first-time timestamp bookkeeping
    /// (<see cref="Infrastructure.Data.Entities.CoachMarkStateEntity.SeenAt"/> /
    /// <see cref="Infrastructure.Data.Entities.CoachMarkStateEntity.CompletedAt"/>).
    /// </summary>
    private static void ApplyStatus(Infrastructure.Data.Entities.CoachMarkStateEntity entity, string status)
    {
        entity.Status = status;

        // Set SeenAt on first transition to "seen" (or any later state)
        if (entity.SeenAt is null && status is "seen" or "completed" or "dismissed")
        {
            entity.SeenAt = DateTime.UtcNow;
        }

        // A dismissal restamps CompletedAt so a prompt that returns after a while can be
        // dismissed again; a completion keeps its first time.
        if (status is "dismissed" || (entity.CompletedAt is null && status is "completed"))
        {
            entity.CompletedAt = DateTime.UtcNow;
        }
    }

    /// <inheritdoc />
    public async Task DeleteAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contexts.CreateAsync(cancellationToken);
        var subjectId = SubjectId;

        _logger.LogDebug("Deleting all coach mark states for subject {SubjectId}", subjectId);

        await db.CoachMarkStates
            .Where(e => e.SubjectId == subjectId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
