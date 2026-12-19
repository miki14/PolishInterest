# Propozycje zmian w projekcie PolishInterest - lista i status

Zrobione punkty są usuwane z listy (historia w gicie); poniżej zostaje tylko to, co jeszcze otwarte.
Legenda: `[ ]` czeka na kolejną iterację, `[x]` zrobione (przy porządkowaniu listy usuwamy je bez zmiany numeracji, więc w numeracji punktów i podpunktów są luki; historia w gicie), `[-]` zamierzone / rozwiązywane inaczej (nie ruszamy).
Zasada: zmiany duże lub ryzykowne najpierw rozpisujemy w planie i dopiero po akceptacji wprowadzamy.

Kod, zmienne itp. piszemy po angielsku. Komentarze w kodzie, dokumentację, commity itp. po polsku.

Uwaga: Nie umieszczać w kodzie odwołań do punktów z tego pliku, ponieważ zamknięte punkty są podczas czyszczenia usuwane.

## Lista zmian

- [ ] **1. Automat aktualizacji zaszytych stóp** (zadanie w GitHub Actions uruchamiane codziennie: pobiera pliki NBP, porównuje z zaszytym archiwum, a przy różnicy podmienia plik (kopia bez zmian), ustawia `EmbeddedRateProvider.VerifiedUpTo` na dzień sprawdzenia, uruchamia testy i publikuje nową wersję poprawkową na NuGet; do rozważenia: daty wejścia w życie w pliku to czwartki, więc być może NBP ogłasza stopę dzień wcześniej i da się wydać paczkę przed jej wejściem w życie; opisać w README, że użytkownicy mogą używać wersji pływającej w `PackageReference` albo Dependabota)
- [ ] **3. Automatyczny publish na NuGet po pushu do main** Zrobione, przetestować

## Plany (do akceptacji przed wdrożeniem)

### Automatyczny publish na NuGet po pushu do main

Wzorujemy się na `publish.yml` z ADM i Synchronizatora (test, wyliczenie wersji, publikacja, dopiero po udanej publikacji commit z wersją i tag), z tymi różnicami, że publikujemy paczkę NuGet, a nie ClickOnce, i logujemy się do nuget.org przez Trusted Publishing (OIDC), bez klucza API w sekretach.

**Plik:** `.github/workflows/publish.yml`, wyzwalacz: push do `main` (nie do `develop`), `paths-ignore: docs/**`, `concurrency` jak w ADM (`cancel-in-progress: false`). Runner: `ubuntu-latest` (repo publiczne, nic nie wymaga Windowsa ani lokalnego runnera).

**Joby:**
1. `test`: checkout, `actions/setup-dotnet` z .NET 11 (testy są na `net11.0`), `dotnet restore`, `dotnet build -c Release --no-restore`, `dotnet test -c Release --no-build`.
2. `version` (po `test`): wylicza następną wersję bez commita i tagu. Najwyższy tag `v.*` (istniejący `v.1.0.0.0` czytamy jako 1.0.0, końcowe zero ignorujemy) i wersja z `PolishInterest.csproj`; jeśli wersja z csproj jest wyższa niż ostatni tag, publikujemy dokładnie ją (tak podbijamy ręcznie minor albo major), w przeciwnym razie numer poprawkowy +1. Pierwszy automatyczny przebieg da więc 1.0.1.
3. `publish-nuget` (po `version`), uprawnienia `contents: read` i `id-token: write`: checkout commita, który przeszedł testy; `dotnet pack PolishInterest/PolishInterest.csproj -c Release -p:Version=<wersja> -p:ContinuousIntegrationBuild=true -o artifacts`; `NuGet/login@v1` z nazwą użytkownika nuget.org; `dotnet nuget push artifacts/*.nupkg --skip-duplicate` z tymczasowym kluczem (razem z symbolami `.snupkg`). Klucz jest jednorazowy i ważny około godziny, więc login jest tuż przed pushem.
4. `tag-version` (po `publish-nuget`), uprawnienia `contents: write`: przerywa z błędem, jeśli `origin/main` poszedł do przodu od czasu testów (wtedy wersja jest już na NuGet, a commit i tag trzeba dodać ręcznie, jak w ADM); wpisuje wersję do `<Version>` w csproj, commit `Podbicie wersji do v.X.Y.Z` jako `github-actions`, push do `main`, tag `v.X.Y.Z` na nowym commicie i push tagu.

**Zachowanie:** commit z podbiciem wersji jest pushowany tokenem `GITHUB_TOKEN`, więc nie uruchamia workflow ponownie (brak pętli). Każdy push do `main` poza `docs/**` wydaje nową wersję poprawkową, tak jak w ADM. Jeśli `main` ma ochronę gałęzi, trzeba pozwolić `github-actions` na push, inaczej job `tag-version` się nie powiedzie.

**Konfiguracja ręczna na nuget.org (robi użytkownik):** Trusted Publishing, nowa polityka: właściciel pakietu (konto użytkownika), właściciel repozytorium `miki14`, repozytorium `PolishInterest`, plik workflow `publish.yml`, środowisko puste. Nazwa użytkownika (nie e-mail) trafia do `NuGet/login`. Polityka staje się trwale aktywna po pierwszym udanym logowaniu; jeśli pierwszy przebieg nastąpi później niż po 7 dniach, trzeba ją ponownie aktywować na stronie Trusted Publishing. Żadnych sekretów w GitHubie nie trzeba dodawać.

**Poza zakresem:** automat aktualizacji stóp (osobny punkt listy) skorzysta z tego workflow później.