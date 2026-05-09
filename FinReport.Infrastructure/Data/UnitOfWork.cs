using FinReport.Core.Application;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Infrastructure.Data
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly FinReportContext _context;
        private Hashtable _repositories;
        private IDbContextTransaction _transaction;

        public UnitOfWork(FinReportContext context)
        {
            _context = context;
        }

        public async Task<bool> SaveChangesAsync() => await _context.SaveChangesAsync() > 0;

        public async Task BeginTransactionAsync()
            => _transaction = await _context.Database.BeginTransactionAsync();

        public async Task CommitTransactionAsync()
        {
            try { await _transaction.CommitAsync(); }
            finally { _transaction.Dispose(); }
        }

        public async Task RollbackTransactionAsync()
        {
            try { await _transaction.RollbackAsync(); }
            finally { _transaction.Dispose(); }
        }

        public void Dispose() => _context.Dispose();
    }
}
