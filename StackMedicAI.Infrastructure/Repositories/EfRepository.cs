using Microsoft.EntityFrameworkCore;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Infrastructure.Persistence;
namespace StackMedicAI.Infrastructure.Repositories;
public class EfRepository<T>(AppDbContext db):IRepository<T> where T:class
{
    protected AppDbContext Context => db;
    public async Task<T?> GetAsync(Guid id,CancellationToken ct=default)=>await db.Set<T>().FindAsync(new object[]{id},ct);
    public Task<List<T>> ListAsync(CancellationToken ct=default)=>db.Set<T>().AsNoTracking().ToListAsync(ct);
    public async Task AddAsync(T entity,CancellationToken ct=default){db.Add(entity);await db.SaveChangesAsync(ct);} 
    public async Task UpdateAsync(T entity,CancellationToken ct=default){db.Update(entity);await db.SaveChangesAsync(ct);}
    public async Task DeleteAsync(T entity,CancellationToken ct=default){db.Remove(entity);await db.SaveChangesAsync(ct);}
}
