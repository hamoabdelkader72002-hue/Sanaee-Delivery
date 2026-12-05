using Core.Domain.Entities;
using Core.Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Sanaee.Delivery.UnitTests.Infrastructure;

/// <summary>
/// بيانات أساسية مشتركة بين اختبارات التكامل والتزامن.
/// </summary>
internal static class TestDataSeeder
{
    public static async Task<Category> AddCategoryAsync(
        AppDbContext context,
        int categoryId = 1)
    {
        var category = new Category
        {
            CategoryId = categoryId,
            Name = $"تصنيف اختبار {categoryId}",
            IsActive = true
        };

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        return category;
    }

    public static async Task<User> AddCustomerAsync(
        AppDbContext context,
        int userId = 2,
        decimal walletBalance = 0m)
    {
        var customer = new User
        {
            UserId = userId,
            FirstName = "عميل",
            LastName = "اختبار",
            Email = $"customer{userId}@example.com",
            HashedPassword = "not-used",
            Type = UserType.Customer,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        context.Users.Add(customer);
        context.Wallets.Add(new Wallet(userId));

        await context.SaveChangesAsync();

        if (walletBalance > 0m)
        {
            var wallet = await context.Wallets.SingleAsync(w => w.UserId == userId);
            wallet.Deposit(walletBalance);
            await context.SaveChangesAsync();
        }

        return customer;
    }

    public static async Task<(User User, Provider Provider)> AddVerifiedProviderAsync(
        AppDbContext context,
        int categoryId,
        int providerId = 1,
        int userId = 3)
    {
        var user = new User
        {
            UserId = userId,
            FirstName = "فني",
            LastName = "اختبار",
            Email = $"provider{userId}@example.com",
            HashedPassword = "not-used",
            Type = UserType.Provider,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var nationalNumber = $"1234567890{providerId:0000}";

        var provider = new Provider
        {
            ProviderId = providerId,
            UserId = userId,
            EncryptedNationalNumber = TestSecurity.Encryption().Encrypt(nationalNumber),
            NationalNumberHash = TestSecurity.BlindIndex().Compute(nationalNumber),
            NationalNumberLast4 = nationalNumber[^4..],
            IsAvailable = true
        };

        context.Users.Add(user);
        context.Providers.Add(provider);
        context.Wallets.Add(new Wallet(userId));
        await context.SaveChangesAsync();

        context.ProviderCategories.Add(new ProviderCategory
        {
            ProviderId = providerId,
            CategoryId = categoryId,
            YearsOfExperience = 5
        });

        // اعتماد 3 مستندات يجعل Provider.Verified = true.
        foreach (var type in new[]
                 {
                     DocumentType.NationalId,
                     DocumentType.CriminalRecord,
                     DocumentType.WorkPermit
                 })
        {
            var document = ProviderDocument.Create(
                type,
                $"https://example.test/documents/{providerId}-{type}.pdf",
                providerId);

            document.Accept();
            context.ProviderDocuments.Add(document);
        }

        await context.SaveChangesAsync();

        return (user, provider);
    }

    public static async Task<Address> AddAddressAsync(
        AppDbContext context,
        int userId,
        int addressId = 1)
    {
        var address = new Address
        {
            AddressId = addressId,
            UserId = userId,
            Title = "المنزل",
            City = "القاهرة",
            Region = "مدينة نصر",
            Street = "شارع الاختبار",
            BuildingNumber = "1"
        };

        context.Addresses.Add(address);
        await context.SaveChangesAsync();

        return address;
    }

    public static async Task<Order> AddPendingOrderAsync(
        AppDbContext context,
        User customer,
        Category category,
        Address address)
    {
        var order = new Order
        {
            UserId = customer.UserId,
            CategoryId = category.CategoryId,
            AddressId = address.AddressId,
            ProblemDescription = "طلب اختبار تكامل",
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        context.Orders.Add(order);
        await context.SaveChangesAsync();

        return order;
    }

    public static async Task<(Order Order, Offer Offer)> AddAcceptedOrderAsync(
        AppDbContext context,
        User customer,
        int providerId,
        Category category,
        Address address,
        decimal laborCost = 100m,
        decimal? materialCost = null)
    {
        var order = await AddPendingOrderAsync(context, customer, category, address);

        var offer = Offer.Create(
            order,
            providerId,
            laborCost,
            materialCost,
            "عرض اختبار",
            DateTime.UtcNow.AddDays(1));

        context.Offers.Add(offer);
        await context.SaveChangesAsync();

        offer.Order = order;
        offer.Accept();
        order.AcceptOffer(offer.Id, laborCost + (materialCost ?? 0m));
        await context.SaveChangesAsync();

        return (order, offer);
    }
}
