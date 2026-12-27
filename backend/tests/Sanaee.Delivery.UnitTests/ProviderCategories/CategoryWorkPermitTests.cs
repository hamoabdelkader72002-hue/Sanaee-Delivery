using Core.Application.Common.Exceptions;
using Core.Application.Features.Offers.Commands.CreateOffer;
using Core.Application.Features.Offers.Dtos;
using Core.Application.Features.ProviderCategories.Commands.CreateProviderCategory;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.ProviderCategories;

/// <summary>
/// تصريح العمل الخاص بالتصنيف: التصنيف الجديد يُضاف فورًا بحالة Pending،
/// ولا يُسمح بتقديم عروض عليه حتى تعتمد الإدارة التصريح.
/// </summary>
public sealed class CategoryWorkPermitTests
{
    [Fact]
    public async Task NewCategory_WithoutApprovedPermit_BlocksOffers_UntilAdminApproves()
    {
        await using var database = await TestDatabase.CreateAsync();

        var existingCategory = await TestDataSeeder.AddCategoryAsync(database.Context, 1);
        var newCategory = await TestDataSeeder.AddCategoryAsync(database.Context, 2);

        var customer = await TestDataSeeder.AddCustomerAsync(database.Context, walletBalance: 500m);
        var (_, provider) = await TestDataSeeder.AddVerifiedProviderAsync(
            database.Context,
            existingCategory.CategoryId);

        var address = await TestDataSeeder.AddAddressAsync(database.Context, customer.UserId);
        var order = await TestDataSeeder.AddPendingOrderAsync(
            database.Context,
            customer,
            newCategory,
            address);

        var categoryHandler = new CreateProviderCategoryCommandHandler(
            database.UnitOfWork,
            new TestCurrentUserService
            {
                UserIdValue = provider.UserId,
                ProviderId = provider.ProviderId,
                Role = nameof(UserType.Provider)
            });
        var providerCategoryId = await categoryHandler.Handle(
            new CreateProviderCategoryCommand(
                YearsOfExperience: 5,
                ProviderId: provider.ProviderId,
                CategoryId: newCategory.CategoryId,
                DocumentUrl: "https://example.test/documents/category-permit.pdf"),
            CancellationToken.None);

        Assert.True(providerCategoryId > 0);

        database.Context.ChangeTracker.Clear();

        var offerHandler = new CreateOfferCommandHandler(
            database.UnitOfWork,
            new TestCurrentUserService
            {
                UserIdValue = provider.UserId,
                ProviderId = provider.ProviderId,
                Role = nameof(UserType.Provider)
            });

        var exception = await Assert.ThrowsAsync<BadRequestException>(() =>
            offerHandler.Handle(
                new CreateOfferCommand(new CreateOfferDto
                {
                    orderId = order.Id,
                    notes = "عرض قبل اعتماد التصريح",
                    laborCost = 150m,
                    arrivalTime = DateTime.UtcNow.AddDays(1),
                    materialCost = 25m
                }),
                CancellationToken.None));

        Assert.Equal("CATEGORY_WORK_PERMIT_REQUIRED", exception.Code);

        // اعتماد الإدارة لتصريح العمل الخاص بالتصنيف يفتح استقبال العروض.
        var permit = await database.Context.ProviderDocuments
            .SingleAsync(d =>
                d.ProviderId == provider.ProviderId &&
                d.Type == DocumentType.WorkPermit &&
                d.CategoryId == newCategory.CategoryId);

        permit.Accept();
        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();

        var offerId = await offerHandler.Handle(
            new CreateOfferCommand(new CreateOfferDto
            {
                orderId = order.Id,
                notes = "عرض بعد اعتماد التصريح",
                laborCost = 150m,
                arrivalTime = DateTime.UtcNow.AddDays(1),
                materialCost = 25m
            }),
            CancellationToken.None);

        Assert.True(offerId > 0);
    }

    [Fact]
    public async Task ExistingCategory_WithoutCategoryPermit_UsesApprovedGeneralWorkPermit()
    {
        await using var database = await TestDatabase.CreateAsync();

        var category = await TestDataSeeder.AddCategoryAsync(database.Context, 1);
        var customer = await TestDataSeeder.AddCustomerAsync(database.Context, walletBalance: 500m);
        var (_, provider) = await TestDataSeeder.AddVerifiedProviderAsync(
            database.Context,
            category.CategoryId);

        var address = await TestDataSeeder.AddAddressAsync(database.Context, customer.UserId);
        var order = await TestDataSeeder.AddPendingOrderAsync(
            database.Context,
            customer,
            category,
            address);

        var offerHandler = new CreateOfferCommandHandler(
            database.UnitOfWork,
            new TestCurrentUserService
            {
                UserIdValue = provider.UserId,
                ProviderId = provider.ProviderId,
                Role = nameof(UserType.Provider)
            });

        var offerId = await offerHandler.Handle(
            new CreateOfferCommand(new CreateOfferDto
            {
                orderId = order.Id,
                notes = "عرض على تصنيف قديم",
                laborCost = 100m,
                arrivalTime = DateTime.UtcNow.AddDays(1),
                materialCost = null
            }),
            CancellationToken.None);

        Assert.True(offerId > 0);
    }
}
