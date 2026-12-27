namespace API.Contracts
{
    public sealed record CreateAddressRequest(
        string Title,
        string City,
        string Region,
        string Street,
        string? BuildingNumber,
        string? ApartmentNumber,
        string? Notes,
        double? Latitude,
        double? Longitude,
        bool IsDefault);
}
