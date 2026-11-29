# Moja spavalica API

ASP.NET Core 10 + EF Core + PostgreSQL. Jedan projekat, foldere prati Generalka, ali bez repository/manager slojeva i AutoMappera:
`Controller → Service → AppDbContext`.

```
Domain/          modeli, enum, EF konfiguracije, AppDbContext
Application/     DTO-ovi, servisi (logika), izuzeci, config modeli, email šabloni
Infrastructure/  SMTP slanje maila, registracija servisa, exception middleware, background job
Presentation/    kontroleri
Migrations/      EF migracije
```

## Pokretanje lokalno

1. `createdb mojaspavalica_dev`
2. Napravi `appsettings.Development.json` (nije u gitu) sa connection stringom, `Jwt:SecretKey` (min 32 znaka), `AdminSeed` i `Shop:DownloadLinkBaseUrl`.
3. `dotnet run --launch-profile http` → Swagger na http://localhost:5080/swagger

Migracije se primjenjuju i admin se kreira automatski pri pokretanju (ako ga nema).
Ako `Smtp:Host` nije podešen, mailovi se samo ispisuju u log.

Nova migracija: `dotnet ef migrations add ImeMigracije`

## Endpointi

Javni:

| Metoda | Ruta | Opis |
|---|---|---|
| GET | `/api/guides` | aktivni vodiči koji imaju PDF |
| POST | `/api/orders` | forma za kupovinu → Pending narudžba, vraća `orderNumber` |
| GET | `/api/orders/{orderNumber}` | status narudžbe (stranica nakon plaćanja) |
| GET | `/api/downloads/{token}` | preuzimanje PDF-a (link iz maila) |
| POST | `/api/consultations` | upit za konsultacije (mail adminu + potvrda klijentu) |
| POST | `/api/auth/login` | admin prijava → JWT |

Admin (`Authorization: Bearer <token>`):

| Metoda | Ruta | Opis |
|---|---|---|
| GET | `/api/admin/dashboard` | broj prodatih vodiča, prihod, kupci |
| GET | `/api/admin/customers` | kupci sa bar jednom plaćenom narudžbom |
| GET | `/api/admin/orders?status=Paid` | narudžbe (status opcionalan) |
| GET/POST | `/api/admin/guides` | lista / novi vodič |
| GET/PUT | `/api/admin/guides/{id}` | detalji / izmjena |
| POST | `/api/admin/guides/{id}/file` | upload PDF-a (multipart, polje `file`) |

Samo u Development okruženju: `POST /api/orders/{orderNumber}/dev-mark-paid` simulira uspješno plaćanje.

Novac je uvijek cijeli broj u feninzima (`2900` = 29,00 KM). Greške imaju oblik `{ "statusCode": 404, "message": "..." }`.

## Tok kupovine

1. `POST /api/orders` → narudžba `Pending`.
2. *(Monri, radi se zajedno)* preusmjeravanje na Monri; callback poziva `OrderService.MarkOrderAsPaidAsync(orderNumber)`.
3. `MarkOrderAsPaidAsync` postavlja `Paid`, pravi token za preuzimanje (u bazi samo SHA-256 hash), šalje kupcu link i adminu obavještenje.
4. Link važi `Shop:DownloadLinkValidDays` dana, najviše `Shop:MaxDownloads` preuzimanja.
5. Pending narudžbe starije od `Shop:PendingOrderExpiryMinutes` background job prebacuje u `Expired` (svakih 5 min).
