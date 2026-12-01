# NeNerede

A mobile-first toolkit for small Turkish businesses (tailors, barbers, restaurants, repair shops).
Each shop gets a QR menu / price list, appointment booking and a WhatsApp order link, managed from a phone.
Customers can also discover nearby shops by city, district and category.

> Status: backend0 runs (provinces, districts, categories, shop list). See `docs/` for the product template and architecture.
> This project replaces the old `WhatWhere` (ASP.NET MVC, .NET 7) prototype in `..\WhatWhere`. The old folder is kept as a reference only.

## Repository layout

```
NeNerede/
  docs/        product template, architecture, roadmap (Turkish)
  backend0/    .NET 10 Web API, version 0 (frozen)
  backend1/    version 1: authentication (frozen)
  backend2/    version 2: shop owner management (current). Next steps go to backend3, backend4, ...
  mobile0/     React Native (Expo) app, version 0 (not created yet)
  web/         small React site for public pages: QR menu, shop page (later)
  SURUMLER.md  version index; every version folder has a SURUM-NOTU.md
```

Work moves forward folder by folder: copy the latest version, change the copy, leave the old one untouched. See [SURUMLER.md](SURUMLER.md).

## Read first

1. [docs/01-SABLON.md](docs/01-SABLON.md) – what the app is, who uses it, screens, plans, MVP scope
2. [docs/02-MIMARI.md](docs/02-MIMARI.md) – stack, folder structure, naming, data model, API, roadmap
3. [docs/03-DESENLER-VE-ARAÇLAR.md](docs/03-DESENLER-VE-ARAÇLAR.md) – design patterns, dependency rules, MVC vs API, tools
4. [docs/adr/](docs/adr/README.md) – architecture decision records (database, data access, payments)
5. [docs/05-OGRENME-REHBERI.md](docs/05-OGRENME-REHBERI.md) – learning guide: every concept explained, the "open a shop" journey step by step, debug labs in Visual Studio
