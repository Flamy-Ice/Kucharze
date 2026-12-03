# Matcha i magiczny burger

Stanowisko **MatchaStation** ma niewyczerpany zapas matchy w stałym dzbanku. Zgodnie z wybranym przez użytkownika wariantem nie nosimy osobnej porcji matchy: odkładamy burgera na stanowisko i pracujemy przy nim. Klienci, wydawanie zamówień i mycie naczyń pozostają poza tym etapem.

## Obsługa

1. W Gameplay przygotuj zwykłego burgera z bułki i gotowego mięsa, z talerzem lub bez.
2. Podejdź do stanowiska z zieloną matchą w tylnym rzędzie. Krótko naciśnij interakcję, aby odłożyć burgera.
3. Z pustymi rękami przytrzymaj **E** (P2: **Enter**, pad: **A / Cross**, Android: przycisk interakcji). Po rozpoznaniu przytrzymania (0,18 s) zaczyna się 2-sekundowe polewanie. Można również nie puszczać przycisku po odłożeniu.
4. Podczas pracy postać powtarza pełny `rig_interact` z prędkością 1. Stanowisko pokazuje zielony strumień i postęp.
5. Gotowy **Heisenburger** pozostaje na stanowisku. Puść i ponownie krótko naciśnij interakcję, aby go podnieść. Wynik ma zieloną polewę i ozdobne kryształki.

Krótkie kliknięcie przy zwykłym burgerze na stanowisku podnosi go bez polewania. Dłuższe przytrzymanie rozpoczyna pracę; puszczenie resetuje postęp i zostawia danie na miejscu. Odejście, odwrócenie się poza zasięg interakcji, próba ruchu, utrata przycisku/fokusu, otwarcie menu blokującego wejście lub wyłączenie postaci/stanowiska przerywa pracę. Każda nowa próba potrzebuje pełnych 2 sekund. Przy utracie połączenia brak kolejnych żądań kończy pracę po maksymalnie 0,4 s.

Na pustym stanowisku można przechowywać i odbierać każdy przedmiot, także surowe/spalone mięso, częściowe zestawy i gotowego Heisenburgera. Polewanie uruchamia się wyłącznie dla kompletnego zwykłego burgera (z talerzem lub bez). Pozostałe przedmioty pozostają bez zmian, bez postępu i animacji pracy. Burger bez talerza staje się magicznym burgerem bez talerza; później można połączyć go z czystym talerzem na blacie lub pobrać talerz ze źródła. Jedna osoba pracuje naraz; w trakcie pracy nikt nie zabiera dania. Po przerwaniu inny gracz może przejąć pracę od początku. Zwykłe blaty, kuchenka i śmietnik nadal obsługują gotowe danie według swoich dotychczasowych reguł.

## Podział odpowiedzialności

- `Preparation/RestaurantPreparationDefinition`: wejście, wynik i czas w ScriptableObject. `MatchaPreparation.asset` ma główną parę Burger (ID 7) → MagicBurger (ID 12) oraz dodatkowy wariant BurgerWithoutPlate (ID 9) → MagicBurgerWithoutPlate (ID 13). Obie zmiany trwają 2 s, zachowują tożsamość wejścia i zerują licznik grzania. Dotychczasowe pola Input/Result pozostają zgodne; opcjonalne Variants rozszerza profil o kolejne pary. CanAccept pozwala przechowywać dowolny niepusty przedmiot, a CanPrepare oddzielnie sprawdza zgodność przepisu.
- `RestaurantPreparationStation`: jeden pracownik, postęp i zatwierdzenie wyniku. Nie czyta urządzeń ani nie steruje animacją.
- `RestaurantPreparationAction`: świeżość żądań i potwierdzony stan pracy jednej postaci. Nie przesuwa gracza.
- Dotychczasowy kontroler rozróżnia krótką interakcję i przytrzymanie; wejście klawiatury/pada oraz osobny adapter dotykowy przekazują stan przycisku. Dotychczasowe kliknięcia innych stanowisk działają przy naciśnięciu.
- `Presentation/RestaurantPreparationAnimation`: płynnie włącza dodatkową warstwę pełnego klipu (80 ms), zerowaną po pracy. Warstwa rąk trzymania jedzenia pozostaje osobna. `PrepareInteract.anim` jest zapętloną kopią oryginalnego `rig_interact`; oryginał zachowujemy.
- `RestaurantPreparationView`: potwierdzony wskaźnik i strumień. Nie odlicza czasu.
- Istniejące adaptery w `Networking/` przenoszą żądania, stan pracy postaci oraz postęp stanowiska. Wyłącznie serwer liczy czas i zmienia danie. Weryfikuje właściciela, kolejność żądań, tożsamość i rewizję dania, puste ręce, aktywność, zasięg, kierunek i przeszkody. Klient wysyła żądanie podtrzymania co 0,1 s; nie podaje gotowego postępu ani wyniku.

## Własny poziom i sprawdzanie

W Equipment kafelka wybierz `Assets/Project/Gameplay/Restaurant/Definitions/MatchaStation.asset`. Przepis i czas ustawiasz w `MatchaPreparation.asset`. Wygląd dzbanka to osobny `MatchaJug.prefab`, a burgerów `MagicBurger.prefab` i `MagicBurgerWithoutPlate.prefab`. Modele są placeholderami bez colliderów jedzenia.

**Tools > Kucharze > Restaurant > Prepare Ingredient Interaction** aktualizuje Gameplay oraz osobny prototyp online, przypina komponenty pracy do obu lokalnych graczy i prefabu sieciowego. Dodaje jedno stanowisko zamiast skrajnego dostępnego interaktywnego blatu w tylnym rzędzie; kolejny przebieg nie duplikuje stanowiska. Usuwa wcześniejszą postać demonstracyjną i jej osobne assety podglądu. Normalny wybór poziomów lobby nie jest zmieniany. Host i klienci muszą używać aktualnego wspólnego buildu — doszły nowe wiadomości i stany sieciowe.

**Validate Matcha Preparation** sprawdza reguły w izolacji. Wyniki faktycznie przeprowadzonych testów zapisujemy w [Validation.md](../Movement/Validation.md).

Jawne testy: RestaurantMatchaValidation.PrepareBatch sprawdza reguły i przygotowuje sceny. PlayBatch z argumentem -kucharze-matcha-local sprawdza rzeczywiste odtwarzanie w Gameplay. BuildBatch tworzy tymczasowy build prototypu; dwa procesy z -kucharze-matcha-host i -kucharze-matcha-client testują żądania właściciela przez lokalny Unity Transport (port 7798). Próby instalują się wyłącznie po podaniu odpowiedniego argumentu.

Dodatkowy argument -kucharze-matcha-unplated przy obu procesach sieciowych wybiera przygotowanie burgera bez talerza i sprawdza niski punkt noszenia na właścicielu klienta. Nowy wariant wykorzystuje istniejący format replikacji przedmiotu; wszyscy gracze potrzebują aktualnego katalogu z ID 13 i prefabu z CarryPoint.


## Składanie na blacie matchy

MatchaStation ma również RestaurantAssemblyCounter z BurgerAssembly. Można mieszać na nim wszystkie dozwolone pary przepisu w dowolnej kolejności, tak jak na zwykłym blacie. Wynik zostaje na stanowisku, ręce stają się puste, a tożsamość talerza jest zachowana. Dotyczy to także dodania talerza do magicznego burgera bez talerza oraz surowego/spalonego mięsa łączonego wyłącznie z pustym talerzem. Niedozwolone dodatki nie zmieniają ani nie zużywają przedmiotów. Sama możliwość składania nie powoduje doprawiania niekompletnych zestawów.

Krótko naciśnij interakcję, aby dodać pasujący składnik. Gdy po połączeniu powstanie kompletny zwykły burger, dalsze przytrzymanie przycisku może rozpocząć 2-sekundowe polewanie. Podczas aktywnego polewania nadal obowiązuje blokada składania i zabierania dania przez innych graczy. Po przerwaniu można ponownie używać blatu.

Test -kucharze-matcha-local przechodzi wszystkie 24 kolejności i ustawienia stron na tym stanowisku. Dodatkowy argument -kucharze-matcha-assembly przy obu procesach sieciowych przygotowuje bułkę na stacji oraz gotowe mięso w rękach klienta; test wymaga rzeczywistego RPC łączenia przed rozpoczęciem polewania burgera bez talerza.

