using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EstateAgency;

[DbContext(typeof(AgencyDb))]
[Migration("20261201000100_Catalog")]
public sealed class CreateCatalog : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        migration.Sql("""
            CREATE TABLE Clients (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Phone TEXT NOT NULL,
                Role TEXT NOT NULL,
                Note TEXT,
                Archived INTEGER NOT NULL
            );

            CREATE TABLE Properties (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Type TEXT NOT NULL,
                Operation TEXT NOT NULL,
                District TEXT NOT NULL,
                Address TEXT NOT NULL,
                Area TEXT NOT NULL,
                Price TEXT NOT NULL,
                Status TEXT NOT NULL,
                StatusBeforeArchive TEXT,
                OwnerId INTEGER NOT NULL REFERENCES Clients(Id) ON DELETE RESTRICT
            );

            CREATE INDEX IX_Properties_OwnerId ON Properties(OwnerId);
            """);
    }

    protected override void Down(MigrationBuilder migration)
    {
        migration.Sql("DROP TABLE Properties; DROP TABLE Clients;");
    }
}
