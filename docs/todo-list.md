# Propozycje zmian w projekcie PolishInterest - lista i status

Zrobione punkty są usuwane z listy (historia w gicie); poniżej zostaje tylko to, co jeszcze otwarte.
Legenda: `[ ]` czeka na kolejną iterację, `[x]` zrobione (przy porządkowaniu listy usuwamy je bez zmiany numeracji, więc w numeracji punktów i podpunktów są luki; historia w gicie), `[-]` zamierzone / rozwiązywane inaczej (nie ruszamy).
Zasada: zmiany duże lub ryzykowne najpierw rozpisujemy w planie i dopiero po akceptacji wprowadzamy.

Kod, zmienne itp. piszemy po angielsku. Komentarze w kodzie, dokumentację, commity itp. po polsku.

Uwaga: Nie umieszczać w kodzie odwołań do punktów z tego pliku, ponieważ zamknięte punkty są podczas czyszczenia usuwane.

## Lista zmian

- [ ] **1. Automat aktualizacji zaszytych stóp** (zadanie w GitHub Actions uruchamiane codziennie: pobiera pliki NBP, porównuje z zaszytym archiwum, a przy różnicy podmienia plik (kopia bez zmian), ustawia `EmbeddedRateProvider.VerifiedUpTo` na dzień sprawdzenia, uruchamia testy i publikuje nową wersję poprawkową na NuGet; do rozważenia: daty wejścia w życie w pliku to czwartki, więc być może NBP ogłasza stopę dzień wcześniej i da się wydać paczkę przed jej wejściem w życie; opisać w README, że użytkownicy mogą używać wersji pływającej w `PackageReference` albo Dependabota)
- [-] **2. Nazwa i podział biblioteki** (decyzja 2026-12-19: na 1.0 kalendarz jest wewnętrzny (`internal`), a podział na dwie biblioteki robimy dopiero po 1.0, więc punkt nie blokuje publikacji; dodanie nowych publicznych klas po 1.0 nie łamie API; rekomendacja: dwie biblioteki, szczegóły w sekcji Plany, do akceptacji; do rozważenia przed publikacją na NuGet: zostaje PolishInterest czy zmieniamy nazwę na ogólniejszą, która obejmie odsetki i dni wolne, czy rozbijamy to na dwie osobne biblioteki, odsetki oraz kalendarz dni wolnych `PolishHolidays`; sprawdzenie gotowych bibliotek z NuGet (2026-12-19): `Szyb.PolishHolidays` (tylko Polska, wersja 2.0.1 z grudnia 2024, targetuje .NETStandard 1.0, niewielka liczba pobrań, trzeba by sprawdzić, czy zna Wigilię jako dzień wolny od 2025), `PublicHoliday` (wiele krajów, klasa `PolandPublicHoliday`, API zbliżone do zatwierdzonego `PolishCalendar`, aktywnie rozwijana, licencji i targetów nie sprawdzono), `Nager.Date` (aktualne wersje wymagają klucza licencyjnego, odpada); wniosek: zostajemy przy własnym kalendarzu z testami, bo gotowa biblioteka oznaczałaby zależność w naszej paczce od małego, rzadko aktualizowanego projektu, a własny kod mamy już napisany i przetestowany; gotowe biblioteki zostają tylko jako ewentualne porównanie wyników w testach)
- [ ] **3. Automatyczny publish na NuGet po pushu do main**
- [x] **20. Publikacja na NuGet** (zrobione 2026-12-19: biblioteka opublikowana w wersji 1.0.0; sekcja "Użycie" w README, wersja 1.0.0, autor, adres repozytorium i SourceLink w csproj, kalendarz świąt ukryty jako `internal`; licencja MIT (plik `LICENSE` w repo, `PackageLicenseExpression` w csproj i sekcja w README))
- [x] **29. Wydanie 1.0** (zrobione 2026-12-19: biblioteka opublikowana na NuGet w wersji 1.0.0; wcześniej: nazwa wolna na nuget.org, `dotnet build -c Release`, `dotnet test` i `dotnet pack` przeszły (powstały `PolishInterest.1.0.0.nupkg` i `.snupkg`); pierwotna kolejność: punkty 23-28 (zrobione), sprawdzenie, czy nazwa PolishInterest jest wolna na nuget.org, `dotnet build -c Release`, `dotnet test`, `dotnet pack`, przegląd zawartości paczki, dopiero potem publikacja)


## Plany (do akceptacji przed wdrożeniem)