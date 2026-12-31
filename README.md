# PerfumeShop

An online perfume shop built with ASP.NET Core MVC and C#, with an AI shopping assistant connected to the shop's catalog.
Final project in Introduction to Computer Communications, by Meir Iluz.

## What you need

- Windows with Visual Studio 2022 (workload: **ASP.NET and web development**)
- .NET 8 SDK
- SQL Server Express, installed with the default instance name `SQLEXPRESS`
- An internet connection (NuGet packages on the first build, and the AI assistant)
- A Google Gemini API key, for the AI assistant only. The rest of the shop works without it.

## How to run

1. Clone the repository: in Visual Studio choose **Git > Clone Repository** and paste the repository's address.
2. Open `PerfumeShop.sln`.
3. Add the Gemini key (next section). You can skip this step; the assistant will then say it is unavailable.
4. Choose the **https** profile next to the green Run button and press **F5**.
5. The site opens at <https://localhost:7109>. If Visual Studio asks to trust the development certificate, choose **Yes**.

The first run creates the `PerfumeShopDb` database with its tables, products, demo users and sample orders. There is no need to run `Update-Database`.

If your SQL Server has a different name, change `Server=.\\SQLEXPRESS` in `ConnectionStrings:ShopDb` in `PerfumeShop/appsettings.json`. For LocalDB use `Server=(localdb)\\MSSQLLocalDB`.

## Gemini API key

The key is not in this repository. A free key is available at <https://aistudio.google.com/apikey>.

In Visual Studio, right-click the **PerfumeShop** project, choose **Manage User Secrets**, and save:

```json
{
  "Gemini": {
    "ApiKey": "YOUR_KEY"
  }
}
```

Or from a terminal in the `PerfumeShop` folder (the one with `PerfumeShop.csproj`):

```
dotnet user-secrets set "Gemini:ApiKey" "YOUR_KEY"
```

Restart the site after adding the key.

## Demo users

| Role | Email | Password |
|---|---|---|
| Administrator | admin@perfumeshop.local | Admin#2026 |
| Customer | moshe.iluz@gmail.com | Perfume#2026 |
| Customer | shaked.iluz@gmail.com | Perfume#2026 |

New customers can register on the site.

## Simulated payment

No real payment is made and card details are not saved.

| Card number | Result |
|---|---|
| 4242 4242 4242 4242 | Approved |
| 4000 0000 0000 0002 | Declined |

Use any name, a future expiry date such as `08/28`, and any 3-digit CVV.

## Showing an AI failure

Set `"SimulateFailure": true` under `Gemini` in `PerfumeShop/appsettings.json` and restart. The assistant shows an error in the chat, and the rest of the shop keeps working.

## Project structure

| Folder | What is in it |
|---|---|
| `Controllers` | Handle the requests: products, cart, checkout, orders, reviews, accounts, admin, AI assistant |
| `Models` | Database entities: product, category, user, cart, order, review |
| `ViewModels` | Data and validation for the forms and pages |
| `Views` | Razor pages |
| `Services` | Cart, simulated payment, order cancellation, calls to Gemini |
| `Data` | Database context, starting catalog, demo users |
| `Migrations` | Entity Framework Core migrations |
| `wwwroot` | CSS, JavaScript, images |
