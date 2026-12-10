using Moq;
using VulnTracker.Application.Interfaces;
using VulnTracker.Application.Services;
using VulnTracker.Domain.Entities;
using VulnTracker.Domain.Enums;
using Xunit;

namespace VulnTracker.Tests.WhiteBox;

[Trait("Technique", "WhiteBox")]
public class FindingServiceUpdateTests
{
    private readonly Mock<IFindingRepository> _repo = new();
    private readonly Mock<IAuditRepository> _audit = new();
    private readonly FindingService _service;

    public FindingServiceUpdateTests()
    {
        var sla = new SlaService(Mock.Of<ISlaRepository>(), Mock.Of<IAuditRepository>());
        _service = new FindingService(_repo.Object, _audit.Object, sla);
    }

    private static Finding ExistingFinding() => new()
    {
        Title = "Old title",
        Description = "Old description",
        Severity = Severity.Low,
        Status = FindingStatus.New
    };

    private void VerifyNothingSaved()
    {
        _audit.Verify(a => a.AddAsync(It.IsAny<AuditEntry>(), It.IsAny<CancellationToken>()), Times.Never);
        _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task NothingProvided_ChangesNothing()
    {
        var finding = ExistingFinding();

        await _service.UpdateAsync(finding, null, null, null, null, "tester", default);

        Assert.Equal("Old title", finding.Title);
        VerifyNothingSaved();
    }

    [Fact]
    public async Task SameValuesProvided_ChangesNothing()
    {
        var finding = ExistingFinding();

        await _service.UpdateAsync(finding, "Old title", "Old description",
            FindingStatus.New, Severity.Low, "tester", default);

        VerifyNothingSaved();
    }

    [Fact]
    public async Task AllFieldsChanged_UpdatesFindingAndWritesOneAuditEntry()
    {
        var finding = ExistingFinding();

        await _service.UpdateAsync(finding, "New title", "New description",
            FindingStatus.Triaged, Severity.High, "tester", default);

        Assert.Equal("New title", finding.Title);
        Assert.Equal("New description", finding.Description);
        Assert.Equal(FindingStatus.Triaged, finding.Status);
        Assert.Equal(Severity.High, finding.Severity);
        _audit.Verify(a => a.AddAsync(
            It.Is<AuditEntry>(e => e.Action == "finding.updated" && e.Details.Contains("status New -> Triaged")),
            It.IsAny<CancellationToken>()), Times.Once);
        _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
