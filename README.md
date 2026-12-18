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
U Development okruženju, ako `Smtp:Host` nije podešen, mailovi se ispisuju u log.

Za testni server i produkciju u postavkama hostinga podesi `Cors__AllowedOrigins__0` na HTTPS adresu frontenda, `Shop__DownloadLinkBaseUrl` na adresu frontenda s putanjom `/preuzimanje` i `Shop__AdminNotificationEmail` na adresu za obavijesti. Frontend koristi `NEXT_PUBLIC_API_URL` postavljen prije builda. SMTP podatke podesi kroz `Smtp__Host`, `Smtp__Port`, `Smtp__Username`, `Smtp__Password` i `Smtp__FromEmail`. Za probu pošalji upit i napravi testnu kupovinu u razvojnom okruženju pa provjeri poruke kod SMTP pružatelja i u inboxu.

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
| GET/POST | `/api/admin/guides/{id}/file` | preuzimanje najnovijeg PDF-a / upload (multipart, polje `file`) |

Samo u Development okruženju: `POST /api/orders/{orderNumber}/dev-mark-paid` simulira uspješno plaćanje.

Novac je uvijek cijeli broj u feninzima (`2900` = 29,00 KM). Greške imaju oblik `{ "statusCode": 404, "message": "..." }`.

## Tok kupovine

1. `POST /api/orders` → narudžba `Pending`.
2. Ako je Monri uključen, odgovor sadrži potpisanu WebPay formu. Frontend šalje formu Monriju kao POST. Cijena i valuta se uzimaju iz narudžbe.
3. Monri callback potvrđuje jednokratnu kupovinu. Backend provjerava potpis, status, iznos, valutu i okruženje narudžbe, upisuje Monri ID i postavlja `Paid`. Nakon što SMTP prihvati kupčev mail, u bazi ostaje hash za provjeru linka. Aplikacija ponavlja neuspjelo slanje pri pokretanju i svakih pet minuta.
4. Link važi `Shop:DownloadLinkValidDays` dana, najviše `Shop:MaxDownloads` preuzimanja.
5. Pending narudžbe starije od `Shop:PendingOrderExpiryMinutes` background job prebacuje u `Expired` (svakih 5 min).

## Monri WebPay Redirect

Testiraj na zasebnom HTTPS frontendu i backendu s odvojenom PostgreSQL bazom. Frontend mora biti izgrađen s `NEXT_PUBLIC_API_URL` testnog backenda. Na backendu podesi CORS za testni frontend i URL za preuzimanje na njegovu putanju `/preuzimanje`.

### Prvi deploy testnog backenda

1. Na hostingu koji podržava Docker izaberi granu s Monri izmjenama i koristi `Dockerfile` iz korijena repozitorija. Aplikacija sluša na internom HTTP portu `10000`. Hosting izlaže javni HTTPS i prosljeđuje zahtjeve aplikaciji.
2. Poveži zasebnu PostgreSQL bazu. U tajne postavke servisa unesi `ConnectionStrings__PostgresConnection` u formatu `Host=...;Port=5432;Database=...;Username=...;Password=...` prema podacima pružatelja. Migracije se primjenjuju pri pokretanju.
3. Postavi `ASPNETCORE_ENVIRONMENT=Production`, zaseban `Jwt__SecretKey` od najmanje 32 znaka i testne `AdminSeed__Email` i `AdminSeed__Password`. Za prvi deploy ostavi `Monri__Mode=Disabled`. Javni `GET /` treba prikazati `Moja spavalica API`, a `GET /api/payments/monri/mode` treba prikazati `Disabled`.
4. U testnom frontend deployu postavi `NEXT_PUBLIC_API_URL` na javni HTTPS URL tog backenda i ponovi build. Na backendu postavi `Cors__AllowedOrigins__0` na HTTPS adresu testnog frontenda, bez završne kose crte, i `Shop__DownloadLinkBaseUrl` na tu adresu s putanjom `/preuzimanje`.
5. Provjeri SMTP s testnim primateljima. Kad su backend i frontend dostupni putem HTTPS-a, upiši sandbox postavke iz tabele ispod i prebaci `Monri__Mode` na `Test`.

| Postavka backenda | Vrijednost |
|---|---|
| `Monri__Mode` | `Disabled` lokalno bez Monrija, `Test` za sandbox, `Live` nakon odobrenja Monrija |
| `Monri__MerchantKey` | WebPay ključ iz merchant portala, spremljen u tajne postavke hostinga |
| `Monri__AuthenticityToken` | WebPay token iz merchant portala |
| `Monri__FrontendOrigin` | HTTPS adresa frontenda bez putanje |

U Monri merchant postavkama unesi odgovarajuće adrese iz istog okruženja.

| Monri postavka | Putanja |
|---|---|
| Success URL | `/api/payments/monri/return` na backendu. Uključi **Redirect to success URL**. |
| Cancel URL | `/#vodici` na frontendu. Pri kupovini forma šalje i povratak na konkretnu narudžbu. |
| Callback URL | `/api/payments/monri/callback` na backendu. Endpoint mora biti dostupan Monriju putem HTTPS-a. |

Sandbox prikazuje obavijest kod javne liste vodiča i u formi za kupovinu. Koristi Monrijeve testne kartice. Provjeri uspjeh, odbijanje na Monri formi, izlazak putem Cancel, ponovljeni callback i e-mail s PDF linkom. Povratak kupca samo prikazuje status. Ako je kartica odbijena, standardni Redirect nudi novi pokušaj na Monri formi.

Prije inspekcije dopuni odobrene informacije o trgovcu, uslove i povrate, privatnost, izjavu o sigurnosti plaćanja i logotipe kartica ugovorenih s bankom. Prelazak na `Live` zahtijeva zasebne produkcijske ključeve, adrese i bazu. [Monri Redirect upute](https://docs.monri.com/docs/en/form-redirect) · [Web shop checklist](https://docs.monri.com/docs/en/webshop-compliance-instructions)
