# BurgerRestaurant — trzyminutowa obsługa

Pętla działa w `burgerlevels`, `pizzalevels` i `kebablevels`, bez lokalnych postaci; wejście odbywa się przez lobby dla 2–4 graczy. Dziewięć pól wybiera [profile 3/4/5 minut](Levels.md), korzystając z trzech scen. Wartości poniżej opisują bazowy wariant burgerowy 3 min. Przykłady Burger/Pizza/Kebab w Placeholders zachowują dawny harmonogram i automatyczne ujawnianie zamówień.

## Przebieg

Górny tekst diagnostyczny i PlayerMovementDebug są wyłączone. Dolny CountdownTimer zaczyna od **3:00**. W Burger Easy pierwszy klient przychodzi po 5 s, a kolejni co 22 s do zamknięcia. Zamówienia dotyczą naprzemiennie zwykłego i magicznego burgera.

1. Wolny stolik przyjmuje gościa. **Thinking** trwa 3 s, danie pozostaje ukryte.
2. W fazie **Ready to order** kelner ma 44 s na podejście i naciśnięcie **F**, **X/Square** lub dotykowego przycisku pracy. Zamówienie można zebrać z zajętymi rękami. Praca na stole jest kierowana do zbierania zamówienia w tej fazie, a poza nią uruchamia dostępne przygotowanie, np. rozsmarowywanie sosu na pizzy.
3. Gość ujawnia zamówienie i ma 72 s cierpliwości na dokładnie pasujące danie na prawdziwym talerzu. Stół przyjmuje dowolne rzeczy. Wcześniej postawiony pasujący posiłek gość zaczyna jeść po zebraniu zamówienia.
4. Jedzenie trwa 8 s, potem zostaje ten sam brudny talerz. Zebranie go zwalnia miejsce dla kolejnego gościa. Kuchnia ma wspólną pulę sześciu talerzy, które można umyć i ponownie wykorzystać.

Przy braku miejsc goście ustawiają się według kolejności przyjścia na **Outside Waiting Area**, przed wejściem w przedniej ścianie sali. W Burger Easy wspólny pasek cierpliwości ma 72 s. Ubytek rośnie o 10% na kolejną osobę (maksymalnie +100%). Wpuszczenie gościa odzyskuje 8 s, najwyżej do pełna. Pusta kolejka resetuje cierpliwość. Jest 15 miejsc wizualnych, a licznik pokazuje pełną liczbę oczekujących. Przejście od kolejki do siedzenia jest zmianą prezentacji.

Wyczerpanie cierpliwości kolejki, oczekiwania na zebranie zamówienia lub na jedzenie natychmiast daje **GAME OVER** z podaną przyczyną. Zegar staje, a akcje i procesy stanowisk są blokowane. Nie zmieniamy Time.timeScale. Po 3 min nowe osoby przestają przychodzić (**CLOSED**), ale obsługujemy obecnych i kolejkę. Ostatni zjedzony posiłek kończy zmianę jako **SERVICE COMPLETE**; końcowe brudne naczynia nie blokują zwycięstwa. Nie dodano punktacji ani automatycznego powrotu do lobby.

## Ustawienia i architektura

- **Project > Gameplay > Restaurant > Levels > Burger3MinutesTiming** (albo odpowiedni wariant): Arrival Seconds — odstęp przyjść; Thinking Seconds, Order Patience Seconds, Food Patience Seconds, Eating Seconds i Queue Patience Seconds — czasy etapów.
- **Burger3Minutes > Duration Seconds = 180** określa czas wariantu. Wartość Duration Seconds na CountdownTimer w scenie jest ustawieniem awaryjnym; wybrany profil nadpisuje ją przy starcie.
- **ServiceDiningTable.asset/prefab** zachowuje profil podczas odbudowy kafelków. Markery kolejki edytuje się pod Outside Waiting Area.
- RestaurantServiceDefinition przechowuje parametry, RestaurantDiningTable prowadzi pojedynczy stolik, RestaurantServiceShift przyjścia/kolejkę/koniec zmiany, a CountdownTimer sam zegar. QueueView, DiningView i ServiceHud tylko prezentują stan. Wyłączenie Shift zatrzymuje jego zegar i stanowiska, ponowne włączenie wznawia niezakończoną zmianę.
- Stare wartości enumu faz 0–3 pozostały zachowane, nowe dopisano na końcu. Null profilu zachowuje stare reguły. Station.ServiceStopped blokuje reguły i symulację po końcu, zachowując oddzielnie autorytet adaptera.
- DiningServiceNetwork replikuje kolejkę, zegar i wynik; StationNetwork fazy i postęp stolika, a istniejący RPC pracy waliduje zebranie zamówienia na serwerze. Serwer rozpoczyna zmianę po zakończeniu wspólnego ładowania przez LobbySession; czas klientów nie ucieka podczas ładowania. Nowy zestaw komponentów LobbyPlayer wymaga zgodnych buildów wszystkich peerów. Faktycznie wykonane testy są w Validation.md.

Inspiracja etapami obsługi: [PlateUp Wiki — patience stages](https://wiki.plateupgame.com/Decorations). Nasze wartości czasów i prosty wspólny budżet kolejki są lokalnym balansem; nie kopiują wszystkich modyfikatorów PlateUp, grup, pogody ani kart.
