using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HerbalShopInventory
{
    // =====================================================================
    //  INTERFACES (Abstraction)
    // =====================================================================

    /// <summary>Anything stored in a DataManager must have a unique ID.</summary>
    public interface IEntity
    {
        string Id { get; }
    }

    // =====================================================================
    //  ENUMS AND CUSTOM EXCEPTION
    // =====================================================================

    public enum Category { Digestive, Immune, Relaxation, SkinCare, General }

    public enum TransactionType { StockIn, StockOut }

    /// <summary>Thrown whenever an inventory rule is broken (empty field, duplicate ID, etc.).</summary>
    public class InventoryException : Exception
    {
        public InventoryException(string message) : base(message) { }
    }

    // =====================================================================
    //  PRODUCT CLASSES (Encapsulation, Inheritance, Polymorphism, Abstraction)
    // =====================================================================

    /// <summary>
    /// Abstract parent of every herbal product. All fields are private and every
    /// setter checks the value before accepting it.
    /// </summary>
    public abstract class HerbalProduct : IEntity, IComparable<HerbalProduct>
    {
        private string _id;
        private string _name;
        private decimal _price;
        private int _quantity;
        private int _reorderLevel = 10;

        protected HerbalProduct(string id, string name, Category category, decimal price, int quantity)
        {
            Id = id;
            Name = name;
            Category = category;
            Price = price;
            Quantity = quantity;
        }

        public string Id
        {
            get => _id;
            private set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new InventoryException("Product ID is required.");
                _id = value.Trim().ToUpper();
            }
        }

        public string Name
        {
            get => _name;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new InventoryException("Product name is required.");
                _name = value.Trim();
            }
        }

        public Category Category { get; set; }

        public decimal Price
        {
            get => _price;
            set
            {
                if (value < 0)
                    throw new InventoryException("Price cannot be negative.");
                _price = value;
            }
        }

        // After creation, quantity only changes through AddStock and RemoveStock.
        public int Quantity
        {
            get => _quantity;
            private set
            {
                if (value < 0)
                    throw new InventoryException("Stock quantity cannot be negative.");
                _quantity = value;
            }
        }

        public int ReorderLevel
        {
            get => _reorderLevel;
            set
            {
                if (value < 0)
                    throw new InventoryException("Low-stock level cannot be negative.");
                _reorderLevel = value;
            }
        }

        public bool IsOutOfStock => Quantity == 0;
        public bool IsLowStock => Quantity > 0 && Quantity <= ReorderLevel;
        public decimal TotalValue => Price * Quantity;
        public string Status => IsOutOfStock ? "OUT" : IsLowStock ? "LOW" : "OK";

        // Each child class decides how it is labeled and measured.
        public abstract string ProductType { get; }
        public abstract string UnitInfo();

        // Property wrapper so the table can show UnitInfo().
        public string PackInfo => UnitInfo();

        public void AddStock(int amount)
        {
            if (amount <= 0)
                throw new InventoryException("Amount to add must be greater than zero.");
            Quantity += amount;
        }

        public void RemoveStock(int amount)
        {
            if (amount <= 0)
                throw new InventoryException("Amount to deduct must be greater than zero.");
            if (amount > Quantity)
                throw new InventoryException(
                    $"Not enough stock. Only {Quantity} left for {Name}.");
            Quantity -= amount;
        }

        // Method overloading: same name, different parameters.
        public bool Matches(string term) =>
            Id.Equals(term, StringComparison.OrdinalIgnoreCase) ||
            Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;

        public bool Matches(Category category) => Category == category;

        // Default sort order is alphabetical by name.
        public int CompareTo(HerbalProduct other) =>
            string.Compare(Name, other.Name, StringComparison.OrdinalIgnoreCase);

        // Used by the product drop-down on the Stock tab.
        public override string ToString() => $"{Id} - {Name}";
    }

    public class DriedHerb : HerbalProduct
    {
        private int _packSizeGrams;

        public DriedHerb(string id, string name, Category category, decimal price, int quantity, int packSizeGrams)
            : base(id, name, category, price, quantity)
        {
            PackSizeGrams = packSizeGrams;
        }

        public int PackSizeGrams
        {
            get => _packSizeGrams;
            set
            {
                if (value <= 0) throw new InventoryException("Pack size must be greater than zero.");
                _packSizeGrams = value;
            }
        }

        public override string ProductType => "Dried Herb";
        public override string UnitInfo() => $"{PackSizeGrams} g pack";
    }

    public class HerbalTea : HerbalProduct
    {
        private int _teaBags;

        public HerbalTea(string id, string name, Category category, decimal price, int quantity, int teaBags)
            : base(id, name, category, price, quantity)
        {
            TeaBags = teaBags;
        }

        public int TeaBags
        {
            get => _teaBags;
            set
            {
                if (value <= 0) throw new InventoryException("Tea bag count must be greater than zero.");
                _teaBags = value;
            }
        }

        public override string ProductType => "Herbal Tea";
        public override string UnitInfo() => $"{TeaBags} tea bags";
    }

    public class HerbalOil : HerbalProduct
    {
        private int _volumeMl;

        public HerbalOil(string id, string name, Category category, decimal price, int quantity, int volumeMl)
            : base(id, name, category, price, quantity)
        {
            VolumeMl = volumeMl;
        }

        public int VolumeMl
        {
            get => _volumeMl;
            set
            {
                if (value <= 0) throw new InventoryException("Volume must be greater than zero.");
                _volumeMl = value;
            }
        }

        public override string ProductType => "Herbal Oil";
        public override string UnitInfo() => $"{VolumeMl} ml bottle";
    }

    // =====================================================================
    //  TRANSACTION RECORD
    // =====================================================================

    public class InventoryTransaction : IEntity
    {
        public string Id { get; }
        public string ProductId { get; }
        public string ProductName { get; }
        public TransactionType Type { get; }
        public int Quantity { get; }
        public DateTime Date { get; }

        public InventoryTransaction(string id, HerbalProduct product, TransactionType type, int quantity)
        {
            Id = id;
            ProductId = product.Id;
            ProductName = product.Name;
            Type = type;
            Quantity = quantity;
            Date = DateTime.Now;
        }
    }

    // =====================================================================
    //  GENERIC CLASS
    // =====================================================================

    /// <summary>
    /// Reusable storage for any record that has an ID. The constraint
    /// "where T : class, IEntity" is the C# version of a bounded type parameter.
    /// Records sit in a Dictionary (key = ID, value = record).
    /// </summary>
    public class DataManager<T> where T : class, IEntity
    {
        private readonly Dictionary<string, T> _items =
            new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);

        public int Count => _items.Count;

        public void Add(T item)
        {
            if (item == null) throw new InventoryException("Cannot add an empty record.");
            if (_items.ContainsKey(item.Id))
                throw new InventoryException($"ID '{item.Id}' already exists.");
            _items.Add(item.Id, item);
        }

        public bool Exists(string id) => !string.IsNullOrWhiteSpace(id) && _items.ContainsKey(id.Trim());

        public T GetById(string id)
        {
            if (!Exists(id))
                throw new InventoryException($"No record found with ID '{id}'.");
            return _items[id.Trim()];
        }

        public List<T> GetAll() => _items.Values.ToList();

        public List<T> Search(Func<T, bool> condition) => _items.Values.Where(condition).ToList();

        /// <summary>Finds the record by ID and applies the given change to it.</summary>
        public void Update(string id, Action<T> change)
        {
            change(GetById(id));
        }

        public void Delete(string id)
        {
            T item = GetById(id);
            _items.Remove(item.Id);
        }
    }

    // =====================================================================
    //  GENERIC METHODS, BOUNDED TYPES, AND VARIANCE
    // =====================================================================

    public static class GenericTools
    {
        // Generic method 1: sorts any items by any key.
        // TKey must be comparable (string, decimal, int...), which is the bound.
        public static List<T> SortBy<T, TKey>(IEnumerable<T> items, Func<T, TKey> key, bool descending = false)
            where TKey : IComparable<TKey>
        {
            var list = items.ToList();
            list.Sort((a, b) => descending ? key(b).CompareTo(key(a)) : key(a).CompareTo(key(b)));
            return list;
        }

        // Generic method 2: shows any list of records in a table.
        // The bound "where T : IEntity" limits it to our own record types.
        public static void Bind<T>(DataGridView grid, IEnumerable<T> items) where T : IEntity
        {
            grid.DataSource = items.ToList();
        }

        // Generic method 3: counts the items that pass a test.
        public static int CountWhere<T>(IEnumerable<T> items, Func<T, bool> test) =>
            items.Count(test);

        // Wildcard equivalent of <? extends T> (covariance):
        // IEnumerable<out T> lets a List<HerbalProduct> be passed as IEnumerable<IEntity>.
        public static string JoinIds(IEnumerable<IEntity> items) =>
            string.Join(", ", items.Select(i => i.Id));

        // Wildcard equivalent of <? super T> (contravariance):
        // IComparer<in T> means a comparer written for HerbalProduct can sort a
        // List<DriedHerb>, because every DriedHerb is a HerbalProduct.
        public static void SortWith<T>(List<T> list, IComparer<T> comparer)
        {
            list.Sort(comparer);
        }
    }

    // =====================================================================
    //  INVENTORY SERVICE (business rules live here)
    // =====================================================================

    public class InventoryService
    {
        private int _transactionCounter = 0;

        public DataManager<HerbalProduct> Products { get; } = new DataManager<HerbalProduct>();

        // LinkedList: the newest transaction goes to the front, so history reads newest first.
        public LinkedList<InventoryTransaction> History { get; } = new LinkedList<InventoryTransaction>();

        public void AddProduct(HerbalProduct product) => Products.Add(product);

        public void StockIn(string productId, int quantity)
        {
            HerbalProduct product = Products.GetById(productId);
            product.AddStock(quantity);
            Record(product, TransactionType.StockIn, quantity);
        }

        public void StockOut(string productId, int quantity)
        {
            HerbalProduct product = Products.GetById(productId);
            product.RemoveStock(quantity);   // throws if stock would go below zero
            Record(product, TransactionType.StockOut, quantity);
        }

        private void Record(HerbalProduct product, TransactionType type, int quantity)
        {
            _transactionCounter++;
            string id = "T" + _transactionCounter.ToString("D4");
            History.AddFirst(new InventoryTransaction(id, product, type, quantity));
        }

        public List<HerbalProduct> InStock() => Products.Search(p => !p.IsOutOfStock);
        public List<HerbalProduct> OutOfStock() => Products.Search(p => p.IsOutOfStock);
        public List<HerbalProduct> LowStock() => Products.Search(p => p.IsLowStock);

        public decimal TotalInventoryValue() => Products.GetAll().Sum(p => p.TotalValue);

        public void LoadSampleData()
        {
            AddProduct(new DriedHerb("H001", "Lagundi Dried Leaves", Category.Immune, 85m, 40, 50));
            AddProduct(new HerbalTea("H002", "Sambong Tea", Category.General, 110m, 25, 20));
            AddProduct(new HerbalTea("H003", "Salabat Ginger Tea", Category.Digestive, 120m, 8, 20));
            AddProduct(new HerbalOil("H004", "Eucalyptus Massage Oil", Category.Relaxation, 150m, 0, 100));
            AddProduct(new DriedHerb("H005", "Turmeric Powder", Category.Immune, 95m, 30, 100));
        }
    }
}
