
using core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Persistence;
using Microsoft.EntityFrameworkCore.Storage;
using Persistence.Repositories;

namespace Infrastructure.Persistence.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _context;
        private readonly Dictionary<Type, object> _repositories = new();
        private IDbContextTransaction? _currentTransaction;


        private IAddressRepository? _addressRepository;
        private IUserPhoneRepository? _userPhoneRepository;
        private IWalletRepository? _walletRepository;

        public UnitOfWork(AppDbContext context)
        {
            _context = context;
        }

        public IAddressRepository AddressRepository 
            => _addressRepository ??= new AddressRepository(_context);

        public IUserPhoneRepository UserPhoneRepository 
            => _userPhoneRepository ??= new UserPhoneRepository(_context);

        public IWalletRepository WalletRepository
            => _walletRepository ??= new WalletRepository(_context);

        public IBaseRepository<TEntity> Repository<TEntity>() where TEntity : class
        {
            var entityType = typeof(TEntity);

            if (!_repositories.TryGetValue(entityType, out var repository))
            {
                repository = new BaseRepository<TEntity>(_context);
                _repositories.Add(entityType, repository);
            }

            return (IBaseRepository<TEntity>)repository;
        }

        public void Dispose()
        {
            _currentTransaction?.Dispose();
            _context.Dispose();
        }

        public async Task<int> CompleteAsync(CancellationToken cts)
        {
            return await _context.SaveChangesAsync(cts);
        }

        public async Task ExecuteInTransactionAsync(
            Func<CancellationToken, Task> operation,
            CancellationToken cts)
        {
            await ExecuteInTransactionAsync(async token =>
            {
                await operation(token);
                return true;
            }, cts);
        }

        public async Task<T> ExecuteInTransactionAsync<T>(
            Func<CancellationToken, Task<T>> operation,
            CancellationToken cts)
        {
            var ownsTransaction = _currentTransaction is null;

            if (ownsTransaction)
            {
                _currentTransaction = await _context.Database.BeginTransactionAsync(cts);
            }

            try
            {
                var result = await operation(cts);

                if (ownsTransaction)
                    await CommitTransactionAsync(cts);

                return result;
            }
            catch
            {
                if (ownsTransaction)
                    await RollbackTransactionAsync(cts);

                throw;
            }
        }

        private async Task CommitTransactionAsync(CancellationToken cts)
        {
            if (_currentTransaction is null)
                return;

            try
            {
                await _currentTransaction.CommitAsync(cts);
            }
            finally
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }

        private async Task RollbackTransactionAsync(CancellationToken cts)
        {
            if (_currentTransaction is null)
                return;

            try
            {
                await _currentTransaction.RollbackAsync(cts);
            }
            finally
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }
    }
}
