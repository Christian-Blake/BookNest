# Deploying BookNest to Azure

Azure App Service (the web app) plus Azure SQL Database (the data). Heroku does not run .NET natively and no longer has a free tier, so Azure is the easier choice for this project. Prices and free offers change, so check the Azure pricing page for the current options, and check whether your school gives you **Azure for Students** credit.

Do the whole thing once locally first (`F5`, click through the app), so you know it works before you publish it.

## Option A: Azure portal and Visual Studio (no command line)

1. **Create a resource group** (portal.azure.com > Resource groups > Create), for example `booknest-rg`.
2. **Create the database:** Create a resource > *SQL Database*.
   - New server, SQL authentication, choose an admin login and a strong password. Write them down.
   - Pick the cheapest tier that fits (Basic, or the serverless/free offer if your account has one).
   - Under *Networking*, turn **on** "Allow Azure services and resources to access this server". Also add your own client IP if you want to connect from your computer.
3. **Create the web app:** Create a resource > *Web App*.
   - Publish: Code. Runtime stack: **.NET 8 (LTS)**. Operating system: Linux or Windows. Pick the Free (F1) or Basic plan.
   - The app name becomes your URL: `https://<app-name>.azurewebsites.net`.
4. **Add settings** (Web App > Settings > Environment variables):
   - Connection string, name `DefaultConnection`, type **SQLAzure**, value copied from the database's *Connection strings* page with your password filled in.
   - App setting `Seed__DemoData` = `true` (creates the demo accounts so your instructor can log in; see the security note below).
   - Optional: `Seed__LibrarianEmail` and `Seed__LibrarianPassword` to create your own librarian account instead.
5. **Publish from Visual Studio:** right-click the **BookNest** project > *Publish* > Azure > Azure App Service > choose your web app > Finish > **Publish**.
6. Open the URL. The first request creates the tables and seeds the books. Log in as `librarian@booknest.local` / `BookNest!2026` to test.

## Option B: Azure CLI

Replace the `<...>` values. Names for the SQL server and web app must be globally unique.

```
az login
az group create -n booknest-rg -l eastus

az sql server create -g booknest-rg -n <sql-server-name> -l eastus -u sqladmin -p "<StrongPassword1!>"
az sql server firewall-rule create -g booknest-rg -s <sql-server-name> -n AllowAzure --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0
az sql db create -g booknest-rg -s <sql-server-name> -n BookNest --service-objective Basic

az appservice plan create -g booknest-rg -n booknest-plan --sku F1 --is-linux
az webapp create -g booknest-rg -p booknest-plan -n <app-name> --runtime "DOTNETCORE:8.0"

az webapp config connection-string set -g booknest-rg -n <app-name> -t SQLAzure \
  --settings DefaultConnection="Server=tcp:<sql-server-name>.database.windows.net,1433;Database=BookNest;User ID=sqladmin;Password=<StrongPassword1!>;Encrypt=True;TrustServerCertificate=False;"
az webapp config appsettings set -g booknest-rg -n <app-name> --settings Seed__DemoData=true

dotnet publish BookNest/BookNest.csproj -c Release -o publish
cd publish && zip -r ../publish.zip . && cd ..
az webapp deploy -g booknest-rg -n <app-name> --src-path publish.zip --type zip
```

## Troubleshooting

| Symptom | Likely cause and fix |
| --- | --- |
| HTTP 500.30 or blank error page | Check *Log stream* in the portal. Usually the connection string is missing or its type is not SQLAzure |
| "Cannot open server" / firewall error in the log | Turn on "Allow Azure services" for the SQL server |
| Site loads but no demo logins | `Seed__DemoData` not set to `true`. Save the setting, restart the app |
| Old tables / "Invalid column name" | The database was created by an older version. Delete it in the portal and restart the web app so it is recreated |
| First request is slow | Free and serverless tiers pause when idle. Open the site a few minutes before recording or grading |
| Book covers or ISBN lookup do not appear | Open Library may be slow. The app still works with manual entry |

## Security note

`Seed__DemoData=true` creates accounts with a password that is printed in the README, so anyone can log in as librarian on the public site. That is fine for a course demo. Afterwards either delete the web app, or set `Seed__DemoData` to `false`, delete the demo users, and use `Seed__LibrarianEmail` / `Seed__LibrarianPassword` with a strong password.
