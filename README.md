# Home Planner

Wspólne planowanie budżetu i zakupów w .NET 10 i Avalonia Browser. Widoki miesięczne i roczne korzystają z jednej bazy Firebase Realtime Database.

## Obsługa

- **Pulpit** pokazuje wpłaty, wydatki, oszczędności i saldo po zobowiązaniach. Wybierz „Cały rok”, aby porównać miesiące. Wydatki obejmują opłacone rachunki. Zarezerwowane środki na pozostałe rachunki są wykazane osobno.
- **Budżet** pozwala przypisywać płatności do skarbonek. Powielenie planu przenosi limity i rachunki, pozostawiając wpłaty i wydatki w poprzednim miesiącu.
- **Zakupy** to wspólna lista. Przy oznaczeniu produktu jako kupiony konto zalogowanego użytkownika wskazuje kupującego. Kwotę można uzupełnić później.
- **Kupione** zawiera zakupy według miesiąca. Wprowadź cenę całego zakupu i przesuń suwak albo wpisz osobne pozycje, przypisując je jednej osobie lub obu po połowie. Suma pozycji jest kwotą zakupu. Podział określa udział w koszcie, a kupujący jest płatnikiem całego zakupu. Rozliczenie nie rejestruje późniejszych zwrotów. Każdy zakup stanowi jeden wydatek budżetu.
- **Cele** pokazują wszystkie wpłaty na cel, niezależnie od miesiąca. Wpłata pomniejsza dostępne środki wybranego miesiąca.
- **Profil** pozwala przełączać motyw na urządzeniu, wylogować się oraz odczytać stare zapasy, jeśli istnieją.

## Wdrożenie

Potrzebne są Node.js, .NET SDK zgodny z global.json oraz wasm-tools. Skrypt bash build.sh przygotowuje strukturę projektów, sprawdza logikę i publikuje stronę do Browser/bin/Release/net10.0-browser/publish/wwwroot. GitHub Actions publikuje main w Pages. Przy samodzielnym wdrożeniu skonfiguruj osobny projekt Firebase, logowanie Google i autoryzowaną domenę. Plik config.json zawiera publiczne ustawienia SDK. Dostęp do /home musi być ograniczony w regułach bazy do zweryfikowanych domowników. Identyfikatory profili w kodzie służą tylko do prezentacji. Wspólny dokument jest aktualizowany przez transakcję sprawdzającą wersję. Po wykryciu konfliktu otwórz formularz ponownie. Po aktualizacji aplikacji zamknij poprzednie wersje na wszystkich urządzeniach.
