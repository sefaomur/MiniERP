using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedDefaultTaxForExistingTenants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                INSERT INTO TaxDefinitions
                    (Id, TenantId, Name, Code, CalculationType, DefaultValue,
                     Applicability, IsDefault, IsActive, CreatedAt, UpdatedAt)
                SELECT NEWID(), u.TenantId, N'KDV', N'KDV', 1, 20,
                       3, 1, 1, SYSUTCDATETIME(), NULL
                FROM Users u
                GROUP BY u.TenantId
                HAVING NOT EXISTS (
                    SELECT 1 FROM TaxDefinitions td
                    WHERE td.TenantId = u.TenantId AND td.Code = N'KDV'
                );
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
