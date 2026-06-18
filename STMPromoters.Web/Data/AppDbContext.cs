using Microsoft.EntityFrameworkCore;
using STMPromoters.Web.Models;

namespace STMPromoters.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<PropertyListing> PropertyListings => Set<PropertyListing>();
}
