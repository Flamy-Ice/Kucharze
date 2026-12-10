# burgerlevels — restauracja burgerowa

Scena: `Assets/Project/Scenes/Levels/burgerlevels.unity` (dawniej burger1/BurgerRestaurant, zachowany GUID).
Pierwsze trzy pola lobby wybierają warianty **Burger 3/5/7 min** tej samej restauracji, bez lokalnej postaci i bez drugiego NetworkManagera. Uruchom Main Menu, utwórz lobby, dołącz drugą osobą, wybierz wariant i wejdźcie razem do strefy startowej na 5 s. Sama scena otwarta przez Play nie tworzy lokalnego gracza. Burger pozostaje niezależnym przykładem do pracy nad mechanikami. Profile: [Levels.md](Levels.md).

## Układ

- 11 × 8 przylegających kafelków po 2 m: 22 × 16 m. Układ inspirowany dostarczonymi referencjami: sala po lewej i kompaktowa kuchnia po prawej.
- Kuchnia: lodówka (1, 4), dwie kuchenki (2, 4)/(3, 4), bułki (4, 4), blaty przy prawej ścianie oraz matcha (5, 0). Stojak z 10 talerzami jest przy spawnach w komórce (2, 1), czyli na pozycji świata (4, 0, 2). Zlew (2, −3) i śmietnik (3, −3) pozostają w dolnym ciągu zmywania. Stojak pokazuje tylko licznik dostępnych czystych naczyń, np. **10/10**.
- Pionowa zielona ściana o wysokości 1,6 m oddziela pomieszczenia na X = −1 m. Jedyne przejście ma szerokość jednego kafelka (2 m), przy Z = −2 m. Pozostałe przerwy w ścianie wypełnia wydawka: można przekazywać przedmioty, ale nie przechodzić.
- Dwupolowa wydawka w komórkach (0, 0) i (0, 1) leży tuż nad przejściem. Blaty zachowują zwykłe reguły przechowywania i składania, bez napisów i ograniczeń typu jedzenia.
- Sala ma trzy stoliki przy (−3, 3), (−3, 0), (−3, −2), z miejscem na podejście i obsługę. Ruch skupia się przy wydawce oraz przejściu; dotychczasowe przepychanie i dash działają bez zmian.
- Niskie ściany od strony kamery zapewniają widoczność. Każda ściana, również przegroda, ma pełną kolizję 2,48 m wysokości i 0,22 m grubości, niezależną od rozmiaru grafiki. Usunięto dekoracyjne napisy SERVICE, DISH RETURN i BURGER HOUSE; informacje o zamówieniach nadal należą do istniejącego UI rozgrywki.

## Obsługa

Przygotuj zwykłego lub magicznego burgera zgodnie z [Assembly.md](Assembly.md) i przekaż go przez ladę. Zanieś dokładnie zamówione danie na czystym talerzu do stolika. Po posiłku odbierz brudny talerz, odłóż do zlewu, umyj przytrzymując pracę i ręcznie zwróć na stojak. Obowiązują istniejące reguły [Dining.md](Dining.md); pula naczyń jest wspólna dla wszystkich stolików.

Poziom ma [trzyminutową zmianę, kolejkę i cierpliwość](ServiceLoop.md): dolny zegar 3:00, nowy klient co 10 s, namysł, ręczne zebranie zamówienia i Game Over po utracie cierpliwości. Dawny harmonogram sześciu gości jest tu wyłączony. Przed salą jest miejsce oczekiwania i wejście w przedniej ścianie. Zegar, goście, naczynia i stanowiska używają istniejących adapterów serwerowych.

## Start online

`Chef Spawn Markers > Lobby Layout > Room Spawns` zawiera cztery punkty w kuchni: (4, 1.08, 0), (6, 1.08, 0), (4, 1.08, 4), (6, 1.08, 4). Istniejący przydział slotów lobby umieszcza tam uczestników po wspólnym załadowaniu sceny. Gracze zachowują swoje sieciowe obiekty, właścicieli, kolory i nicki. LobbyPlayer ma wspólny katalog składników, noszenie, pracę i adapter interakcji. Przedmioty w rękach i aktywna praca są czyszczone przy zmianie sceny.

Trzy sceny Levels są włączone we wspólnej liście scen Windows/Android. Wszystkie dziewięć pól lobby jest podłączonych: trzy warianty burgerów, trzy pizzy i trzy kebaba. Wszyscy uczestnicy muszą używać aktualnego, tego samego buildu.

Podczas odbudowy kafelków RestaurantOnlineAuthoring ponownie dodaje adaptery do stanowisk tylko w scenach z RestaurantDiningServiceNetwork. Zwykłe prefaby i lokalne przykłady nie otrzymują adapterów. Nie edytuj komponentów wygenerowanego wyposażenia ręcznie. `BurgerLevelOnlineSetup.ValidateBatch` sprawdza zapisaną konfigurację, a jawny deweloperski `-burger1-online-probe` służy do testu rzeczywistych peerów.

## Edycja

1. Rozwiń **Restaurant - Editable Tiles** i wybierz `Tile_x_z`.
2. W Inspectorze ustaw Floor, Equipment, Quarter Turns i ściany. Wygląd aktualizuje istniejący system podglądu; nie zmieniaj dzieci generowanych kafelków.
3. Kopiuj kafelki narzędziem kierunkowym w Inspectorze. Położenie pozostaje na siatce; kamera automatycznie obejmuje nowy obrys.
4. **Architecture and Wayfinding** zawiera dekoracyjne rośliny, bez colliderów blokujących interakcje. Ściana działowa jest konfiguracją West kafelków w kolumnie X = 0, nie osobnym ręcznie ustawionym blokiem. Wizualizacje i materiały zastępcze znajdują się w `Placeholders/Restaurant/BurgerRestaurant`; definicje podłóg i PartitionWall w `Gameplay/Restaurant/BurgerRestaurant`.
5. Zapisz przez **File > Save**. Nowy wariant twórz przez **File > Save As…**. Narzędzie **Tools > Kucharze > Restaurant > Create Burger Restaurant** tworzy scenę tylko raz i odmawia nadpisania istniejącej.

Kamera zachowuje perspektywę z lobby (FOV 25°, nachylenie 45°), z płynnym ograniczonym przesunięciem i automatycznym kadrowaniem. Zmiana układu nie wymaga modyfikowania kodu gotowania ani kamery.
