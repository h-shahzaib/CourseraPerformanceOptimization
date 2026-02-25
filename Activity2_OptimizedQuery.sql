-- ============================================================
-- WarehouseX: SQL Query Optimization (Activity 2)
-- ============================================================

-- ============================================================
-- ORIGINAL (Unoptimized) Query
-- ============================================================
-- Issues identified:
--   1. No indexes on Products.Category or Orders.ProductID,
--      forcing full table scans on both tables.
--   2. The JOIN runs before filtering, scanning all rows first.
--   3. Aggregation operates on the full unfiltered join result.
-- ============================================================

/*
SELECT p.ProductName, SUM(o.Quantity) AS TotalSold
FROM Orders o
JOIN Products p ON o.ProductID = p.ProductID
WHERE p.Category = 'Electronics'
GROUP BY p.ProductName
ORDER BY TotalSold DESC;
*/

-- ============================================================
-- STEP 1: Add Indexes to Support the Query
-- ============================================================

-- Index on Products: covers the Category filter and supplies
-- ProductID for the join and ProductName for the GROUP BY.
-- This is a covering index for the Products side of the query.
CREATE INDEX IF NOT EXISTS idx_products_category_id_name
    ON Products (Category, ProductID, ProductName);

-- Index on Orders: covers the join predicate (ProductID) and
-- includes Quantity so the engine can satisfy the SUM without
-- a secondary row lookup (covering index).
CREATE INDEX IF NOT EXISTS idx_orders_productid_qty
    ON Orders (ProductID)
    INCLUDE (Quantity);

-- ============================================================
-- STEP 2: Optimized Query
-- ============================================================
-- Improvements applied:
--   1. Pre-filter Electronics products in a CTE before joining,
--      reducing the number of rows passed to the JOIN.
--   2. Use explicit INNER JOIN (semantically clear, same plan
--      as JOIN but self-documenting).
--   3. Both indexes created above allow index seeks instead of
--      full scans, dramatically reducing logical reads.
--   4. SELECT only the two columns actually needed.
-- ============================================================

WITH ElectronicProducts AS (
    -- Filter once; reuse the result in the join
    SELECT ProductID, ProductName
    FROM   Products
    WHERE  Category = 'Electronics'
)
SELECT
    ep.ProductName,
    SUM(o.Quantity) AS TotalSold
FROM       Orders          o
INNER JOIN ElectronicProducts ep ON o.ProductID = ep.ProductID
GROUP BY   ep.ProductName
ORDER BY   TotalSold DESC;

-- ============================================================
-- STEP 3: Verify with Execution Plan
-- ============================================================
-- Run the following in SQL Server Management Studio to compare
-- logical reads and CPU time before and after the indexes:
--
--   SET STATISTICS IO, TIME ON;
--   <run original query>
--   <run optimized query>
--   SET STATISTICS IO, TIME OFF;
--
-- Expected improvements:
--   - Index Seek replaces Table/Index Scan on both tables.
--   - Logical reads drop significantly for large datasets.
--   - CPU time and elapsed time reduce proportionally.
-- ============================================================
