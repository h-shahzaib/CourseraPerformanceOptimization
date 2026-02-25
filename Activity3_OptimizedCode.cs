// ============================================================
// WarehouseX: Application Code Optimization (Activity 3)
// ============================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class OrderProcessor
{
    private readonly WarehouseDbContext db;

    public OrderProcessor(WarehouseDbContext dbContext)
    {
        db = dbContext;
    }

    // --------------------------------------------------------
    // ORIGINAL (Unoptimized) Implementation
    // --------------------------------------------------------
    // Problem: Issues one database query per order (N+1 problem).
    // For 1,000 orders this fires 1,000 individual SQL SELECT
    // statements and 1,000 Console.WriteLine calls.
    // --------------------------------------------------------

    /*
    public void ProcessOrdersOriginal(IEnumerable<Order> orders)
    {
        foreach (var order in orders)
        {
            var product = db.Products.FirstOrDefault(p => p.Id == order.ProductId);
            Console.WriteLine($"Order {order.Id}: {product.Name} - {order.Quantity}");
        }
    }
    */

    // --------------------------------------------------------
    // OPTIMIZED Implementation
    // --------------------------------------------------------
    // Improvements applied:
    //
    //   1. Single batch query: collect all distinct ProductIds
    //      up front and fetch them in ONE database round-trip.
    //
    //   2. Dictionary lookup: build a Dictionary<int, Product>
    //      so each per-order lookup is O(1) instead of another
    //      database call.
    //
    //   3. Batched console output: accumulate lines in a
    //      StringBuilder and write once, reducing I/O syscalls
    //      from N to 1.
    //
    //   4. Null guard: skip orders whose product is not found
    //      rather than throwing a NullReferenceException.
    // --------------------------------------------------------

    public void ProcessOrders(IEnumerable<Order> orders)
    {
        var orderList = orders.ToList();

        if (orderList.Count == 0)
            return;

        // 1. Collect all product IDs needed — one set operation.
        var productIds = orderList.Select(o => o.ProductId).Distinct().ToHashSet();

        // 2. Single database query for all required products.
        var productLookup = db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionary(p => p.Id);

        // 3. Build output in memory; write once.
        var output = new StringBuilder(orderList.Count * 64);

        foreach (var order in orderList)
        {
            // 4. O(1) dictionary lookup — no extra DB round-trip.
            if (!productLookup.TryGetValue(order.ProductId, out var product))
            {
                output.AppendLine($"Order {order.Id}: product {order.ProductId} not found — skipped.");
                continue;
            }

            output.AppendLine($"Order {order.Id}: {product.Name} - {order.Quantity}");
        }

        // Single I/O call instead of N calls.
        Console.Write(output);
    }
}

// --------------------------------------------------------
// Supporting model classes (placeholders)
// --------------------------------------------------------
public class Order
{
    public int Id         { get; set; }
    public int ProductId  { get; set; }
    public int Quantity   { get; set; }
}

public class Product
{
    public int    Id   { get; set; }
    public string Name { get; set; }
    public int    Stock { get; set; }
}

// Placeholder — replace with your actual EF Core DbContext.
public class WarehouseDbContext
{
    public IQueryable<Product> Products { get; set; }
}
