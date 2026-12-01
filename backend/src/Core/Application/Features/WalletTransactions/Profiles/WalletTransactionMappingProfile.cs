using AutoMapper;
using Core.Application.Features.WalletTransactions.Dtos;
using Core.Domain.Entities;


namespace Core.Application.Features.WalletTransactions.Profiles
{
    public class WalletTransactionMappingProfile : Profile
    {
        public WalletTransactionMappingProfile()
        {
            CreateMap<WalletTransaction, GetWalletTransactionDto>();
        }
    }
}
