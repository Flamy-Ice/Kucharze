# BurgerRestaurant — trzyminutowa obsługa

Pętla działa w `burgerlevels`, `pizzalevels` i `kebablevels`. Online wejście odbywa się przez lobby dla 2–4 graczy, a bezpośredni Play Mode dodaje jednego testowego kucharza. Dziewięć pól wybiera [profile 3/4/5 minut](Levels.md), korzystając z trzech scen. Wartości poniżej opisują bazowy wariant burgerowy 3 min. Przykłady Burger/Pizza/Kebab w Placeholders zachowują dawny harmonogram i automatyczne ujawnianie zamówień.

## Przebieg

Górny tekst diagnostyczny i PlayerMovementDebug są wyłączone. Dolny CountdownTimer zaczyna od **3:00**. W Burger Easy pierwszy klient przychodzi po 5 s, a kolejni co 22 s do zamknięcia. Serwer losuje niezależnie wariant dania dla każdego gościa. W burgerowni są to zwykły i magiczny burger.

1. Gość wychodzi spod **Guest Canopy** i ustawia się przed **Guest Entrance**. Pierwszy w kolejce rusza do najbliższego dostępnego stolika z pustym blatem. Przechodzi przez oznaczone drzwi i szuka drogi po kafelkach, omijając ściany oraz wyposażenie. Po przydzieleniu miejsca siada również wtedy, gdy ktoś coś odłoży w trakcie podejścia. **Thinking** zaczyna się po dotarciu i w Burger Easy trwa 3 s.
2. W fazie **Ready to order** kelner ma 44 s na podejście i naciśnięcie **F**, **X/Square** lub dotykowego przycisku pracy. Zamówienie można zebrać z zajętymi rękami. Praca na stole jest kierowana do zbierania zamówienia w tej fazie, a poza nią uruchamia dostępne przygotowanie, np. rozsmarowywanie sosu na pizzy.
3. Gość ujawnia zamówienie i ma 72 s cierpliwości na dokładnie pasujące danie na prawdziwym talerzu. Stół przyjmuje dowolne rzeczy. Wcześniej postawiony pasujący posiłek gość zaczyna jeść po zebraniu zamówienia.
4. Jedzenie trwa 8 s. Potem gość wychodzi przez drzwi, a na blacie zostaje ten sam brudny talerz. Zebranie go zwalnia miejsce dla kolejnego gościa. Kuchnia ma wspólną pulę sześciu talerzy, które można umyć i ponownie wykorzystać.

Klienci są dopisywani do kolejki FIFO zgodnie z interwałem **Arrival Seconds**. Gdy wszystkie pola są zajęte, kolejne osoby czekają w pamięci gry, bez postaci na planszy. Najstarsze oczekujące przyjście pojawia się spod daszku, gdy fizycznie zwolni się pole i punkt startowy. Pierwszy w kolejce ustępuje na bok w obrębie swojego kafelka, gdy ktoś wychodzi, a po jego przejściu wraca na środek.

Pasek nad wejściem pojawia się, gdy pierwszy gość dotrze do drzwi i musi czekać na dostępny stolik. W Burger Easy zapas wynosi 72 s, a tempo ubytku rośnie o 10% za każdą kolejną widoczną osobę, z limitem +100%. Odliczanie działa, gdy pierwszy gość czeka pod drzwiami. Część zapasu zgodna z **Queue Recovery Seconds** wraca w chwili przydzielenia stolika i rozpoczęcia podejścia. Domyślne wartości to 8, 6 i 5 s dla Easy, Normal i Hard. Gdy kolejka jest pusta, zapas wraca do pełna i pasek znika.

Gość ma zielony strój i używa modelu oraz animacji kucharza. Podczas chodzenia animacja ma wolniejsze tempo, podczas oczekiwania działa idle, a jedzenie używa zapętlonej animacji interakcji. Każdy stolik w trzech scenach ma jedno krzesło i niemal kwadratowy blat. Kolizja blatu ma wymiary 1,3 × 1,2 m w poziomie. Po dotarciu do pustego stołu model lekko się obniża przy krześle. Kucharz może lekko spowolnić idącego gościa. Idący klient odsuwa blokującego kucharza przez PlayerMotor. Wysoki collider z płaskimi bokami blokuje wejście na postać. Podczas mijania goście przesuwają się w bok, a wychodzący klient może lekko odsunąć stojącego w przejściu gościa. Klient przenika przez własne krzesło, a ściany i blat zachowują kolizje. Ciało gościa blokuje ruch kucharza, ale pozwala zebrać zamówienie i podać danie, gdy stolik nadal jest w zasięgu. Serwer wyznacza miejsce, rozstrzyga kolizje gościa i przesyła jego pozycję oraz aktualny stan animacji.

Wyczerpanie cierpliwości kolejki, oczekiwania na zebranie zamówienia lub na jedzenie pokazuje gotowy **GameOverScreen** także przy bezpośrednim uruchomieniu sceny w edytorze. Po upływie limitu nowe osoby przestają przychodzić. Zmiana kończy się po obsłużeniu kolejki i wyjściu ostatniego klienta. Końcowe brudne naczynia nie blokują zwycięstwa.

## Ręczne sprawdzenie w Unity

1. Otwórz **Project > Scenes > Levels > burgerlevels**, **pizzalevels** albo **kebablevels** i włącz **Play**.
2. W **Hierarchy** wybierz **Restaurant Dining Services**. W **Inspectorze**, w komponencie **Restaurant Service Shift**, odznacz **Automatic Guest Arrivals**, jeśli chcesz wywoływać wyłącznie ręczne przyjścia.
3. Z menu **⋮** komponentu **Restaurant Service Shift** wybierz **Spawn Test Guest**. Jedno wywołanie dodaje jedną osobę. Obserwuj, jak zielona postać wychodzi spod zadaszenia i ustawia się przed drzwiami. Polecenie działa w otwartej zmianie na instancji z autorytetem, czyli w lokalnym Play Mode lub na hoście w edytorze.
4. Odłóż przedmiot na najbliższy stolik i wywołaj kolejnego gościa. Powinien wybrać następny wolny stolik. Odłóż coś na wybrany blat podczas podejścia. Gość nadal ma zająć miejsce i przejść do **Thinking**. Napieraj na gościa ruchem kucharza, potem odsuń się, by zobaczyć jego powrót.

## Ustawienia i architektura

- **Project > Gameplay > Restaurant > Levels > Burger3MinutesTiming** (albo odpowiedni wariant): Arrival Seconds — odstęp przyjść; Thinking Seconds, Order Patience Seconds, Food Patience Seconds, Eating Seconds i Queue Patience Seconds — czasy etapów. Queue Recovery Seconds określa odzyskaną część w chwili skierowania gościa do stolika.
- **Burger3Minutes > Duration Seconds = 180** określa czas wariantu. Wartość Duration Seconds na CountdownTimer w scenie jest ustawieniem awaryjnym; wybrany profil nadpisuje ją przy starcie.
- **ServiceDiningTable.asset/prefab** zachowuje profil podczas odbudowy kafelków. Wejście i daszek wybiera się w polu **Equipment** na kafelkach. Zadaszenie przykrywa dwa pola w poprzek kierunku wyjścia. Zobacz [edycję trasy](../LevelBuilding/README.md#wejście-i-zadaszenie-dla-gości).
- RestaurantServiceDefinition przechowuje parametry, RestaurantDiningTable prowadzi pojedynczy stolik, RestaurantServiceShift przyjścia/kolejkę/koniec zmiany, a CountdownTimer sam zegar. DiningView i ServiceHud prezentują stan. QueuePatienceView pokazuje sam pasek nad drzwiami. Wyłączenie Shift zatrzymuje jego zegar i stanowiska, ponowne włączenie wznawia niezakończoną zmianę.
- Stare wartości enumu faz 0–3 pozostały zachowane, nowe dopisano na końcu. Null profilu zachowuje stare reguły. Station.ServiceStopped blokuje reguły i symulację po końcu, zachowując oddzielnie autorytet adaptera.
- DiningServiceNetwork replikuje kolejkę, zegar i wynik oraz pozycje i animacje gości w kolejce, przy stoliku i podczas wychodzenia. StationNetwork replikuje fazy i postęp stolika, a istniejący RPC pracy waliduje zebranie zamówienia na serwerze. Po wspólnym ładowaniu serwer rozpoczyna zmianę przy GO, po trzysekundowym odliczaniu LobbySession. Zmiana danych gości wymaga zgodnych buildów wszystkich peerów. Faktycznie wykonane testy są w Validation.md.

Inspiracja etapami obsługi: [PlateUp Wiki — patience stages](https://wiki.plateupgame.com/Decorations). Nasze wartości czasów i prosty wspólny budżet kolejki są lokalnym balansem; nie kopiują wszystkich modyfikatorów PlateUp, grup, pogody ani kart.

## Dźwięk przyjścia gościa

Klip `guest_arrival.wav` z grupy SFX odtwarza się przy utworzeniu gościa w kolejce zewnętrznej. Klient korzysta z istniejącej replikacji gości. Osoby z początkowej migawki nie powtarzają dźwięku pojawienia się.
