
using core.Application.Common.Contracts.Persistence;

namespace Core.Application.Common.Contracts.Persistence
{
    public interface IUnitOfWork : IDisposable
    {
        IAddressRepository AddressRepository { get; }
        IUserPhoneRepository UserPhoneRepository { get; }
        IWalletRepository WalletRepository { get; }
        IBaseRepository<TEntity> Repository<TEntity>() where TEntity : class;
        Task<int> CompleteAsync(CancellationToken cts);

        /// <summary>
        /// ينفّذ عدة عمليات حفظ كمعاملة واحدة. إذا كان هناك Transaction مفتوحة
        /// مسبقًا يُستخدم نفسه ولا تُغلق المعاملة الخارجية.
        /// </summary>
        Task ExecuteInTransactionAsync(
            Func<CancellationToken, Task> operation,
            CancellationToken cts);

        Task<T> ExecuteInTransactionAsync<T>(
            Func<CancellationToken, Task<T>> operation,
            CancellationToken cts);
    }
}
