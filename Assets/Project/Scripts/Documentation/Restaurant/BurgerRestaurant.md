# BurgerRestaurant — pierwszy układ restauracji

Scena: `Assets/Project/Placeholders/Scenes/Restaurant/BurgerRestaurant.unity`.
Otwórz ją w **Project > Assets > Project > Placeholders > Scenes > Restaurant**, następnie wybierz **Play**.
Oryginalna scena Burger pozostaje osobnym przykładem mechanik. Nowa scena korzysta z jej gracza, sterowania, HUD-u, kamery i usług restauracji, bez zmieniania wspólnych prefabów.

## Układ

- 11 × 8 przylegających kafelków po 2 m: 22 × 16 m. Układ inspirowany dostarczonymi referencjami: sala po lewej i kompaktowa kuchnia po prawej.
- Kuchnia: lodówka (1, 4), dwie kuchenki (2, 4)/(3, 4), bułki (4, 4), blaty przy prawej ścianie oraz matcha (5, 0). Stojak z 10 talerzami (1, −3), zlew (2, −3) i śmietnik (3, −3) tworzą dolny ciąg zmywania. Środek kuchni pozostaje wolny, bez wysp i wymuszonych objazdów.
- Pionowa zielona ściana o wysokości 1,6 m oddziela pomieszczenia na X = −1 m. Jedyne przejście ma szerokość jednego kafelka (2 m), przy Z = −2 m. Pozostałe przerwy w ścianie wypełnia wydawka: można przekazywać przedmioty, ale nie przechodzić.
- Dwupolowa wydawka w komórkach (0, 0) i (0, 1) leży tuż nad przejściem. Blaty zachowują zwykłe reguły przechowywania i składania, bez napisów i ograniczeń typu jedzenia.
- Sala ma trzy stoliki przy (−3, 3), (−3, 0), (−3, −2), z miejscem na podejście i obsługę. Ruch skupia się przy wydawce oraz przejściu; dotychczasowe przepychanie i dash działają bez zmian.
- Niskie ściany od strony kamery zapewniają widoczność i zatrzymują postać na podłodze. Usunięto dekoracyjne napisy SERVICE, DISH RETURN i BURGER HOUSE; informacje o zamówieniach nadal należą do istniejącego UI rozgrywki.

## Obsługa

Przygotuj zwykłego lub magicznego burgera zgodnie z [Assembly.md](Assembly.md) i przekaż go przez ladę. Zanieś dokładnie zamówione danie na czystym talerzu do stolika. Po posiłku odbierz brudny talerz, odłóż do zlewu, umyj przytrzymując pracę i ręcznie zwróć na stojak. Obowiązują istniejące reguły [Dining.md](Dining.md); pula naczyń jest wspólna dla wszystkich stolików.

BurgerRestaurant ma teraz [trzyminutową zmianę, kolejkę i cierpliwość](ServiceLoop.md): dolny zegar 3:00, nowy klient co 10 s, namysł, ręczne zebranie zamówienia i Game Over po utracie cierpliwości. Dawny harmonogram sześciu gości jest tu wyłączony. Przed salą dodano miejsce oczekiwania i wejście w przedniej ścianie. Scena zachowuje jednego lokalnego gracza do pracy w edytorze; cztery puste Chef Spawn są znacznikami. Integracja z lobby pozostaje osobnym etapem.

## Edycja

1. Rozwiń **Restaurant - Editable Tiles** i wybierz `Tile_x_z`.
2. W Inspectorze ustaw Floor, Equipment, Quarter Turns i ściany. Wygląd aktualizuje istniejący system podglądu; nie zmieniaj dzieci generowanych kafelków.
3. Kopiuj kafelki narzędziem kierunkowym w Inspectorze. Położenie pozostaje na siatce; kamera automatycznie obejmuje nowy obrys.
4. **Architecture and Wayfinding** zawiera dekoracyjne rośliny, bez colliderów blokujących interakcje. Ściana działowa jest konfiguracją West kafelków w kolumnie X = 0, nie osobnym ręcznie ustawionym blokiem. Wizualizacje i materiały zastępcze znajdują się w `Placeholders/Restaurant/BurgerRestaurant`; definicje podłóg i PartitionWall w `Gameplay/Restaurant/BurgerRestaurant`.
5. Zapisz przez **File > Save**. Nowy wariant twórz przez **File > Save As…**. Narzędzie **Tools > Kucharze > Restaurant > Create Burger Restaurant** tworzy scenę tylko raz i odmawia nadpisania istniejącej.

Kamera zachowuje perspektywę z lobby (FOV 25°, nachylenie 45°), z płynnym ograniczonym przesunięciem i automatycznym kadrowaniem. Zmiana układu nie wymaga modyfikowania kodu gotowania ani kamery.
