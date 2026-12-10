# BurgerRestaurant — trzyminutowa obsługa

Pętla działa w `burgerlevels`, `pizzalevels` i `kebablevels`, bez lokalnych postaci; wejście odbywa się przez lobby dla 2–4 graczy. Dziewięć pól wybiera [profile 3/5/7 minut](Levels.md), korzystając z trzech scen. Wartości poniżej opisują bazowy wariant burgerowy 3 min. Przykłady Burger/Pizza/Kebab w Placeholders zachowują dawny harmonogram i automatyczne ujawnianie zamówień.

## Przebieg

Górny tekst diagnostyczny i PlayerMovementDebug są wyłączone. Dolny CountdownTimer zaczyna od **3:00**. Pierwszy klient przychodzi po 2 s, kolejni co 10 s: domyślnie 18 przyjść podczas otwarcia, bez starego limitu sześciu osób. Zamówienia nadal naprzemiennie dotyczą zwykłego i magicznego burgera.

1. Wolny stolik przyjmuje gościa. **Thinking** trwa 3 s, danie pozostaje ukryte.
2. **Ready to order**: kelner ma 35 s na podejście i naciśnięcie przycisku pracy/interakcji: **F**, **X/Square** lub dotykowego przycisku pracy. Podnoszenie nadal służy przenoszeniu rzeczy. Zamówienie można zebrać z zajętymi rękami. Praca na stole jest kierowana do zbierania zamówienia tylko w tej fazie; poza nią nadal działa dostępne przygotowanie, np. rozsmarowywanie sosu na pizzy.
3. Gość ujawnia zamówienie i ma 50 s cierpliwości na dokładnie pasujące danie na prawdziwym talerzu. Stół nadal przyjmuje dowolne rzeczy, ale inne jedzenie nie zaspokaja zamówienia. Wcześniej postawiony prawidłowy posiłek zaczyna być jedzony dopiero po zebraniu zamówienia.
4. Jedzenie trwa 8 s, potem zostaje ten sam brudny talerz. Nowy gość nie siada do jego zebrania. Mycie i zwrot pozostają bez zmian.

Przy braku miejsc goście tworzą FIFO na **Outside Waiting Area**, przed wejściem w przedniej ścianie sali. Wspólny pasek cierpliwości ma 45 s; ubytek rośnie o 10% na kolejną osobę (maksymalnie +100%). Wpuszczenie gościa odzyskuje 5 s, najwyżej do pełna. Pusta kolejka resetuje budżet. Jest 15 miejsc wizualnych; licznik zachowuje pełną liczbę osób także po zmianie parametrów zwiększającej kolejkę. Są to zastępcze modele: przejście od kolejki do siedzenia jest zmianą prezentacji, bez nowego systemu chodzenia NPC.

Wyczerpanie cierpliwości kolejki, oczekiwania na zebranie zamówienia lub na jedzenie natychmiast daje **GAME OVER** z podaną przyczyną. Zegar staje, a akcje i procesy stanowisk są blokowane. Nie zmieniamy Time.timeScale. Po 3 min nowe osoby przestają przychodzić (**CLOSED**), ale obsługujemy obecnych i kolejkę. Ostatni zjedzony posiłek kończy zmianę jako **SERVICE COMPLETE**; końcowe brudne naczynia nie blokują zwycięstwa. Nie dodano punktacji ani automatycznego powrotu do lobby.

## Ustawienia i architektura

- **Project > Gameplay > Restaurant > Levels > Burger3MinutesTiming** (albo odpowiedni wariant): Arrival Seconds — odstęp przyjść; Thinking Seconds, Order Patience Seconds, Food Patience Seconds, Eating Seconds i Queue Patience Seconds — czasy etapów.
- **Burger3Minutes > Duration Seconds = 180** określa czas wariantu. Wartość Duration Seconds na CountdownTimer w scenie jest ustawieniem awaryjnym; wybrany profil nadpisuje ją przy starcie.
- **ServiceDiningTable.asset/prefab** zachowuje profil podczas odbudowy kafelków. Markery kolejki edytuje się pod Outside Waiting Area.
- RestaurantServiceDefinition przechowuje parametry, RestaurantDiningTable prowadzi pojedynczy stolik, RestaurantServiceShift przyjścia/kolejkę/koniec zmiany, a CountdownTimer sam zegar. QueueView, DiningView i ServiceHud tylko prezentują stan. Wyłączenie Shift zatrzymuje jego zegar i stanowiska, ponowne włączenie wznawia niezakończoną zmianę.
- Stare wartości enumu faz 0–3 pozostały zachowane, nowe dopisano na końcu. Null profilu zachowuje stare reguły. Station.ServiceStopped blokuje reguły i symulację po końcu, zachowując oddzielnie autorytet adaptera.
- DiningServiceNetwork replikuje kolejkę, zegar i wynik; StationNetwork fazy i postęp stolika, a istniejący RPC pracy waliduje zebranie zamówienia na serwerze. Serwer rozpoczyna zmianę po zakończeniu wspólnego ładowania przez LobbySession; czas klientów nie ucieka podczas ładowania. Nowy zestaw komponentów LobbyPlayer wymaga zgodnych buildów wszystkich peerów. Faktycznie wykonane testy są w Validation.md.

Inspiracja etapami obsługi: [PlateUp Wiki — patience stages](https://wiki.plateupgame.com/Decorations). Nasze wartości czasów i prosty wspólny budżet kolejki są lokalnym balansem; nie kopiują wszystkich modyfikatorów PlateUp, grup, pogody ani kart.
