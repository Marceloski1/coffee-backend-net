using Coffee.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Coffee.Persistence.Migrations;

// Supplies the missing predecessor of RemoveCategoryAndCleanCoffee.
// This deployment is intended for a NEW database, not for adopting existing tables.
[DbContext(typeof(CoffeeDbContext))]
[Migration("20260101000000_InitialCreate")]
public class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase().Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "Categories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                Name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4")
            },
            constraints: table => table.PrimaryKey("PK_Categories", x => x.Id))
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "Coffees",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                Name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4"),
                CategoryId = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Coffees", x => x.Id);
                table.ForeignKey(
                    name: "FK_Coffees_Categories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "Categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "IX_Coffees_CategoryId", table: "Coffees", column: "CategoryId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Coffees");
        migrationBuilder.DropTable(name: "Categories");
    }

    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "8.0.8")
            .HasAnnotation("Relational:MaxIdentifierLength", 64)
            .HasAnnotation("MySql:CharSet", "utf8mb4");

        modelBuilder.Entity("Coffee.Domain.Entities.Category", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("char(36)");
            entity.Property<string>("Name").IsRequired().HasMaxLength(100).HasColumnType("varchar(100)");
            entity.HasKey("Id");
            entity.ToTable("Categories");
        });

        modelBuilder.Entity("Coffee.Domain.Entities.Coffee", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("char(36)");
            entity.Property<string>("Name").IsRequired().HasMaxLength(100).HasColumnType("varchar(100)");
            entity.Property<Guid?>("CategoryId").HasColumnType("char(36)");
            entity.HasKey("Id");
            entity.HasIndex("CategoryId");
            entity.ToTable("Coffees");
            entity.HasOne("Coffee.Domain.Entities.Category", null).WithMany()
                .HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Cascade);
        });
    }
}
