# AddisEats.TopUp

A C# console app that enters 5 TeleBirr top-ups, checks the amounts, calculates the bonus, and prints a summary table with a grand total.

## Rules

- Ethio Telecom gets a 5% bonus (`0.05m`).
- Safaricom gets a 3% bonus (`0.03m`).
- Any other network gets a 0% bonus (`0.00m`).
- Top-ups of `1000m` ETB or more get an extra `20m` ETB.
- Amounts must be numbers greater than `0m` and no more than `5000m` ETB.

## How to Run

```bash
dotnet run