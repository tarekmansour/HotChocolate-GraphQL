using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppServer;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable(nameof(Order));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasColumnType("[varchar](50)");

        builder
            .HasMany(x => x.Vehicles)
            .WithOne(x => x.Order)
            .HasForeignKey(x => x.OrderId);

        builder.HasData(
            new Order
            {
                Id = 1,
                Name = "NewOrder-124",
                // Keep seed data constant: a value that changes on each run blocks EF Core migrations.
                Date = new DateTime(2024, 5, 30, 22, 15, 13, 937, DateTimeKind.Local).AddTicks(2221),
                TotalAmount = 45000m
            }
        );
    }
}