using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CoffeeEntity = Coffee.Domain.Entities.Coffee;

namespace Coffee.Persistence.Configurations;

public class CoffeeConfiguration : IEntityTypeConfiguration<CoffeeEntity>
{
    public void Configure(EntityTypeBuilder<CoffeeEntity> builder)
    {
        builder.ToTable("Coffees");

        builder.HasKey(e => e.Id);
        
        builder.Property(e => e.Id)
            .ValueGeneratedOnAdd();

        builder.Property(e => e.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

        builder.Property(e => e.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

        builder.HasIndex(e => e.Name)
            .IsUnique();

        builder.HasIndex(e => e.CreatedAt);
        builder.HasIndex(e => e.UpdatedAt);

        builder.HasOne(e => e.Category)
            .WithMany(c => c.Coffees)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(e => e.Ingredients)
            .WithMany(i => i.Coffees)
            .UsingEntity(j => j.ToTable("CoffeeIngredients"));
    }
}
