using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using System.IO;

namespace EstateAgency;

public static class Values
{
    public const string Owner = "Собственник", Buyer = "Покупатель", Tenant = "Арендатор";
    public const string Sale = "Продажа", Rent = "Аренда";
    public const string Available = "Доступен", Archived = "В архиве";
    public static readonly string[] Roles = [Owner, Buyer, Tenant];
    public static readonly string[] Operations = [Sale, Rent];
    public static readonly string[] Types = ["Квартира", "Комната", "Дом", "Участок", "Коммерческая недвижимость"];
    public static readonly string[] PropertyStates = [Available, Archived];
}

public class Client
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Role { get; set; } = "";
    public string? Note { get; set; }
    public bool Archived { get; set; }
    public string ArchiveLabel => Archived ? Values.Archived : "Активен";
}

public class Property
{
    public int Id { get; set; }
    public string Type { get; set; } = "";
    public string Operation { get; set; } = "";
    public string District { get; set; } = "";
    public string Address { get; set; } = "";
    public decimal Area { get; set; }
    public decimal Price { get; set; }
    public string Status { get; set; } = Values.Available;
    public string? StatusBeforeArchive { get; set; }
    public int OwnerId { get; set; }
    public Client Owner { get; set; } = null!;
}

public sealed class AgencyDb(string? databasePath = null) : DbContext
{
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EstateAgencyStudy", "agency.db");

    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Property> Properties => Set<Property>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var connection = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath ?? DefaultPath,
            ForeignKeys = true
        };
        options.UseSqlite(connection.ToString());
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        foreach (var foreignKey in model.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
