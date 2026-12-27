namespace SanaeeProvider.Services;

/// <summary>نموذج طلب POST /api/auth/register/provider.</summary>
public sealed class ProviderRegistrationRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string OtpCode { get; set; } = string.Empty;
    public string NationalNumber { get; set; } = string.Empty;
    public List<ProviderDocumentRegistrationDto> ProviderDocuments { get; set; } = new();
    public List<ProviderCategoryRegistrationDto> ProviderCategories { get; set; } = new();
    public RegistrationAddress? Address { get; set; }
}

public sealed class ProviderDocumentRegistrationDto
{
    /// <summary>NationalId | CriminalRecord | WorkPermit</summary>
    public string Type { get; set; } = string.Empty;
    public string DocumentUrl { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
}

public sealed class ProviderCategoryRegistrationDto
{
    public int YearsOfExperience { get; set; }
    public int CategoryId { get; set; }
}

public sealed class RegistrationAddress
{
    public string? Title { get; set; }
    public string? City { get; set; }
    public string? Region { get; set; }
    public string? Street { get; set; }
    public string? BuildingNumber { get; set; }
    public string? ApartmentNumber { get; set; }
    public string? Notes { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public sealed class RegisterResult
{
    public int Id { get; set; }
    public string? Message { get; set; }
}

public sealed class MessageResult
{
    public string? Message { get; set; }
}