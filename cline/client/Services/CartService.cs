namespace ClineLab2.Services
{
    /// <summary>
    /// Giỏ hàng lưu trong bộ nhớ (session) - singleton cho toàn App
    /// </summary>
    public static class CartService
    {
        public static List<CartItem> Items { get; } = new();

        public static void Add(int productId, string productName, decimal unitPrice, int quantity = 1)
        {
            var existing = Items.FirstOrDefault(i => i.ProductId == productId);
            if (existing != null) existing.Quantity += quantity;
            else Items.Add(new CartItem { ProductId = productId, ProductName = productName, UnitPrice = unitPrice, Quantity = quantity });
            CartChanged?.Invoke();
        }

        public static void Remove(int productId)
        {
            var item = Items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null) { Items.Remove(item); CartChanged?.Invoke(); }
        }

        public static void UpdateQty(int productId, int qty)
        {
            var item = Items.FirstOrDefault(i => i.ProductId == productId);
            if (item == null) return;
            if (qty <= 0) Remove(productId);
            else { item.Quantity = qty; CartChanged?.Invoke(); }
        }

        public static void Clear() { Items.Clear(); CartChanged?.Invoke(); }

        public static int TotalItems => Items.Sum(i => i.Quantity);
        public static decimal TotalPrice => Items.Sum(i => i.UnitPrice * i.Quantity);

        public static event Action? CartChanged;
    }

    public class CartItem
    {
        public bool IsSelected { get; set; } = true;
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal => UnitPrice * Quantity;
        public string PriceFormatted => UnitPrice.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
        public string LineTotalFormatted => LineTotal.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
    }
}
