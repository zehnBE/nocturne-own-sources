using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Nocturne.API.Authorization;
using Nocturne.API.Middleware.Handlers;
using Nocturne.API.Services.Auth;
using Nocturne.Connectors.Core.Utilities;
using Nocturne.Core.Contracts.Auth;
using Nocturne.Core.Contracts.Multitenancy;
using Nocturne.Core.Models.Authorization;
using Nocturne.Core.Models.Identity;
using Nocturne.Infrastructure.Data;
using Nocturne.Infrastructure.Data.Entities;
using Nocturne.Infrastructure.Data.Extensions;

namespace Nocturne.API.Controllers.V4.Provisioning;

/// <summary>
/// Machine-to-machine provisioning for a hosting operator: creates, lists and removes tenants and their
/// owner credentials. Secured by a shared secret (<c>X-Provisioning-Token</c> against
/// <c>Provisioning:Token</c>), not by user sign-in; with no token configured every call is refused.
/// The operator keeps <c>/api/v4/provisioning/*</c> off the public network.
/// </summary>
[ApiController]
[Route("api/v4/provisioning/tenants")]
[Produces("application/json")]
[AllowAnonymous]
[AllowDuringSetup]
public sealed class ProvisioningController : ControllerBase
{
    private readonly ITenantService _tenantService;
    private readonly ISubjectService _subjectService;
    private readonly IDbContextFactory<NocturneDbContext> _dbFactory;
    private readonly ApiSecretGrantCacheService _grantCache;
    private readonly IConfiguration _config;
    private readonly ILogger<ProvisioningController> _logger;

    public ProvisioningController(
        ITenantService tenantService,
        ISubjectService subjectService,
        IDbContextFactory<NocturneDbContext> dbFactory,
        ApiSecretGrantCacheService grantCache,
        IConfiguration config,
        ILogger<ProvisioningController> logger)
    {
        _tenantService = tenantService;
        _subjectService = subjectService;
        _dbFactory = dbFactory;
        _grantCache = grantCache;
        _config = config;
        _logger = logger;
    }

    // POST api/v4/provisioning/tenants   body: { "slug": "...", "displayName": "..." }
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ProvisionTenantRequest request, CancellationToken ct)
    {
        if (!IsAuthorized())
            return Unauthorized();
        if (request is null || string.IsNullOrWhiteSpace(request.Slug))
            return BadRequest(new { error = "slug required" });

        // Idempotent: taken/invalid slug -> 409 (caller treats "already exists" as OK).
        var validation = await _tenantService.ValidateSlugAsync(request.Slug, ct);
        if (!validation.IsValid)
        {
            _logger.LogInformation("Provisioning: slug {Slug} not available ({Message})", request.Slug, validation.Message);
            return Conflict(new { slug = request.Slug, message = validation.Message, alreadyExisted = true });
        }

        var displayName = string.IsNullOrWhiteSpace(request.DisplayName) ? request.Slug : request.DisplayName!;
        var created = await _tenantService.CreateWithoutOwnerAsync(request.Slug, displayName, ct);
        _logger.LogInformation("Provisioning: tenant {Slug} created ({Id})", created.Slug, created.Id);
        return StatusCode(StatusCodes.Status201Created, new { id = created.Id, slug = created.Slug });
    }

    // POST api/v4/provisioning/tenants/owner
    // body: { "slug","ownerSub","ownerEmail","ownerName","apiSecret" }
    //
    // The owner subject is the identity of the first configured OIDC provider (provider id, sub, issuer), so the
    // owner's first sign-in finds it instead of making a second subject. A given apiSecret becomes a migrated
    // direct grant (SHA-1 legacy hash), so uploaders keep working without new settings. Idempotent.
    [HttpPost("owner")]
    public async Task<IActionResult> ProvisionOwner(
        [FromBody] ProvisionOwnerRequest request, [FromServices] ITenantRepository tenants, CancellationToken ct)
    {
        if (!IsAuthorized())
            return Unauthorized();
        if (request is null || string.IsNullOrWhiteSpace(request.Slug) || string.IsNullOrWhiteSpace(request.OwnerSub))
            return BadRequest(new { error = "slug and ownerSub required" });

        var tenant = await _tenantService.GetBySlugAsync(request.Slug, ct);
        if (tenant is null)
            return NotFound(new { error = "tenant not found", slug = request.Slug });

        // The provider id is derived from the issuer, as OidcProviderService.SyncConfigProvidersAsync seeds the
        // provider row. A configured "Oidc:Providers:0:Id" is not that id and would break the foreign key on the
        // first identity insert.
        var issuer = _config["Oidc:Providers:0:IssuerUrl"];
        if (string.IsNullOrWhiteSpace(issuer))
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "oidc provider not configured" });
        var providerId = OidcProviderService.CreateDeterministicGuid(issuer);

        // The address comes from the token-authenticated operator, so it counts as verified.
        var subject = await _subjectService.FindOrCreateFromOidcAsync(
            providerId, request.OwnerSub, issuer!, request.OwnerEmail,
            emailVerified: true, name: request.OwnerName);

        await _tenantService.EnsureOwnerAsync(tenant.Id, subject.Id, ct);

        var legacyGrant = false;
        if (!string.IsNullOrWhiteSpace(request.ApiSecret))
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            await db.PinTenantAsync(tenant.Id, ct);

            var already = await db.OAuthGrants
                .AnyAsync(g => g.TenantId == tenant.Id && g.SubjectId == subject.Id
                            && g.GrantType == OAuthGrantTypes.Direct && g.IsMigrated, ct);
            if (!already)
            {
                // Nightscout clients send the SHA-1 of api-secret (lowercase hex).
                var sha1 = Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(request.ApiSecret!)));
                var migratedGrant = OAuthGrantEntity.AdoptedLegacyCredential(
                    subject.Id,
                    "Nightscout (migrated)",
                    new[]
                    {
                        "glucose.readwrite", "treatments.readwrite", "devices.readwrite",
                        "therapy.readwrite", "heartrate.readwrite", "stepcount.readwrite",
                        "sleep.readwrite", "food.readwrite",
                    },
                    legacySecretHash: sha1);
                migratedGrant.TenantId = tenant.Id;
                db.OAuthGrants.Add(migratedGrant);
                await db.SaveChangesAsync(ct);
                legacyGrant = true;
            }
        }

        // The operator brings the data over itself (an import from another site), so the setup wizard has nothing to do:
        // marked done here as the wizard's own completion would (PasskeyController.CompleteOnboarding).
        var onboarded = false;
        if (request.OnboardingComplete == true
            && await tenants.GetAsync(tenant.Id, ct) is { OnboardingCompletedAt: null })
        {
            var now = DateTime.UtcNow;
            onboarded = await tenants.UpdateAsync(
                tenant.Id, new TenantEdit(OnboardingCompletedAt: now, SetupHubEnrolledAt: now), ct);
        }

        _logger.LogInformation(
            "Provisioning: owner {SubjectId} set for tenant {Slug} (legacyGrant={Grant}, onboarded={Onboarded})",
            subject.Id, request.Slug, legacyGrant, onboarded);
        return Ok(new { tenantId = tenant.Id, subjectId = subject.Id, legacyGrant, onboarded });
    }

    // GET api/v4/provisioning/tenants/{slug}: 200 when the tenant exists on this instance, 404 when it does not.
    [HttpGet("{slug}")]
    public async Task<IActionResult> Get(string slug, CancellationToken ct)
    {
        if (!IsAuthorized())
            return Unauthorized();
        if (string.IsNullOrWhiteSpace(slug))
            return BadRequest(new { error = "slug required" });

        var tenant = await _tenantService.GetBySlugAsync(slug, ct);
        if (tenant is null)
            return NotFound(new { slug, exists = false });

        return Ok(new
        {
            id = tenant.Id,
            slug = tenant.Slug,
            displayName = tenant.DisplayName,
            isActive = tenant.IsActive,
            createdAt = tenant.SysCreatedAt,
            exists = true,
        });
    }

    // GET api/v4/provisioning/tenants: every tenant of this instance (slug, isActive, createdAt), so the operator
    // can compare it with its own records.
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        if (!IsAuthorized())
            return Unauthorized();

        var all = await _tenantService.GetAllAsync(ct);
        var tenants = all
            .Select(t => new
            {
                slug = t.Slug,
                isActive = t.IsActive,
                createdAt = t.SysCreatedAt,
            })
            .ToList();

        return Ok(new { count = tenants.Count, tenants });
    }

    // DELETE api/v4/provisioning/tenants/{slug}
    [HttpDelete("{slug}")]
    public async Task<IActionResult> Delete(string slug, CancellationToken ct)
    {
        if (!IsAuthorized())
            return Unauthorized();

        var tenant = await _tenantService.GetBySlugAsync(slug, ct);
        if (tenant is null)
            return NoContent(); // idempotent: already gone

        await _tenantService.DeleteAsync(tenant.Id, ct);
        _logger.LogInformation("Provisioning: tenant {Slug} deleted ({Id})", slug, tenant.Id);
        return NoContent();
    }

    // POST api/v4/provisioning/tenants/{slug}/tokens
    // body: { "kind": "admin" | "follower" }
    //
    // Mints a noc_ direct grant for the tenant's owner: admin gets "*", follower "health.read". The token works as
    // a bearer key (SHA-256) and as a legacy api-secret (SHA-1). The api-secret grant cannot do this itself: it
    // carries data scopes only, and minting needs admin. Earlier grants with the same label are revoked, because a
    // plaintext token cannot be shown twice; the new one is only in this response.
    [HttpPost("{slug}/tokens")]
    public async Task<IActionResult> CreateToken(string slug, [FromBody] ProvisionTokenRequest request, CancellationToken ct)
    {
        if (!IsAuthorized())
            return Unauthorized();
        if (string.IsNullOrWhiteSpace(slug))
            return BadRequest(new { error = "slug required" });

        var kind = (request?.Kind ?? string.Empty).Trim().ToLowerInvariant();
        List<string> requestedScopes;
        string label;
        if (kind == "admin")
        {
            requestedScopes = new List<string> { Scope.FullAccess };
            label = string.IsNullOrWhiteSpace(_config["Provisioning:AdminTokenLabel"])
                ? "admin"
                : _config["Provisioning:AdminTokenLabel"]!;
        }
        else if (kind == "follower")
        {
            requestedScopes = new List<string> { Scope.HealthRead };
            label = "follower";
        }
        else
        {
            return BadRequest(new { error = "kind must be 'admin' or 'follower'" });
        }

        var tenant = await _tenantService.GetBySlugAsync(slug, ct);
        if (tenant is null)
            return NotFound(new { error = "tenant not found", slug });

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.PinTenantAsync(tenant.Id, ct);

        // The grant's scopes decide what the token can do, not the owner's roles, so a follower grant stays
        // read-only. OwnersOf picks the oldest active owner.
        var ownerSubjectId = await db.TenantMembers.AsNoTracking()
            .OwnersOf(tenant.Id)
            .Select(tm => tm.SubjectId)
            .FirstOrDefaultAsync(ct);
        if (ownerSubjectId == Guid.Empty)
            return Conflict(new { error = "tenant has no owner yet", slug });

        var normalizedScopes = Scope.Normalize(requestedScopes).ToList();
        var now = DateTime.UtcNow;

        var existing = await db.OAuthGrants
            .Where(g => g.TenantId == tenant.Id && g.SubjectId == ownerSubjectId
                     && g.GrantType == OAuthGrantTypes.Direct && g.Label == label && g.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var g in existing)
            g.RevokedAt = now;
        // Evict the rotated-away hashes so a lingering positive cache entry can't keep an old token
        // alive past its revocation (bounded by the TTL otherwise).
        foreach (var g in existing)
            _grantCache.Evict(tenant.Id, g.TokenHash, g.LegacySecretHash);

        // Same token shape as DirectGrantController.
        var randomBytes = RandomNumberGenerator.GetBytes(32);
        var plaintextToken = "noc_" + Base64UrlEncode(randomBytes);

        var grant = new OAuthGrantEntity
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenant.Id,
            SubjectId = ownerSubjectId,
            GrantType = OAuthGrantTypes.Direct,
            Scopes = normalizedScopes,
            Label = label,
            TokenHash = HashUtils.Sha256Hex(plaintextToken),
            LegacySecretHash = HashUtils.Sha1Hex(plaintextToken),
            CreatedAt = now,
        };
        db.OAuthGrants.Add(grant);
        await db.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Provisioning: {Kind} token created for tenant {Slug} (grant {GrantId}, {Rotated} earlier revoked)",
            kind, slug, grant.Id, existing.Count);

        return StatusCode(StatusCodes.Status201Created, new
        {
            grantId = grant.Id,
            token = plaintextToken,
            kind,
            label,
            scopes = normalizedScopes,
            rotated = existing.Count,
        });
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private bool IsAuthorized()
    {
        var expected = _config["Provisioning:Token"];
        if (string.IsNullOrEmpty(expected))
        {
            _logger.LogWarning("Provisioning: no Provisioning:Token configured, denying");
            return false;
        }
        var provided = Request.Headers["X-Provisioning-Token"].ToString();
        if (string.IsNullOrEmpty(provided))
            return false;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(provided));
    }
}

public sealed record ProvisionTenantRequest(string Slug, string? DisplayName);

public sealed record ProvisionTokenRequest(string Kind);

public sealed record ProvisionOwnerRequest(
    string Slug,
    string OwnerSub,
    string? OwnerEmail,
    string? OwnerName,
    string? ApiSecret,
    bool? OnboardingComplete = null);
