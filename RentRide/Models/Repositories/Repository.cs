using Microsoft.EntityFrameworkCore;
using RentRide.Data;

namespace RentRide.Models.Repositories;

public class Repository<T> : IRepository<T> where T : class
{
    protected readonly RentRideContext Context;
    protected readonly DbSet<T> Entities;

    public Repository(RentRideContext context)
    {
        Context = context;
        Entities = context.Set<T>();
    }

    public virtual Task<List<T>> GetAllAsync()
    {
        return Entities.AsNoTracking().ToListAsync();
    }

    public virtual async Task<T?> GetByIdAsync(int id)
    {
        return await Entities.FindAsync(id);
    }

    public virtual async Task AddAsync(T entity)
    {
        await Entities.AddAsync(entity);
        await Context.SaveChangesAsync();
    }

    public virtual async Task UpdateAsync(T entity)
    {
        Entities.Update(entity);
        await Context.SaveChangesAsync();
    }

    public virtual async Task DeleteAsync(T entity)
    {
        Entities.Remove(entity);
        await Context.SaveChangesAsync();
    }
}
