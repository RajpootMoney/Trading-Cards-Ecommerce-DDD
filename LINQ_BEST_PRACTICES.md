# LINQ Best Practices Guide

This document explains LINQ best practices and identifies areas for improvement in the codebase.

## 🔍 Current Issues Found

### 1. Missing AsNoTracking() for Read-Only Queries
**Problem:** EF Core tracks entities by default, which uses memory and is unnecessary for read-only operations.

**Current Code:**
```csharp
return await _context.Users.ToListAsync(cancellationToken);
```

**Best Practice:**
```csharp
return await _context.Users
    .AsNoTracking() // Don't track entities - improves performance
    .ToListAsync(cancellationToken);
```

**Why:**
- Reduces memory usage
- Improves performance (no change tracking overhead)
- Appropriate for read-only queries

---

### 2. Materializing Queries Too Early
**Problem:** Converting IQueryable to IEnumerable too early prevents query optimization.

**Current Code:**
```csharp
var listings = await _listingRepository.GetAllAsync(cancellationToken);
var listingsList = listings.ToList(); // Materialized too early
if (!listingsList.Any()) // Should check before materializing
```

**Best Practice:**
```csharp
var listings = await _listingRepository.GetAllAsync(cancellationToken);
if (!listings.Any()) // Check before materializing
{
    return Enumerable.Empty<ListingDto>();
}
var listingsList = listings.ToList(); // Materialize only when needed
```

**Why:**
- Avoids unnecessary database round trips
- Allows query optimization
- More efficient memory usage

---

### 3. Not Using Projections for DTOs
**Problem:** Loading full entities when only DTO properties are needed.

**Current Code:**
```csharp
var users = await _userRepository.GetAllAsync(cancellationToken);
return users.Select(user => new UserDto { ... }); // Loads full entities
```

**Best Practice:**
```csharp
return await _context.Users
    .AsNoTracking()
    .Select(user => new UserDto // Project directly to DTO
    {
        Id = user.Id,
        Username = user.Username,
        // ... only select needed properties
    })
    .ToListAsync(cancellationToken);
```

**Why:**
- Reduces data transfer from database
- Improves performance
- Lower memory usage

---

### 4. N+1 Query Problem (Partially Fixed)
**Current:** GetAllListingsQueryHandler loads related data in batches (good!)
**But:** Still makes multiple individual queries

**Better Approach:** Use Include() or projections with joins

---

### 5. Missing Query Filters
**Problem:** No pagination, ordering, or filtering in queries.

**Best Practice:**
```csharp
public async Task<IEnumerable<User>> GetAllAsync(
    int page = 1, 
    int pageSize = 10,
    string? searchTerm = null,
    CancellationToken cancellationToken = default)
{
    var query = _context.Users.AsNoTracking();
    
    if (!string.IsNullOrWhiteSpace(searchTerm))
    {
        query = query.Where(u => u.Username.Contains(searchTerm) 
                               || u.Email.Contains(searchTerm));
    }
    
    return await query
        .OrderBy(u => u.Username)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync(cancellationToken);
}
```

---

## ✅ Best Practices to Follow

### 1. Use AsNoTracking() for Read-Only Queries
```csharp
// ✅ Good
return await _context.Users
    .AsNoTracking()
    .ToListAsync(cancellationToken);

// ❌ Bad (tracks entities unnecessarily)
return await _context.Users.ToListAsync(cancellationToken);
```

### 2. Use Projections Instead of Loading Full Entities
```csharp
// ✅ Good - Only loads needed data
return await _context.Users
    .AsNoTracking()
    .Select(u => new UserDto { Id = u.Id, Username = u.Username })
    .ToListAsync(cancellationToken);

// ❌ Bad - Loads all entity data
var users = await _context.Users.ToListAsync();
return users.Select(u => new UserDto { ... });
```

### 3. Use Async Methods
```csharp
// ✅ Good
await _context.Users.FirstOrDefaultAsync(u => u.Id == id);

// ❌ Bad (blocks thread)
_context.Users.FirstOrDefault(u => u.Id == id);
```

### 4. Materialize at the Right Time
```csharp
// ✅ Good - Check before materializing
if (!await query.AnyAsync())
    return Enumerable.Empty<T>();

var results = await query.ToListAsync();

// ❌ Bad - Materializes unnecessarily
var list = await query.ToListAsync();
if (!list.Any())
    return Enumerable.Empty<T>();
```

### 5. Use Include() for Related Data
```csharp
// ✅ Good - Single query with related data
return await _context.Orders
    .AsNoTracking()
    .Include(o => o.Items)
    .ToListAsync(cancellationToken);

// ❌ Bad - Multiple queries (N+1 problem)
var orders = await _context.Orders.ToListAsync();
foreach (var order in orders)
{
    var items = await _context.OrderItems
        .Where(i => i.OrderId == order.Id)
        .ToListAsync(); // N+1 problem!
}
```

### 6. Use IQueryable vs IEnumerable
```csharp
// ✅ Good - Stays as IQueryable (database query)
IQueryable<User> query = _context.Users.Where(u => u.IsActive);
var results = await query.ToListAsync(); // Executes optimized SQL

// ❌ Bad - Converts to IEnumerable too early
IEnumerable<User> users = _context.Users.ToList(); // Executes immediately
var results = users.Where(u => u.IsActive); // In-memory filtering
```

### 7. Use CancellationToken
```csharp
// ✅ Good - Supports cancellation
await _context.Users.ToListAsync(cancellationToken);

// ❌ Bad - No cancellation support
await _context.Users.ToListAsync();
```

### 8. Avoid Multiple Enumeration
```csharp
// ❌ Bad - Enumerates twice
var users = await GetUsersAsync();
if (users.Any()) { ... }
var count = users.Count(); // Enumerates again!

// ✅ Good - Materialize once
var users = await GetUsersAsync().ToListAsync();
if (users.Any()) { ... }
var count = users.Count; // Uses list property
```

---

## 🚀 Recommended Improvements

Let me implement these improvements in the codebase.

