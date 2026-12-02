using Core.Application.Common.Exceptions;
using Core.Application.Features.ProviderCategories.Commands.CreateProviderCategory;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.ProviderCategories;

/// <summary>
/// إضافة التصنيف محدودة بالمزوّد الموثّق: المستندات الثلاثة (رقم قومي + فيش + تصريح عمل)
/// يجب أن تكون معتمدة جميعها قبل السماح بإضافة أي تصنيف.
/// </summary>
public sealed class CreateProviderCategoryTests
{
    [Fact]
    public async Task AddCategory_ForUnverifiedProvider_IsRejected_AndNoRowAdded()
    {
        await using var database = await TestDatabase.CreateAsync();

        var category = await TestDataSeeder.AddCategoryAsync(database.Context, 1);
        var newCategory = await TestDataSeeder.AddCategoryAsync(database.Context, 2);

        var user = new User
        {
            UserId = 60,
            FirstName = "فني",
            LastName = "غير موثّق",
            Email = "unverified.category@example.com",
            Password = "not-used",
            Type = UserType.Provider,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var provider = new Provider
        {
            ProviderId = 60,
            UserId = user.UserId,
            NationalNumber = "12345678901234",
            IsAvailable = false
        };

        database.Context.Users.Add(user);
        database.Context.Providers.Add(provider);
        await database.Context.SaveChangesAsync();

        var handler = new CreateProviderCategoryCommandHandler(database.UnitOfWork);

        var exception = await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(
                new CreateProviderCategoryCommand(
                    YearsOfExperience: 3,
                    ProviderId: provider.ProviderId,
                    CategoryId: newCategory.CategoryId),
                CancellationToken.None));

        Assert.Equal("PROVIDER_NOT_VERIFIED", exception.Code);
        Assert.False(await database.Context.ProviderCategories
            .AnyAsync(pc => pc.ProviderId == provider.ProviderId && pc.CategoryId == newCategory.CategoryId));
    }

    [Fact]
    public async Task AddCategory_ForVerifiedProvider_Succeeds()
    {
        await using var database = await TestDatabase.CreateAsync();

        var category = await TestDataSeeder.AddCategoryAsync(database.Context, 1);
        var newCategory = await TestDataSeeder.AddCategoryAsync(database.Context, 2);
        var (_, provider) = await TestDataSeeder.AddVerifiedProviderAsync(
            database.Context,
            category.CategoryId);

        var handler = new CreateProviderCategoryCommandHandler(database.UnitOfWork);

        var id = await handler.Handle(
            new CreateProviderCategoryCommand(
                YearsOfExperience: 4,
                ProviderId: provider.ProviderId,
                CategoryId: newCategory.CategoryId),
            CancellationToken.None);

        Assert.True(id > 0);
        Assert.True(await database.Context.ProviderCategories
            .AnyAsync(pc => pc.ProviderId == provider.ProviderId && pc.CategoryId == newCategory.CategoryId));
    }
}