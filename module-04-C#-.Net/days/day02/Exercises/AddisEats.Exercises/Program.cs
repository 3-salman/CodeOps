// See https://aka.ms/new-console-template for more information

using System.Globalization;



//EXERCISE 1

string fullName = "Salman G/medhin";
string formattedDate = DateTime.Today.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

Console.WriteLine(fullName);
Console.WriteLine(formattedDate);
Console.WriteLine("CodeOps Module 4 — .NET track");



//EXERCISE 2
bool isOpenNow = true;
byte ratingOutOfFive = 5;
sbyte tempDeltaC = -2;
short estimatedPrepMinutes = 25;
ushort OrdersCount = 140;
int Id = 14;
float Km = 3.4f;
double gpsLatitude = 9.005401;
decimal itemPriceEtb = 450.00m;
char Grade = 'A';

Console.WriteLine($"isOpenNow ({isOpenNow.GetType().Name}): {isOpenNow}");
Console.WriteLine($"ratingOutOfFive ({ratingOutOfFive.GetType().Name}): {ratingOutOfFive}");
Console.WriteLine($"tempDeltaC ({tempDeltaC.GetType().Name}): {tempDeltaC}");
Console.WriteLine($"estimatedPrepMinutes ({estimatedPrepMinutes.GetType().Name}): {estimatedPrepMinutes}");
Console.WriteLine($"activeOrdersCount ({OrdersCount.GetType().Name}): {OrdersCount}");
Console.WriteLine($"Id ({Id.GetType().Name}): {Id}");
Console.WriteLine($"riderDistanceKm ({Km.GetType().Name}): {Km}");
Console.WriteLine($"gpsLatitude ({gpsLatitude.GetType().Name}): {gpsLatitude}");
Console.WriteLine($"itemPriceEtb ({itemPriceEtb.GetType().Name}): {itemPriceEtb}");
Console.WriteLine($"Grade ({Grade.GetType().Name}): {Grade}");




//EXERCISE 3

decimal subtotal = 1480.5m;
decimal deliveryFee = 60m;
decimal total = subtotal + deliveryFee;

Console.WriteLine($"Subtotal: {subtotal.ToString("N2", culture),10}");
Console.WriteLine($"Delivery: {deliveryFee.ToString("N2", culture),10}");
Console.WriteLine($"Total:    {total.ToString("N2", culture),10}");




//EXERCISE 4
int truncatedResult = 7 / 2;
decimal exactResult = (decimal)7 / 2;

Console.WriteLine($"7 / 2 as int: {truncatedResult}");
Console.WriteLine($"(decimal)7 / 2 as decimal: {exactResult}");



//EXERCISE 5
int originalCount = 2;
int copiedCount = originalCount;
copiedCount = 5;


List<string> originalItems = ["Doro Wat", "Injera"];
List<string> copiedItems = originalItems;
copiedItems.Add("Tej");

Console.WriteLine($"originalCount: {originalCount}");
Console.WriteLine($"copiedCount: {copiedCount}");
Console.WriteLine($"originalItems: {string.Join(", ", originalItems)}");
Console.WriteLine($"copiedItems: {string.Join(", ", copiedItems)}");




//EXERCISE 6
string? promoCode = null;


if (promoCode != null)
{
    Console.WriteLine($"Explicit check length: {promoCode.Length}");
}
else
{
    Console.WriteLine("Explicit check length: 0 (null)");
}


int lengthWithCoalesce = promoCode?.Length ?? 0;
Console.WriteLine($"With ??: {lengthWithCoalesce}");


int? lengthWithConditional = promoCode?.Length;
Console.WriteLine($"With ?.: {(lengthWithConditional.HasValue ? lengthWithConditional.Value.ToString() : "null")}");



//EXERCISE 8
Console.Write("Enter ETB amount: ");
string? rawInput = Console.ReadLine();

if (!decimal.TryParse(
        rawInput,
        NumberStyles.Number,
        CultureInfo.InvariantCulture,
        out decimal amount) || amount <= 0m)
{
    Console.WriteLine("Invalid amount. Enter a positive number greater than 0.");
    return;
}

Console.WriteLine($"Valid amount: {amount.ToString("N2", CultureInfo.InvariantCulture)} ETB");