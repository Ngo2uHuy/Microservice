using System;
using System.Threading;
using System.Threading.Tasks;

namespace SharedKernel
{
    /// <summary>
    /// Unit of Work Interface.
    /// [Pattern] Unit of Work Pattern: groups operations that need to be within a single transaction.
    /// </summary>
    public interface IUnitOfWork : IDisposable
    {
        /// <summary>
        /// Saves all pending changes to the database.
        /// Expected to also dispatch Domain events after successfully committing data.
        /// </summary>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
