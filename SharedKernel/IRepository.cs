using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SharedKernel
{
    /// <summary>
    /// Generic Repository Interface pattern.
    /// [SOLID] Interface Segregation Principle: Keeps basic CRUD distinct.
    /// [Pattern] Repository Pattern: Abstracts data access from business logic.
    /// </summary>
    public interface IRepository<TEntity, TId> where TEntity : BaseEntity<TId>
    {
        Task<TEntity?> GetByIdAsync(TId id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default);
        void Update(TEntity entity);
        void Delete(TEntity entity);
    }
}
