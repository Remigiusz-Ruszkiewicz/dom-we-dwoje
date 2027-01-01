# Razem • Dom we dwoje

Aplikacja dla dwóch osób w .NET 10 i Avalonia 11.3.22. Interfejs w języku polskim, kwoty w PLN. Widok telefonu ma pięć zakładek. Wersja przeglądarkowa wymaga Firebase. Dane domowe nie trafiają do repozytorium.

## Pierwsze użycie

1. W profilu ustawcie imiona. Przy wpłatach, rachunkach i zakupach wybierzcie odpowiednią osobę. Imiona w profilu są wspólnymi etykietami, wybór osoby jest ręczny.
2. Na ekranie startowym ustaw miesiąc i dodaj wpłaty. W Budżecie utwórz skarbonki z limitami. Rachunki i wydatki mogą być przypisane do jednej skarbonki lub pozostać poza nimi. Kopiowanie planu przenosi limity i rachunki bez wpłat i bez statusu opłacenia. Dzień 31 oznacza ostatni dzień w krótszym miesiącu.
3. Na ekranie startowym od wpłat odejmowane są wszystkie rachunki, wydatki i wpłaty na cele. Limity nie obciążają salda drugi raz. Budżet pokazuje również kwotę po zarezerwowaniu limitów. Przekroczenie limitu widać w skarbonce.
4. W Zakupach wpisz nazwę, ilość, jednostkę, kategorię i kupującego. „Kupione” przenosi produkt do zapasów. Koszt paragonu dodaj jako wydatek. Stan po zużyciu zmień w Zapasach. Identyfikacja produktu używa nazwy i jednostki, bez przeliczania g na kg. Kategorie można wpisywać samodzielnie.
5. Cele są wspólne dla wszystkich miesięcy. Wybierz miesiąc na ekranie startowym przed odłożeniem pieniędzy na cel.

## Uruchamianie

Projekt korzysta z .NET 10, Avalonia Browser i Firebase Realtime Database. Polecenie bash build.sh układa pliki w katalogach projektów, uruchamia testy i publikuje stronę do Browser/bin/Release/net10.0-browser/publish/wwwroot. Potrzebne są Node.js, SDK wskazane w global.json oraz dotnet workload install wasm-tools. Udostępnij wynik przez HTTPS. W GitHub Actions proces uruchamia się po każdej zmianie main.

Plik config.json zawiera publiczne identyfikatory SDK. Dostęp do /home jest ograniczony prywatnymi regułami Firebase do dwóch zweryfikowanych kont Google. Przy własnym wdrożeniu użyj osobnego projektu Firebase i własnej konfiguracji. Włącz Google w Authentication, dodaj domenę Pages do Authorized domains i skonfiguruj reguły przed pierwszym użyciem. Nie publikuj adresów domowników ani kluczy administracyjnych.

Wspólny dokument w /home ma licznik wersji. Nasłuch onValue dostarcza zmiany. Transakcja odrzuca zapis oparty na starszej wersji. Przy konflikcie otwórz formularz ponownie. Podczas utraty łączności ostatnie dane mogą być nieaktualne. Rozpoczęty zapis może oczekiwać na ponowne połączenie. Limit dokumentu to 2 mln znaków, każda zmiana przesyła cały dokument.
