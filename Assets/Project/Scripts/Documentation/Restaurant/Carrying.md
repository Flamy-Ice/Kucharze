# Punkt trzymania przedmiotów

RestaurantCarrier przechowuje jeden przedmiot, zasięg interakcji i opcjonalny **Carry Point**. RestaurantItemView tylko przedstawia jego wygląd. Ustawienie punktu nie zmienia własności, kolizji, ruchu ani przepisu.

## Dopasowanie w Unity

1. W Burger rozwiń postać, następnie wizualny model używany przez PlayerRotation i wybierz **CarryPoint**. Obie postacie mają własny punkt; prefab InteractionPlayer również zapisuje własny.
2. Przesuń punkt narzędziem Move przed tułów i ustaw wysokość. Możesz również obrócić go narzędziem Rotate. Pozycja i obrót przedmiotu będą odpowiadać temu punktowi.
3. RestaurantCarrier na głównym obiekcie gracza ma pole **Carry Point** wskazujące ten Transform. Możesz przypisać własny punkt, o ile należy do tej samej postaci.
4. Zapisz scenę lub zastosuj zmianę do odpowiedniego prefabu. Kolejne przygotowanie przykładu nie przestawia istniejącego punktu i nie tworzy drugiego.

W produkcyjnym prefabie LobbyPlayer punkt noszenia znajduje się 0,95 m nad punktem głównym postaci i 0,65 m przed nim, centralnie między dłońmi. W Inspectorze ustaw **CarryPoint > Local Position** na około **(0, 1, 0.58036)**. Skala obiektu nadrzędnego zamienia te wartości na podane odległości w świecie. Punkt jest pod modelem obracanym przez PlayerRotation i podąża za wybranym kierunkiem także przy zablokowanym ruchu. Skala punktu nie zmienia skali modelu przedmiotu.

Gdy Carry Point nie jest przypisany, **Carry Offset** używa tych samych współrzędnych względem środka gracza i jego kierunku. Nie zmieniamy historycznej nazwy pola serializowanego, więc istniejące konfiguracje pozostają czytelne. Generator przenosi poprzednie domyślne punkty i offsety (Y = -0,22 lub -0,04) do Y = +0,12 m; jawnie dopasowane pozycje zachowuje. Zmiana obejmuje obu graczy Burger/Pizza i wspólny prefab InteractionPlayer, również na replikach. Transform innej postaci jest odrzucany i działa ustawienie zastępcze.

Wygląd podąża za lokalnym punktem również na replikach sieciowych. Host i klienci muszą mieć aktualny prefab; nie wysyłamy osobno pozycji noszonego jedzenia. Poza rąk i animacja polewania pozostają oddzielnymi komponentami opisanymi w [PlayerAnimation.md](../Animation/PlayerAnimation.md).

Poza noszenia ustawia obie ręce symetrycznie, nisko przed tułowiem. Jest stałą pozą rąk z początku istniejącego rig_throw, a nie odtwarzaną animacją rzucania. Pierwotne podnoszenie jednej dłoni z rig_interact występuje teraz wyłącznie w animacji pracy przy matchy. Zmiana CarryPoint nadal ustawia położenie przedmiotu niezależnie od maskowanej pozy rąk.

## Dźwięki potwierdzonych interakcji

**Restaurant Interaction Audio** odtwarza lodówkę po użyciu zapasu surowego mięsa w Burgerze. Odkładanie przedmiotu na blat, stół lub stanowisko losuje jeden z czterech klipów `item_place_1.wav`, `item_place_2.wav`, `item_place_3.wav` i `item_place_5.wav`. Udane wyrzucenie używa `trash_discard.wav`. W trybie online host rozsyła zdarzenie po zatwierdzeniu interakcji. Samo podniesienie lub odrzucona akcja nie wywołują dźwięku odkładania.
