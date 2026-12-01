using ClinicSpace.Application.Abstractions;
using ClinicSpace.Application.Common;
using ClinicSpace.Application.Requests;
using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Domain.Users;

namespace ClinicSpace.UnitTests.TestDoubles;

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>Deterministic, fast stand-in for PBKDF2 hashing.</summary>
internal sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(User user, string password) => $"HASH::{password}";

    public PasswordCheckResult Verify(User user, string hashedPassword, string providedPassword) =>
        hashedPassword == $"HASH::{providedPassword}" ? PasswordCheckResult.Success : PasswordCheckResult.Failed;
}

internal sealed class CapturingEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];
    public bool Fail { get; set; }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (Fail)
        {
            throw new InvalidOperationException("SMTP server unavailable");
        }

        Sent.Add(message);
        return Task.CompletedTask;
    }
}

/// <summary>A minimal in-memory data store implementing the repository and unit-of-work abstractions.</summary>
internal sealed class InMemoryData : IUserRepository, ILocationRepository, IClinicalSpaceRequestRepository, IUnitOfWork
{
    private int _nextRequestId = 1;

    public List<User> Users { get; } = [];
    public List<Region> Regions { get; } = [];
    public List<ClinicalSpaceRequest> Requests { get; } = [];
    public int SaveCount { get; private set; }
    public bool ThrowConcurrencyOnSave { get; set; }

    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Id == id));

    public Task<User?> GetByNormalisedEmailAsync(string normalisedEmail, CancellationToken cancellationToken) =>
        Task.FromResult(Users.FirstOrDefault(u => u.NormalisedEmail == normalisedEmail));

    Task<bool> IUserRepository.AnyAsync(CancellationToken cancellationToken) => Task.FromResult(Users.Count > 0);

    public void Add(User user) => Users.Add(user);

    public Task<IReadOnlyList<Region>> GetHierarchyAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Region>>(Regions);

    public Task<Building?> GetBuildingAsync(int buildingId, CancellationToken cancellationToken) =>
        Task.FromResult(Regions.SelectMany(r => r.Sites).SelectMany(s => s.Buildings).FirstOrDefault(b => b.Id == buildingId));

    Task<bool> ILocationRepository.AnyAsync(CancellationToken cancellationToken) => Task.FromResult(Regions.Count > 0);

    public void AddRegion(Region region) => Regions.Add(region);

    Task<ClinicalSpaceRequest?> IClinicalSpaceRequestRepository.GetByIdAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Requests.FirstOrDefault(r => r.Id == id));

    public Task<IReadOnlyList<ClinicalSpaceRequest>> ListForRequesterAsync(int requesterId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ClinicalSpaceRequest>>(Requests.Where(r => r.RequesterId == requesterId).OrderByDescending(r => r.CreatedAtUtc).ToList());

    public Task<PagedResult<ClinicalSpaceRequest>> SearchAsync(RequestSearchCriteria criteria, CancellationToken cancellationToken)
    {
        var items = Requests.Where(r => criteria.Status is null || r.Status == criteria.Status).ToList();
        return Task.FromResult(new PagedResult<ClinicalSpaceRequest>(
            items.Skip((criteria.Page - 1) * criteria.PageSize).Take(criteria.PageSize).ToList(),
            criteria.Page, criteria.PageSize, items.Count));
    }

    Task<bool> IClinicalSpaceRequestRepository.AnyAsync(CancellationToken cancellationToken) => Task.FromResult(Requests.Count > 0);

    public void Add(ClinicalSpaceRequest request) => Requests.Add(request);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (ThrowConcurrencyOnSave)
        {
            throw new ConcurrencyConflictException("Changed by someone else.");
        }

        foreach (var request in Requests.Where(r => r.Id == 0))
        {
            request.WithId(_nextRequestId++);
        }

        SaveCount++;
        return Task.CompletedTask;
    }
}
