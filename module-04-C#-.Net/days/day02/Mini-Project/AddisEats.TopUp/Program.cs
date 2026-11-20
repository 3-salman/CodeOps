using System.Globalization;

namespace AddisEats.TopUp;

class Program
{
    static void Main()
    {
        int count = 5;

        // Arrays to store the 5 top-ups
        string[] names = new string[count];
        string[] networks = new string[count];
        decimal[] amounts = new decimal[count];
        decimal[] bonuses = new decimal[count];
        decimal[] totals = new decimal[count];

        Console.WriteLine("TeleBirr Top-Up Calculator");
        Console.WriteLine("--------------------------");

        // Step 1: Read inputs and print raw amounts first
        for (int i = 0; i < count; i++)
        {
            Console.WriteLine();
            Console.WriteLine("Top-up #" + (i + 1));

            Console.Write("Customer name: ");
            string nameInput = Console.ReadLine() ?? "";
            while (nameInput.Trim() == "")
            {
                Console.Write("Name cannot be empty. Enter customer name: ");
                nameInput = Console.ReadLine() ?? "";
            }
            names[i] = nameInput.Trim();

            Console.Write("Network (Ethio Telecom (1) or Safaricom(2)): ");
            string user_input=(Console.ReadLine() ??  "").Trim();
            int num;
            int networkInput = int.TryParse( user_input , out num )   ? num : 0 ;
            while (networkInput != 1 && networkInput != 2)
            {
                Console.Write("Enter Ethio Telecom or Safaricom: ");
                networkInput = int.TryParse((Console.ReadLine() ?? "").Trim(), out num)? num : 0 ;
            }

            if(networkInput == 1 ){
                   networks[i] = "Ethio Telecom";
            }
            else{
                 networks[i] = "Safaricom";
            }
            

            decimal amount = 0m;
            bool validAmount = false;

            while (!validAmount)
            {
                Console.Write("Amount in ETB (1 to 5000): ");
                string amountText = (Console.ReadLine() ?? "").Trim();

                bool isNumber = decimal.TryParse(
                    amountText,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out amount
                );

                if (!isNumber)
                {
                    Console.WriteLine("Please enter a valid number.");
                }
                else if (amount <= 0m)
                {
                    Console.WriteLine("Amount must be greater than 0.");
                }
                else if (amount > 5000m)
                {
                    Console.WriteLine("Amount cannot be greater than 5000 ETB.");
                }
                else
                {
                    validAmount = true;
                }
            }

            amounts[i] = amount;

            // Raw amount check before calculating bonuses
            Console.WriteLine("Raw amount entered: " + amounts[i] + " ETB");
        }

        // Step 2: Calculate bonus and total for each top-up
        decimal grandTotal = 0m;

        for (int i = 0; i < count; i++)
        {
            decimal rate = networks[i] switch
            {
                "Ethio Telecom" => 0.05m,
                "Safaricom" => 0.03m,
                _ => 0.00m
            };

            decimal bonus = amounts[i] * rate;

            if (amounts[i] >= 1000m)
            {
                bonus = bonus + 20m;
            }

            decimal total = amounts[i] + bonus;

            bonuses[i] = bonus;
            totals[i] = total;
            grandTotal = grandTotal + total;
        }

        // Step 3: Print aligned table and grand total
        Console.WriteLine();
        Console.WriteLine("-----------------------------------------------------------------------");
        Console.WriteLine($"{"Customer",-20} {"Network",-15} {"Base",10} {"Bonus",10} {"Total",12}");
        Console.WriteLine("-----------------------------------------------------------------------");

        for (int i = 0; i < count; i++)
        {
            Console.WriteLine($"{names[i],-20} {networks[i],-15} {amounts[i],10:F2} {bonuses[i],10:F2} {totals[i],12:F2}");
        }

        Console.WriteLine("-----------------------------------------------------------------------");
        Console.WriteLine($"{"Grand Total",-46} {grandTotal,22:F2}");
        Console.WriteLine("-----------------------------------------------------------------------");
    }
}