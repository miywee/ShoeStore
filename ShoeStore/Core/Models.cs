using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;
using System.Linq;
using PurchaseLibrary;

namespace ShoeStore.Core
{
    [Table("Category$")]
    public class Category
    {
        [Key]
        public int ID { get; set; }
        public string Name { get; set; }
    }

    [Table("Manufacturer$")]
    public class Manufacturer
    {
        [Key]
        public int ID { get; set; }
        public string Name { get; set; }
    }

    [Table("Supplier$")]
    public class Supplier
    {
        [Key]
        public int ID { get; set; }
        public string Name { get; set; }
    }

    [Table("Type$")]
    public class ShoeType
    {
        [Key]
        public int ID { get; set; }
        public string Name { get; set; }
    }

    [Table("Role$")]
    public class Role
    {
        [Key]
        public int ID { get; set; }
        public string Name { get; set; }
    }

    [Table("Size$")]
    public class Size
    {
        [Key]
        public int ID { get; set; }
        public decimal Number { get; set; }
    }

    [Table("Status$")]
    public class Status
    {
        [Key]
        public int ID { get; set; }
        public string Name { get; set; }
    }

    [Table("PickupPoint$")]
    public class PickupPoint
    {
        [Key]
        public int ID { get; set; }
        public string Address { get; set; }
    }

    [Table("User$")]
    public class AppUser
    {
        [Key]
        public int ID { get; set; }
        public string LastName { get; set; }
        public string Name { get; set; }
        public string Surname { get; set; }
        public string Login { get; set; }
        public string Password { get; set; }
        public int ID_Role { get; set; }
        [NotMapped]
        public string FullName => (LastName + " " + Name + " " + Surname).Trim();
        [NotMapped]
        public bool IsAdmin => ID_Role == 1;
        [NotMapped]
        public bool IsStaff => ID_Role == 1 || ID_Role == 2;
        [NotMapped]
        public string RoleName => ID_Role == 1 ? "Администратор"
            : ID_Role == 2 ? "Менеджер"
            : ID_Role == 3 ? "Клиент"
            : "Гость";
    }

    [Table("Product$")]
    public class Product
    {
        [Key]
        public int ID { get; set; }
        public string Article { get; set; }
        public string Name { get; set; }
        public int ID_Category { get; set; }
        public string Unit { get; set; }
        public decimal Price { get; set; }
        public int ID_Supplier { get; set; }
        public int ID_Manufacturer { get; set; }
        public int ID_Type { get; set; }
        public decimal Discount { get; set; }
        public string Description { get; set; }
        public string Picture { get; set; }
    }

    [Table("ProductSize$")]
    public class ProductSize
    {
        [Key]
        public int ID { get; set; }
        public int ID_Product { get; set; }
        public int ID_Size { get; set; }
        public int? Quantity { get; set; }
    }

    [Table("Order$")]
    public class Order
    {
        [Key]
        public int ID { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime DeliveryDate { get; set; }
        public int ID_PickupPoint { get; set; }
        public int ID_User { get; set; }
        public int Code { get; set; }
        public int ID_Status { get; set; }
    }

    [Table("OrderItem$")]
    public class OrderItem
    {
        [Key]
        public int ID { get; set; }
        public int ID_Order { get; set; }
        public int ID_Product { get; set; }
        public int Quantity { get; set; }
    }

    public class ProductCard
    {
        public Product Product { get; set; }
        public string Category { get; set; }
        public string Supplier { get; set; }
        public string Manufacturer { get; set; }
        public string Type { get; set; }
        public int Stock { get; set; }
        public string Sizes { get; set; }
        public decimal FinalPrice => PurchaseCalculator.DiscountedPrice(Product.Price, Product.Discount);
        public string PriceText => Product.Price.ToString("N2") + " ₽";
        public string FinalPriceText => FinalPrice.ToString("N2") + " ₽";
        public string DiscountText => Product.Discount.ToString("0.##") + "%";
        public string StockText => Stock + " " + Product.Unit;
        public string ImagePath => Photos.Resolve(Product.Picture);
        public string SearchText => string.Join(" ", new[]
        {
            Product.Article,
            Product.Name,
            Product.Description,
            Product.Unit,
            Category,
            Supplier,
            Manufacturer,
            Type,
            Sizes
        });
    }

    public class OrderCard
    {
        public Order Order { get; set; }
        public string Status { get; set; }
        public string Address { get; set; }
        public string Customer { get; set; }
        public string Items { get; set; }
        public string Articles { get; set; }
    }

    public class SizeRow
    {
        public int SizeID { get; set; }
        public decimal Number { get; set; }
        public string Count { get; set; }
    }

    public class ItemRow
    {
        public int ProductID { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
    }
}
