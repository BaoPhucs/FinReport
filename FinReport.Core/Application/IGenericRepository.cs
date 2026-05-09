using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.Application
{
    public interface IGenericRepository<T, TKey> where T : class
    {
        Task<T?> FindAsync(TKey id);

        IQueryable<T> GetAll();
        IQueryable<T> Get(Expression<Func<T, bool>> where);
        IQueryable<T> Get(Expression<Func<T, bool>> where, Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null);

        Task<T?> GetByIdAsync(Guid id);
        Task AddRangeAsync(IEnumerable<T> entities);


        Task AddAsync(T entity);
        void Update(T entity);
        void Delete(T entity);

        Task<bool> Remove(TKey id);
        void Remove(T entity);
        Task RemoveRangeAsync(Expression<Func<T, bool>> where);
        void Remove(IEnumerable<T> list);

        Task<bool> CheckExist(Expression<Func<T, bool>> where);
        // Sau này thêm GetPagedList...
    }
}
