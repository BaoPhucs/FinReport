using FinReport.Core.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Infrastructure.Data
{
    public class BaseRepository<T, TKey> : IGenericRepository<T, TKey> where T : class
    {
        protected readonly FinReportContext _context;
        protected readonly DbSet<T> _dbSet;

        public BaseRepository(FinReportContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        #region Query
        public async Task<T?> GetByIdAsync(TKey id) => await _dbSet.FindAsync(id);

        public IQueryable<T> GetAll() => _dbSet.AsQueryable();

        public IQueryable<T> Get(Expression<Func<T, bool>> where) => _dbSet.Where(where);

        public IQueryable<T> Get(Expression<Func<T, bool>> where, Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null)
        {
            IQueryable<T> query = _dbSet;
            if (include != null)
            {
                query = include(query);
            }
            return query.Where(where);
        }

        public async Task<bool> CheckExist(Expression<Func<T, bool>> where)
            => await _dbSet.AnyAsync(where);
        #endregion

        #region Command
        public async Task AddAsync(T entity) => await _dbSet.AddAsync(entity);

        public async Task AddRangeAsync(IEnumerable<T> entities) => await _dbSet.AddRangeAsync(entities);

        public void Update(T entity)
        {
            _dbSet.Attach(entity);
            _context.Entry(entity).State = EntityState.Modified;
        }

        public void Delete(T entity) => _dbSet.Remove(entity);
        public void Remove(T entity) => _dbSet.Remove(entity);
        public void Remove(IEnumerable<T> list) => _dbSet.RemoveRange(list);

        public async Task<bool> Remove(TKey id)
        {
            var entity = await GetByIdAsync(id);
            if (entity == null) return false;
            _dbSet.Remove(entity);
            return true;
        }

        public async Task RemoveRangeAsync(Expression<Func<T, bool>> where)
        {
            var entities = await _dbSet.Where(where).ToListAsync();
            _dbSet.RemoveRange(entities);
        }

        public virtual async Task<T?> FindAsync(TKey id)
        {
            return await _dbSet.FindAsync(id);
        }

        public async Task<T?> GetByIdAsync(Guid id) 
        {
            return await _dbSet.FindAsync(id);
        }
        #endregion
    }
}
