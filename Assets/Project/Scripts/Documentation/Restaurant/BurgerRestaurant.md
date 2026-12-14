# burgerlevels — restauracja burgerowa

Scena: `Assets/Project/Scenes/Levels/burgerlevels.unity` (dawniej burger1/BurgerRestaurant, zachowany GUID).
Pierwsze trzy pola lobby wybierają **Burger Easy**, **Burger Normal** i **Burger Hard** w tej samej restauracji. Uruchom Main Menu, utwórz lobby, dołącz drugą osobą, wybierz wariant i wejdźcie razem do strefy startowej na 5 s. Graczy tworzy sesja online. [Profile poziomów](Levels.md).

## Układ

- 11 × 8 przylegających kafelków po 2 m: 22 × 16 m. Układ inspirowany dostarczonymi referencjami: sala po lewej i kompaktowa kuchnia po prawej.
- Kuchnia ma lodówkę (1, 4), dwie kuchenki (2, 4)/(3, 4), bułki (4, 4), blaty przy prawej ścianie i matchę (5, 0). Stojak z sześcioma talerzami jest przy spawnach w komórce (2, 1), czyli na pozycji świata (4, 0, 2). Zlew (2, −3) i śmietnik (3, −3) są w dolnym ciągu zmywania. Na stojaku widać sześć czystych naczyń na początku zmiany.
- Pionowa zielona ściana o wysokości 1,6 m oddziela pomieszczenia na X = −1 m. Jedyne przejście ma szerokość jednego kafelka (2 m), przy Z = −2 m. Pozostałe przerwy w ścianie wypełnia wydawka: można przekazywać przedmioty, ale nie przechodzić.
- Dwupolowa wydawka w komórkach (0, 0) i (0, 1) leży tuż nad przejściem. Blaty zachowują zwykłe reguły przechowywania i składania, bez napisów i ograniczeń typu jedzenia.
- Sala ma trzy stoliki przy (−3, 3), (−3, 0), (−3, −2), z miejscem na podejście i obsługę. Ruch skupia się przy wydawce oraz przejściu; dotychczasowe przepychanie i dash działają bez zmian.
- Niskie ściany od strony kamery zapewniają widoczność. Każda ściana, również przegroda, ma pełną kolizję 2,48 m wysokości i 0,22 m grubości, niezależną od rozmiaru grafiki. Usunięto dekoracyjne napisy SERVICE, DISH RETURN i BURGER HOUSE; informacje o zamówieniach nadal należą do istniejącego UI rozgrywki.

## Obsługa

Przygotuj zwykłego lub magicznego burgera zgodnie z [Assembly.md](Assembly.md) i przekaż go przez ladę. Zanieś dokładnie zamówione danie na czystym talerzu do stolika. Po posiłku odbierz brudny talerz, odłóż do zlewu, umyj przytrzymując pracę i ręcznie zwróć na stojak. Obowiązują istniejące reguły [Dining.md](Dining.md); pula naczyń jest wspólna dla wszystkich stolików.

W Burger Easy dolny zegar startuje od 3:00, pierwszy klient pojawia się po 5 s, a kolejni co 22 s. Normal przyspiesza przyjścia do 19 s, a Hard do 16 s. Przed salą jest miejsce oczekiwania i wejście w przedniej ścianie. Czas, goście, naczynia i stanowiska są kontrolowane przez serwer. [Pętla obsługi](ServiceLoop.md).

## Start online

`Chef Spawn Markers > Lobby Layout > Room Spawns` zawiera cztery punkty w kuchni: (4, 1.08, 0), (6, 1.08, 0), (4, 1.08, 4), (6, 1.08, 4). Istniejący przydział slotów lobby umieszcza tam uczestników po wspólnym załadowaniu sceny. Gracze zachowują swoje sieciowe obiekty, właścicieli, kolory i nicki. LobbyPlayer ma wspólny katalog składników, noszenie, pracę i adapter interakcji. Przedmioty w rękach i aktywna praca są czyszczone przy zmianie sceny.

Trzy sceny Levels są włączone we wspólnej liście scen Windows/Android. Wszystkie dziewięć pól lobby jest podłączonych: trzy warianty burgerów, trzy pizzy i trzy kebaba. Wszyscy uczestnicy muszą używać aktualnego, tego samego buildu.

Podczas odbudowy kafelków RestaurantOnlineAuthoring ponownie dodaje adaptery do stanowisk w scenach z RestaurantDiningServiceNetwork. Edytuj wyposażenie przez kafelki. [Wyniki wykonanych sprawdzeń](../Movement/Validation.md).

## Edycja

1. Rozwiń **Restaurant - Editable Tiles** i wybierz `Tile_x_z`.
2. W Inspectorze ustaw Floor, Equipment, Quarter Turns i ściany. Wygląd aktualizuje istniejący system podglądu; nie zmieniaj dzieci generowanych kafelków.
3. Kopiuj kafelki narzędziem kierunkowym w Inspectorze. Położenie pozostaje na siatce; kamera automatycznie obejmuje nowy obrys.
4. **Architecture and Wayfinding** zawiera dekoracyjne rośliny, bez colliderów blokujących interakcje. Ściana działowa jest konfiguracją West kafelków w kolumnie X = 0, nie osobnym ręcznie ustawionym blokiem. Wizualizacje i materiały zastępcze znajdują się w `Placeholders/Restaurant/BurgerRestaurant`; definicje podłóg i PartitionWall w `Gameplay/Restaurant/BurgerRestaurant`.
5. Zapisz przez **File > Save**. Nowy wariant twórz przez **File > Save As…**. Narzędzie **Tools > Kucharze > Restaurant > Create Burger Restaurant** tworzy scenę tylko raz i odmawia nadpisania istniejącej.

Kamera zachowuje perspektywę z lobby (FOV 25°, nachylenie 45°), z płynnym ograniczonym przesunięciem i automatycznym kadrowaniem. Zmiana układu nie wymaga modyfikowania kodu gotowania ani kamery.
