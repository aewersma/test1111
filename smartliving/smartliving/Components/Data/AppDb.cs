using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace smartliving.Data;

public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> options) : base(options) { }
    public DbSet<Features> Features => Set<Features>();
}

public class Features
{
    [Key]
    public string Geoid { get; set; } = default!;
    public double SafetyScore { get; set; }
    public double WalkScore { get; set; }
    public double EnvironmentScore { get; set; }
    public double Demographics { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}