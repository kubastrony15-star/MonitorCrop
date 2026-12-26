# MonitorCrop · FAQ

[Instrukcja](README.pl.md) · [English](FAQ.md)

### Czy można przyciąć tylko uszkodzony narożnik?

Pulpit Windows jest prostokątny. Porównaj przycięcie od góry i z boku. Wybierz wariant, który zostawia najwięcej sprawnych pikseli i przechodzi walidację.

### Czy mogę ustawić własną rozdzielczość?

Tak. Użyj **+ Dodaj skrót**, aby podać rozmiar pulpitu i wyrównanie, albo wpisz cztery marginesy. Przy sygnale 1920 × 1080 i 322 uszkodzonych kolumnach z lewej wybierz 1598 × 1080 przy X = 322, Y = 0. Zobacz [instrukcję ustawienia obrazu](README.pl.md#ustawienie-obrazu).

Pulpit 1280 × 720 przy sygnale 1080p pozostawi 360 niewykorzystanych wierszy w trybie 1:1. Aby zachować pełną wysokość, wybierz pulpit o wysokości 1080 pikseli.

### Czy potrzebuję SRE?

Tylko jeśli sterownik nie udostępnia potrzebnej rozdzielczości. Po jej dodaniu SRE nie musi działać w tle. Sam błąd 31 nie oznacza braku rozdzielczości. Nawet rozmiar widoczny na liście może nie przejść walidacji. Zobacz [instrukcję SRE](README.pl.md#brak-rozdzielczości-lub-błąd-31).

### Dlaczego Test i Zastosuj są nieaktywne?

Po zmianie marginesów kliknij **Sprawdź**. Przyciski pozostaną nieaktywne, gdy ustawienia już działają, wymiary są nieprawidłowe lub Windows odrzuci konfigurację. Sprawdź komunikat i Diagnostykę.

### Co zrobić, kiedy zniknie obraz?

Nie zatwierdzaj zmiany. Zostaw monitor podłączony i poczekaj na cofnięcie lub naciśnij Esc w aktywnym oknie. W przypadku przerwanej próby lub wcześniej zapisanej zmiany skorzystaj z [instrukcji odzyskiwania](README.pl.md#odzyskiwanie-obrazu).

### Czy przycięcie pozostanie po restarcie lub grze?

Na przetestowanym zestawie z Radeonem pozostało po restarcie Windows, odłączeniu zasilania monitora i zalogowaniu na inne konto lokalne. MonitorCrop nie musiał działać. Skróty i dane odzyskiwania nadal należą do danego konta; użyj Reset na koncie, na którym zapisano pierwotny układ.

Pełny ekran bez ramek zachował przycięcie w D3D11. Wyłączny pełny ekran DXGI rozciągnął obraz. Po wyjściu zapisany układ wrócił sam, ale we wcześniejszej próbie tymczasowy układ nie wrócił. MonitorCrop nie śledzi zakończenia gry. Sprawdź obraz i w razie potrzeby ponownie zastosuj skrót.

### Czy działa na NVIDIA i Intel? Czy obniża odświeżanie?

Przetestowany Radeon RX 7600 XT z AOC C27G2ZE zachował sygnał 240 Hz i mapowanie 1:1. Inny sprzęt nie został potwierdzony. Testy NVIDIA są planowane, ale nie ma daty wydania. Intel również nie był testowany. Zgodność zależy od sterownika; zobacz [wyniki testów](README.pl.md#potwierdzony-sprzęt-i-ograniczenia).

### Jak uruchomić testy lub przygotować wydanie?

Po [kompilacji](README.pl.md#kompilacja-ze-źródeł) polecenie `.\test.ps1` uruchamia testy symulowanych ekranów. `.\test.ps1 -Repeat 30` wykonuje 30 przebiegów, obejmujących rzeczywiste odliczanie 15 sekund, blokady plików, zamknięcie okna i przerwanie procesu nadrzędnego. Seria trwa około dziesięciu minut i zatrzymuje się przy błędzie. `.\test.ps1 -UI` sprawdza interfejs i waliduje lokalne ekrany bez stosowania zmian. Zrzuty są w `bin\checks`.

`.\release.ps1` kompiluje i testuje program z zapakowanych źródeł, następnie tworzy przenośny plik EXE, archiwa ZIP i sumy kontrolne w `dist`. Niczego nie publikuje.

GitHub Actions uruchamia ten sam skrypt dla pull requestów, zmian w gałęzi `main`, uruchomień ręcznych i tagów wersji. Kompilacje z gałęzi i uruchomienia ręczne pozwalają sprawdzić pakiet bez publikacji. Artefakt można pobrać przez siedem dni.

Aby opublikować wydanie, zaktualizuj wersję w `src/AssemblyInfo.cs` i `release.ps1`, a następnie wyślij nowy tag zgodny z wersją produktu w pliku EXE, poprzedzoną literą `v` (np. `v0.2.0-beta`). Po pomyślnych testach GitHub Actions automatycznie opublikuje archiwum ZIP z programem, archiwum ZIP ze źródłami i plik `SHA256SUMS.txt` w repozytorium, do którego wysłano tag. Łącznik w wersji oznacza wydanie wstępne. Przed wysłaniem tagu sprawdź prawa do rozpowszechniania programu.

### Czy program może uruchamiać się razem z Windows?

Po kompilacji ze źródeł dostępny jest opcjonalny autostart dla wszystkich użytkowników. Sprawdź `.\autostart.ps1 -Action Status`. Parametr `-Action Enable` w 64-bitowym PowerShell z uprawnieniami administratora kopiuje EXE do Program Files i rejestruje otwieranie okna po zalogowaniu. `-Action Disable` usuwa wpis, ale zostawia zainstalowany plik. Autostart nie stosuje przycięcia automatycznie.

### Co dołączyć do zgłoszenia błędu?

Wersję programu i kompilację Windows, GPU i wersję sterownika, monitor i złącze, rozmiar sygnału, odświeżanie, marginesy oraz kod błędu API. Usuń z logów i zrzutów numery seryjne, ścieżki urządzeń, nazwy użytkowników i niezwiązane okna. Nie udostępniaj kopii ani dzienników odzyskiwania.
