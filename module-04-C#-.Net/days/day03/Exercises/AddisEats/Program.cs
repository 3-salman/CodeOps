
using AddisEats.Catalog;



//exercisss 1
decimal DeliveryFee(string area, bool isVip = false)
{
    if (isVip) return 0m;

    return area switch
    {
        "Bole" => 120m,
        "Kazanchis" => 100m,
        "Piassa" => 150m,
        _ => 180m 
    };
}

//Positional call
Console.WriteLine(DeliveryFee("Bole", false));

// Named argument call
Console.WriteLine(DeliveryFee(area: "Kazanchis", isVip: true));

// pass only area and isVip will its default value
Console.WriteLine(DeliveryFee("Piassa"));





//exercisss 2

void Describe(int value){
    Console.WriteLine($"Overload chosen: int ({value})");
}
void Describe(string value) {
    Console.WriteLine($"Overload chosen: string ({value})");
} 
void Describe(decimal value){
     Console.WriteLine($"Overload chosen: decimal ({value} ETB)");
}


string Describe(int value){
    value.ToString();
}

//C:\Users\Administrator\Desktop\CodeOps\module-04-C#-.Net\days\day03\exercises\addiseats\Program.cs(36,6): error CS0128: A local variable or
//  function named 'Describe' is already defined in this scope [C:\Users\Administrator\Desktop\CodeOps\module-04-C#-.Net\days\day03\exercises\
// addiseats\AddisEats.csproj]




//exercises 3.


public class Restaurant
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public string Area { get; set; } = "";

    public string DisplayName => $"{Name} ({Area})";
}


Restaurant r = new Restaurant { Id = 101, Name = "Habesha Kitfo", Area = "Bole" };
Console.WriteLine(r.DisplayName); // Habesha Kitfo (Bole)

r.Name = "Habesha House";
Console.WriteLine(r.DisplayName); // Habesha House (Bole)

// r.Id = 202; // Error CS8852: Init-only property or indexer 'Restaurant.Id' can only be assigned in an object initializer






//exercises 4


public record CustomerRecord(string Name, string Phone);

public class CustomerClass
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
}


var rec1 = new CustomerRecord("Selam", "+251911000111");
var rec2 = new CustomerRecord("Selam", "+251911000111");
Console.WriteLine($"Records equal: {rec1 == rec2}"); 

var cls1 = new CustomerClass { Name = "Selam", Phone = "+251911000111" };
var cls2 = new CustomerClass { Name = "Selam", Phone = "+251911000111" };
Console.WriteLine($"Classes equal: {cls1 == cls2}"); 





//exercises 5
public class Order
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = "";
    public string Area { get; set; } = "";
    public decimal TotalEtb { get; set; }
    public DateTime CreatedAt { get; set; }
}




List<Order> orders = GetSampleOrders();

// 1. Orders in Bole over 500 ETB
var boleHighValue = orders
    .Where(o => o.Area == "Bole" && o.TotalEtb > 500m)
    .ToList();

// 2. Every customer name sorted alphabetically (deduplicated + sorted)
var sortedCustomers = orders
    .Select(o => o.CustomerName)
    .Distinct()
    .OrderBy(name => name)
    .ToList();

// 3. Total ETB revenue for Kazanchis
var kazanchisRevenue = orders
    .Where(o => o.Area == "Kazanchis")
    .Sum(o => o.TotalEtb);

// 4. Page 3 at 10 per page, newest first
// Page 1 skips 0, Page 2 skips 10, Page 3 skips 20 -> (page - 1) * pageSize
const int pageSize = 10;
const int pageNumber = 3;

var page3NewestFirst = orders
    .OrderByDescending(o => o.CreatedAt)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .ToList();




//exercesise 6

public interface IDiscountPolicy
{
    decimal Apply(decimal amount);
}

// Policy 1: 10% off
public class TenPercentDiscount : IDiscountPolicy
{
    public decimal Apply(decimal amount) => amount * 0.90m;
}

// Policy 2: 50 ETB off (clamped at 0 so totals never go negative)
public class FlatFiftyEtbDiscount : IDiscountPolicy
{
    public decimal Apply(decimal amount) => Math.Max(0m, amount - 50m);
}

// Policy 3: Added later without touching existing policies or CheckoutTotal
public class NewUserHundredEtbDiscount : IDiscountPolicy
{
    public decimal Apply(decimal amount) => Math.Max(0m, amount - 100m);
}

// Single method accepting the interface
decimal CheckoutTotal(decimal subtotal, IDiscountPolicy policy)
{
    return policy.Apply(subtotal);
}


Console.WriteLine(CheckoutTotal(500m, new TenPercentDiscount()));        // 450.00
Console.WriteLine(CheckoutTotal(500m, new FlatFiftyEtbDiscount()));      // 450
Console.WriteLine(CheckoutTotal(500m, new NewUserHundredEtbDiscount())); // 400




//exercesise 7
decimal ValidateEtbAmount(decimal amount)
{
    if (amount <= 0m)
    {
        throw new ArgumentException("Amount must be greater than 0 ETB.", nameof(amount));
    }

    return amount;
}

foreach (var testAmount in new[] { 250m, 0m })
{
    try
    {
        var valid = ValidateEtbAmount(testAmount);
        Console.WriteLine($"Accepted: {valid} ETB");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"Caught error: {ex.Message}");
    }
    finally
    {
        Console.WriteLine($"[finally] Finished checking amount: {testAmount} ETB");
    }
}

