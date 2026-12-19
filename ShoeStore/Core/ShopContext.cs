using System;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Configuration;
using System.IO;
using System.Text.RegularExpressions;

namespace ShoeStore.Core
{
    public class ShopContext : DbContext
    {
        static ShopContext()
        {
            System.Data.Entity.Database.SetInitializer<ShopContext>(null);
        }

        public ShopContext() : base("name=ShoesDB")
        {
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Manufacturer> Manufacturers { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<ShoeType> Types { get; set; }
        public DbSet<Size> Sizes { get; set; }
        public DbSet<ProductSize> ProductSizes { get; set; }
        public DbSet<AppUser> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Status> Statuses { get; set; }
        public DbSet<PickupPoint> PickupPoints { get; set; }

        protected override void OnModelCreating(DbModelBuilder b)
        {
            b.Entity<Product>().Property(p => p.Price).HasPrecision(12, 2);
            b.Entity<Product>().Property(p => p.Discount).HasPrecision(5, 2);
            b.Entity<Size>().Property(p => p.Number).HasPrecision(4, 1);
            base.OnModelCreating(b);
        }

        public static void EnsureDatabase()
        {
            var target = new SqlConnectionStringBuilder(ConfigurationManager.ConnectionStrings["ShoesDB"].ConnectionString);
            var master = new SqlConnectionStringBuilder(target.ConnectionString)
            {
                InitialCatalog = "master"
            };
            using (var cn = new SqlConnection(master.ConnectionString))
            {
                cn.Open();
                using (var cmd = new SqlCommand("SELECT DB_ID(@name)", cn))
                {
                    cmd.Parameters.AddWithValue("@name", target.InitialCatalog);
                    if (cmd.ExecuteScalar() != DBNull.Value)
                    {
                        return;
                    }
                }
                if (target.InitialCatalog != "ShoesDB_Shirokova")
                {
                    throw new InvalidOperationException("Создайте указанную БД вручную.");
                }
                string sql = File.ReadAllText(Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Database",
                    "ShoesDB_Shirokova.sql"));
                foreach (string batch in Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                {
                    if (!string.IsNullOrWhiteSpace(batch))
                    {
                        using (var cmd = new SqlCommand(batch, cn))
                        {
                            cmd.CommandTimeout = 120;
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }
    }
}
