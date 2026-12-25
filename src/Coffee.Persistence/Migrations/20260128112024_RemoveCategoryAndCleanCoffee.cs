using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Coffee.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCategoryAndCleanCoffee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // MySQL commits each DDL statement independently. A previous run may
            // have removed CategoryId before failing to add CreatedAt, without
            // recording this migration in __EFMigrationsHistory. Guard each step
            // so that the same migration can resume without dropping Coffees.
            // The short-lived routine avoids connection-string user variables.
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS `__coffee_remove_category_20260128`;", suppressTransaction: true);
            migrationBuilder.Sql("""
                CREATE PROCEDURE `__coffee_remove_category_20260128`()
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM information_schema.TABLE_CONSTRAINTS
                        WHERE CONSTRAINT_SCHEMA = DATABASE() AND TABLE_NAME = 'Coffees'
                          AND CONSTRAINT_NAME = 'FK_Coffees_Categories_CategoryId'
                          AND CONSTRAINT_TYPE = 'FOREIGN KEY'
                    ) THEN
                        ALTER TABLE `Coffees` DROP FOREIGN KEY `FK_Coffees_Categories_CategoryId`;
                    END IF;

                    IF EXISTS (
                        SELECT 1 FROM information_schema.TABLES
                        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Categories'
                    ) THEN
                        DROP TABLE `Categories`;
                    END IF;

                    IF EXISTS (
                        SELECT 1 FROM information_schema.STATISTICS
                        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Coffees'
                          AND INDEX_NAME = 'IX_Coffees_CategoryId'
                    ) THEN
                        ALTER TABLE `Coffees` DROP INDEX `IX_Coffees_CategoryId`;
                    END IF;

                    IF EXISTS (
                        SELECT 1 FROM information_schema.COLUMNS
                        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Coffees'
                          AND COLUMN_NAME = 'CategoryId'
                    ) THEN
                        ALTER TABLE `Coffees` DROP COLUMN `CategoryId`;
                    END IF;

                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.COLUMNS
                        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Coffees'
                          AND COLUMN_NAME = 'CreatedAt'
                    ) THEN
                        ALTER TABLE `Coffees` ADD `CreatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6);
                    END IF;

                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.COLUMNS
                        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Coffees'
                          AND COLUMN_NAME = 'UpdatedAt'
                    ) THEN
                        ALTER TABLE `Coffees` ADD `UpdatedAt` datetime(6) NOT NULL
                            DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6);
                    END IF;
                END
                """, suppressTransaction: true);
            migrationBuilder.Sql("CALL `__coffee_remove_category_20260128`();", suppressTransaction: true);
            migrationBuilder.Sql("DROP PROCEDURE `__coffee_remove_category_20260128`;", suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Coffees");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Coffees");

            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId",
                table: "Coffees",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Coffees_CategoryId",
                table: "Coffees",
                column: "CategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Coffees_Categories_CategoryId",
                table: "Coffees",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
