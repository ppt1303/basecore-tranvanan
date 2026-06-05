using BaseCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.Repository
{
    /// <summary>
    /// Entity Framework Core DbContext for MySQL.
    /// Used for teaching EF Core concepts (Bài 10).
    /// </summary>
    public class MySqlDbContext : DbContext
    {
        public MySqlDbContext(DbContextOptions<MySqlDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.UserId);
                entity.Property(e => e.FullName).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Email).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Phone).HasMaxLength(20);
                entity.Property(e => e.PasswordHash).HasMaxLength(255).IsRequired();
                entity.Property(e => e.Role).HasMaxLength(20);
                entity.HasIndex(e => e.Email).IsUnique();
            });

            modelBuilder.Entity<Category>(entity =>
            {
                entity.HasKey(e => e.CategoryId);
                entity.Property(e => e.CategoryName).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Description).HasMaxLength(500);
            });

            modelBuilder.Entity<Product>(entity =>
            {
                entity.HasKey(e => e.ProductId);
                entity.Property(e => e.ProductName).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Price).HasPrecision(18, 2);
                entity.Property(e => e.DiscountPrice).HasPrecision(18, 2);
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.Property(e => e.ImageUrl).HasMaxLength(500);
                entity.Property(e => e.Rating).HasPrecision(3, 1);

                entity.HasOne(e => e.Category)
                      .WithMany(e => e.Products)
                      .HasForeignKey(e => e.CategoryId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Order>(entity =>
            {
                entity.HasKey(e => e.OrderId);
                entity.Property(e => e.TotalAmount).HasPrecision(18, 2);
                entity.Property(e => e.ReceiverAddress).HasMaxLength(500);
                entity.Property(e => e.ReceiverName).HasMaxLength(100);
                entity.Property(e => e.ReceiverPhone).HasMaxLength(20);
                entity.Property(e => e.Status).HasMaxLength(50);
                entity.Property(e => e.PaymentMethod).HasMaxLength(50);
            });

            modelBuilder.Entity<OrderDetail>(entity =>
            {
                entity.HasKey(e => e.OrderDetailId);
                entity.Property(e => e.UnitPrice).HasPrecision(18, 2);
                entity.Property(e => e.Subtotal).HasPrecision(18, 2);

                entity.HasOne(e => e.Order)
                      .WithMany(e => e.OrderDetails)
                      .HasForeignKey(e => e.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Product)
                      .WithMany(e => e.OrderDetails)
                      .HasForeignKey(e => e.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            SeedData(modelBuilder);
        }

        private static void SeedData(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Category>().HasData(
                new Category { CategoryId = 1, CategoryName = "Hoa hồng", Description = "Các loại hoa hồng" },
                new Category { CategoryId = 2, CategoryName = "Hoa lan", Description = "Các loại hoa lan" },
                new Category { CategoryId = 3, CategoryName = "Hoa sinh nhật", Description = "Hoa dành cho sinh nhật" },
                new Category { CategoryId = 4, CategoryName = "Hoa khai trương", Description = "Hoa dành cho khai trương" },
                new Category { CategoryId = 5, CategoryName = "Hoa cưới", Description = "Hoa dành cho đám cưới" }
            );

            modelBuilder.Entity<Product>().HasData(
                new Product { ProductId = 1, ProductName = "Bó hoa hồng đỏ", Price = 350000, StockQuantity = 10, CategoryId = 1, Description = "Bó hoa hồng đỏ sang trọng", ImageUrl = "" },
                new Product { ProductId = 2, ProductName = "Chậu hoa lan trắng", Price = 280000, StockQuantity = 15, CategoryId = 2, Description = "Chậu hoa lan trắng thanh lịch", ImageUrl = "" },
                new Product { ProductId = 3, ProductName = "Hoa sinh nhật rực rỡ", Price = 250000, StockQuantity = 100, CategoryId = 3, Description = "Bó hoa sinh nhật nhiều màu sắc", ImageUrl = "" },
                new Product { ProductId = 4, ProductName = "Kệ hoa khai trương", Price = 450000, StockQuantity = 50, CategoryId = 4, Description = "Kệ hoa chúc mừng khai trương", ImageUrl = "" },
                new Product { ProductId = 5, ProductName = "Hoa cưới cầm tay", Price = 850000, StockQuantity = 25, CategoryId = 5, Description = "Hoa cưới cầm tay tinh tế", ImageUrl = "" }
            );
        }
    }
}
