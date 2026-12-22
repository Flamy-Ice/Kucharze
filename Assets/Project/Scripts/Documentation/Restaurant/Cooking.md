# Smażenie mięsa — zatwierdzony etap 2

Ten sam moduł obsługuje teraz PizzaOven z osobnym profilem PizzaBaking (4 s + 1,5 s). Nie używa identyfikatorów mięsa na stałe; CanHeat oznacza zgodność z przypisanym profilem. W piecu pizzy grzeje się kompletna surowa/gotowa pizza bez talerza, pozostałe przedmioty można tylko przechować. Instrukcja: [Pizza.md](Pizza.md).

W scenie pizzalevels **Restaurant Work Audio** odtwarza `pizza_oven.wav` z pozycji pieca podczas grzania według profilu PizzaBaking. Wyjęcie pizzy, dodanie talerza, spalenie lub koniec zmiany zatrzymują źródło.

Profil MeatCooking w Burgerze zapętla `frying_loop.wav` przy kuchence przez cały czas smażenia. Zabranie mięsa, jego spalenie lub koniec zmiany zatrzymuje efekt.

Zakres: smażenie pojedynczej porcji, jej zdjęcie, przeniesienie, ponowne grzanie i przypalenie. Składanie burgera i czyste talerze dodano w kolejnym etapie, opisanym w [Assembly.md](Assembly.md). Klienci, zmywanie, nagrody i wyniki pozostają poza tym modułem.

## Reguły i dane

RestaurantCookingDefinition jest ScriptableObjectem z referencjami Raw/Cooked/Burnt oraz czasami Cook Seconds i Burn Seconds. MeatCooking używa 2 s do gotowości i kolejnych 3 s do przypalenia. RawMeat ma ID definicji 1, CookedMeat 2, BurntMeat 3; katalog IngredientCatalog zawiera wszystkie trzy. Każdy stan ma osobny model zastępczy korzystający z istniejącej geometrii mięsa i innego materiału.

RestaurantItem zachowuje identyfikator konkretnej porcji, definicję aktualnego stanu i HeatingSeconds. RestaurantCookingRules oblicza kolejny stan bez modyfikowania sceny. RestaurantStove wywołuje reguły wyłącznie dla aktywnej kuchenki mającej autorytet. Grzanie nie wymaga trzymania przycisku ani obecności gracza. Zwykłe przenoszenie korzysta z istniejących reguł i atomowych slotów: stan przechodzi razem z porcją. Zdjęcie z kuchenki zeruje HeatingSeconds, zachowując identyfikator i definicję surowe/gotowe/spalone. Ponowne położenie surowego mięsa wymaga pełnych 2 s do gotowości; gotowe mięso ma ponownie pełne 3 s do przypalenia. Poza kuchenką czas nie płynie. Spalone mięso jest stanem końcowym, ale pozostaje przenoszalne.

Kuchenka przyjmuje tylko składniki obsługiwane przez jej definicję, w tym odpowiadające mięso gotowe i spalone. Zajęte miejsce odrzuca drugi przedmiot, a puste ręce podnoszą zawartość na dowolnym etapie. Lodówka nadal przyjmuje tylko swoją definicję surowego składnika; zwrot surowego mięsa oddaje je do niewyczerpanego zapasu, a kolejne pobranie tworzy nową porcję, zgodnie z poprzednimi regułami lodówki.

## Prezentacja i sieć

RestaurantItemView odtwarza model aktualnej definicji. RestaurantCookingView tworzy jeden nieinteraktywny wskaźnik world-space w Play Mode; nie zapisuje go do sceny/prefabu i nie nalicza czasu. Pomarańczowy COOKING wypełnia się do gotowości, zielony READY maleje do przypalenia, czerwony BURNT oznacza stan końcowy. Pusta kuchenka ukrywa wskaźnik. Wskaźnik obraca się do kamery. Wyłączenie widoku usuwa jego własne elementy.

RestaurantStationNetwork replikuje definicję, tożsamość, HeatingSeconds i rewizję przez istniejący NetworkVariable. Prawdziwy czas liczy tylko serwer; repliki nie grzeją samodzielnie. Postęp jest stanem porcji, więc przechodzi także przez replikację rąk i jest dostępny przy dołączeniu do istniejącej sesji. Zmiana postępu nie zwiększa rewizji, aby nie odrzucać poprawnego podniesienia przy każdym ticku. Zmiana Raw/Cooked/Burnt oraz transfer zwiększają rewizję. Serwer odrzuca nieaktualne żądania kuchenki tak samo jak blatu i nadal sprawdza właściciela, zasięg, kierunek, przeszkody, oczekiwany przedmiot i limit częstotliwości.

Dodanie HeatingSeconds zmienia format danych przedmiotów online: host i klienci muszą używać aktualnego buildu. Nie zmieniono pakietów, kontraktów ruchu ani formatu jego punktów kontrolnych.

## Budowanie poziomu

1. Otwórz Burger. Zaznacz kafelek i w **Restaurant Tile > Equipment** wybierz **CookingStove** z **Assets/Project/Gameplay/Restaurant/Definitions/**. Obrót i offset pozostają ustawieniami istniejącego kafelka. Duplikowanie i wspólne ściany działają jak wcześniej.
2. Prefab CookingStove zawiera RestaurantStation (**Kind: Stove**, **Catalog: IngredientCatalog**), RestaurantStove (**Cooking: MeatCooking**), RestaurantItemView i RestaurantCookingView. Item Offset na Station określa wysokość mięsa. Własny prefab potrzebuje collidera oraz tych samych komponentów/referencji. Oryginalny dekoracyjny prefab Stove pozostaje bez zmian.
3. Zapisz scenę przez **File > Save**. Po ponownym otwarciu widoczne jest wyposażenie; mięso i wskaźnik pojawiają się w Play Mode. Ten etap nie dodaje zapisu trwającej rozgrywki.
4. Dla osobnego prototypu online zapisz i zamknij edytowane sceny, wyjdź z Play Mode i wybierz **Tools > Kucharze > Restaurant > Prepare Ingredient Interaction**. Generator aktualizuje Burger i RestaurantInteractionOnline, dodając adaptery NGO do stanowisk. Nie przebudowuj kafelków podczas aktywnej sesji online.

**Validate Cooking Rules** w tym samym menu sprawdza czyste reguły domyślnego profilu. Jawny test Play Mode sprawdza fizyczne transfery, reset licznika po zdjęciu, widok, autorytet i spór dwóch graczy. Osobny RestaurantCookingNetworkProbe działa tylko z argumentami `-kucharze-cooking-host` / `-kucharze-cooking-client` w buildzie deweloperskim i używa lokalnego transportu do prawdziwych RPC. Wykonane wyniki i ograniczenia: [Validation.md](../Movement/Validation.md).

## Zmiana licznika po zdjęciu

Zgodnie z najnowszą decyzją zdjęcie z kuchenki zeruje tylko licznik. Definicja i tożsamość porcji pozostają te same. Po położeniu gotowego mięsa reguły zaczynają od granicy gotowości (2 s w wewnętrznym liczniku), więc widok od razu pokazuje pełne 3 s do przypalenia. Spalone mięso nadal jest stanem końcowym. Śmietnik z Kind: Trash usuwa dowolny niesiony przedmiot, niezależnie od definicji, stanu i katalogu; nie zapisuje go w swoim slocie. Obowiązują zwykłe kontrole zasięgu, kierunku i autorytetu. Rewizja śmietnika nie blokuje równoczesnego wyrzucania przez różne osoby, a oczekiwana tożsamość przedmiotu w RPC chroni przed ponowieniem starej akcji.

Dodanie talerza (lub pasującej bułki) do mięsa na kuchence tworzy złożony przedmiot w slocie kuchenki i zwalnia ręce. Taki wynik nie jest dalej smażony ani przypalany, a wskaźnik jest ukryty. Dotyczy to również surowego/spalonego mięsa dodanego do pustego talerza. Na pustą kuchenkę można odłożyć każdy niesiony przedmiot, także bułkę, pusty talerz i całe danie. Tylko luźne mięso jest smażone/przypalane; pozostałe przedmioty można tam przechować i podnieść bez zmiany. Szczegóły miejsca wyniku: Assembly.md.

RestaurantStove rozdziela **CanAccept** (przyjęcie każdego niepustego przedmiotu) od **CanHeat** (zgodność z profilem luźnego mięsa). Odkładanie oraz podpowiedź używają CanAccept; Update smażenia używa wyłącznie CanHeat. Zajęta kuchenka nadal odrzuca niedopasowane dodatki zamiast zastępować zawartość. Wskaźnik grzania jest ukryty dla przedmiotów niepodlegających smażeniu.

KebabWarmer i MagicCauldron używają tych samych reguł z osobnymi profilami 3 + 2 s oraz 4 + 1 s. Overheated Label zmienia wyłącznie opis końcowego nieudanego stanu; domyślne BURNT pozostaje dla mięsa/pizzy, kocioł pokazuje OVERENCHANTED. Nie zmienia to formatu replikacji ani zasad czasu. Szczegóły: [Kebab.md](Kebab.md).
