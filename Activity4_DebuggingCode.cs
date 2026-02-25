// ============================================================
// WarehouseX: Debugging Application Code (Activity 4)
// ============================================================

using System;

public class OrderService
{
    private readonly WarehouseDbContext db;

    public OrderService(WarehouseDbContext dbContext)
    {
        db = dbContext;
    }

    // --------------------------------------------------------
    // ORIGINAL (Non-Resilient) Implementation
    // --------------------------------------------------------
    // Issues:
    //   1. No null check on the incoming `order` parameter.
    //   2. db.Products.Find() can return null if ProductId is
    //      invalid — product.Stock then throws NullReferenceException.
    //   3. No stock availability check before decrementing.
    //   4. No exception handling — any DB error crashes the caller.
    //   5. Changes are never committed to the database.
    // --------------------------------------------------------

    /*
    public void ProcessOrderOriginal(Order order)
    {
        var product = db.Products.Find(order.ProductId);
        product.Stock -= order.Quantity;
        Console.WriteLine($"Order {order.Id} processed.");
    }
    */

    // --------------------------------------------------------
    // DEBUGGED Implementation
    // --------------------------------------------------------
    // Fixes applied:
    //
    //   1. Guard clause: reject null orders immediately.
    //   2. Validate order data (Quantity must be positive).
    //   3. Null check after Find(): throw a descriptive exception
    //      if the product does not exist.
    //   4. Stock availability check: throw if stock is insufficient.
    //   5. try/catch block: catches unexpected exceptions, logs
    //      them, and re-throws so the caller can handle the failure.
    //   6. SaveChanges() call: persist the stock update to the DB.
    // --------------------------------------------------------

    public void ProcessOrder(Order order)
    {
        // 1. Null guard on the incoming order object.
        if (order == null)
            throw new ArgumentNullException(nameof(order), "Order cannot be null.");

        // 2. Validate order fields.
        if (order.Quantity <= 0)
            throw new ArgumentException($"Order {order.Id} has an invalid quantity: {order.Quantity}.", nameof(order));

        try
        {
            // 3. Look up the product.
            var product = db.Products.Find(order.ProductId);

            // 4. Null check — product must exist.
            if (product == null)
                throw new InvalidOperationException($"Product with ID {order.ProductId} was not found.");

            // 5. Stock availability check.
            if (product.Stock < order.Quantity)
                throw new InvalidOperationException(
                    $"Insufficient stock for product '{product.Name}'. " +
                    $"Available: {product.Stock}, Requested: {order.Quantity}.");

            // 6. Apply the stock deduction.
            product.Stock -= order.Quantity;

            // 7. Persist changes.
            db.SaveChanges();

            Console.WriteLine($"Order {order.Id} processed successfully. " +
                              $"Remaining stock for '{product.Name}': {product.Stock}.");
        }
        catch (InvalidOperationException)
        {
            // Business rule violations — re-throw so the caller can respond.
            throw;
        }
        catch (Exception ex)
        {
            // Unexpected errors (DB connectivity, etc.) — log and re-throw.
            Console.Error.WriteLine($"Unexpected error processing order {order.Id}: {ex.Message}");
            throw;
        }
    }
}

// --------------------------------------------------------
// Supporting model classes (placeholders)
// --------------------------------------------------------
public class Order
{
    public int Id        { get; set; }
    public int ProductId { get; set; }
    public int Quantity  { get; set; }
}

public class Product
{
    public int    Id    { get; set; }
    public string Name  { get; set; }
    public int    Stock { get; set; }
}

// Placeholder — replace with your actual EF Core DbContext.
public class WarehouseDbContext
{
    public DbSet<Product> Products { get; set; }
    public void SaveChanges() { /* EF Core implementation */ }
}

public class DbSet<T>
{
    public T Find(int id) => default; // Placeholder
}
