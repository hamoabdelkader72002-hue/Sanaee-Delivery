using Core.Application.Common.Services;
using Core.Application.Features.ProviderDocuments.Commands.ReUploadDocument;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.ProviderDocuments;

public sealed class ProviderDocumentReUploadTests
{
    [Fact]
    public void ReUpload_FromRejected_ResetsStatusToPending()
    {
        var document = ProviderDocument.Create(
            DocumentType.NationalId,
            "https://example.com/old.pdf",
            providerId: 1);

        document.Reject();
        document.ReUpload(" https://example.com/new.pdf ");

        Assert.Equal(DocumentStatus.Pending, document.Status);
        Assert.Equal("https://example.com/new.pdf", document.DocumentUrl);
    }

    [Fact]
    public void ReUpload_ForApprovedDocument_IsRejected()
    {
        var document = ProviderDocument.Create(
            DocumentType.NationalId,
            "https://example.com/approved.pdf",
            providerId: 1);

        document.Accept();

        Assert.Throws<DomainException>(() =>
            document.ReUpload("https://example.com/new.pdf"));
    }

    [Fact]
    public async Task Handler_ReUploadsRejectedDocument_AndSyncsApplicationHistory()
    {
        await using var database = await TestDatabase.CreateAsync();

        var providerUser = new User
        {
            UserId = 700,
            FirstName = "Provider",
            LastName = "Test",
            Email = "reupload.provider@example.com",
            HashedPassword = "not-used",
            Type = UserType.Provider,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var provider = new Provider
        {
            ProviderId = 701,
            UserId = providerUser.UserId,
            EncryptedNationalNumber = "70000000000001",
            IsAvailable = true
        };

        var document = ProviderDocument.Create(
            DocumentType.NationalId,
            "https://example.com/rejected.pdf",
            provider.ProviderId);

        document.Reject();

        database.Context.Users.Add(providerUser);
        database.Context.Providers.Add(provider);
        database.Context.ProviderDocuments.Add(document);
        await database.Context.SaveChangesAsync();

        var workflow = new ProviderApplicationWorkflowService(database.UnitOfWork);
        var handler = new ReUploadDocumentCommandHandler(
            database.UnitOfWork,
            workflow,
            new TestCurrentUserService
            {
                UserIdValue = providerUser.UserId,
                ProviderId = provider.ProviderId,
                Role = nameof(UserType.Provider)
            });

        var result = await handler.Handle(
            new ReUploadDocumentCommand(
                DocumentId: document.DocumentId,
                ProviderId: provider.ProviderId,
                DocumentUrl: "https://example.com/corrected.pdf"),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var updated = await database.Context.ProviderDocuments
            .SingleAsync(d => d.DocumentId == result);

        var history = await database.Context.ApplicationHistories
            .SingleAsync(h => h.ProviderId == provider.ProviderId);

        var audit = await database.Context.AuditLogs
            .SingleAsync(log =>
                log.EntityName == EntityName.ProviderDocument &&
                log.EntityId == result);

        Assert.Equal(DocumentStatus.Pending, updated.Status);
        Assert.Equal("https://example.com/corrected.pdf", updated.DocumentUrl);
        Assert.Equal(providerUser.UserId, updated.ChangedBy);
        Assert.Equal(ApplicationStatus.ActionRequired, history.Status);
        Assert.Equal(providerUser.UserId, history.ChangedBy);
        Assert.Equal(ActionType.Update, audit.Action);
        Assert.Equal(providerUser.UserId, audit.PerformedById);
    }
}
