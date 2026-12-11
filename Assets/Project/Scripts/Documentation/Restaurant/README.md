# Restauracja — burgery, pizze i kebaby

[burgerlevels](BurgerRestaurant.md) (dawniej burger1/BurgerRestaurant), pizzalevels i kebablevels to trzy restauracje online w `Project/Scenes/Levels`. Dziewięć pól lobby wybiera [warianty 3/5/7 minut](Levels.md), bez kopiowania scen dla każdej długości. Każda restauracja ma własną kuchnię, wydawkę, salę z trzema stolikami, obieg naczyń oraz kolejkę i cierpliwość. Nie zawierają lokalnych graczy; oryginalne przykłady Burger/Pizza/Kebab pozostają do pracy nad mechanikami.

Rozwijamy grę po jednym zatwierdzonym etapie. Obecny zakres to wyjęcie surowego mięsa z lodówki, noszenie jednego przedmiotu, odłożenie na pusty blat, smażenie na kuchence oraz składanie burgera na czystym talerzu i 2-sekundowe polewanie go matchą na osobnym stanowisku. Wskazanie stanowiska oraz serwerowe rozstrzyganie współdzielonych przedmiotów należą do tego etapu. Zamówienia, siedzący goście-placeholder, jedzenie, 10 talerzy, brudne naczynia, zlew i zwrot na stojak są wdrożone w przykładach. Nagrody i chodzenie gości pozostają przyszłym zakresem. Integracja z lobby obejmuje wszystkie trzy restauracje i dziewięć wariantów. Cierpliwość, kolejka i zakończenie trzyminutowej zmiany są wdrożone osobno w BurgerRestaurant; starsze przykłady zachowują dawny tryb. Instrukcja i konfiguracja: [Dining.md](Dining.md). Instrukcja burgera, konfiguracja źródeł i reguły przepisu: [Assembly.md](Assembly.md).

Osobna scena **Pizza** zawiera oba przepisy: ciasto, pomidor, ser, pieczenie/przypalanie, czekoladę, gości i obieg 10 talerzy. Dawne Gameplay to teraz Burger z zachowanym GUID. [Instrukcja pizzy](Pizza.md).

Scena **Kebab** zawiera ruszt, oba sosy, zwijanie, ogrzewacz, magiczny kocioł i ten sam obieg gości oraz naczyń. [Instrukcja kebabów](Kebab.md).

## Sprawdzenie w Burger

1. Zapisz własne sceny przez **File > Save**. W **Project > Assets > Project > Placeholders > Scenes > Restaurant** otwórz **Burger**.
2. Włącz **Play**. Podejdź pierwszą postacią do lodówki w tylnym rzędzie po lewej stronie. Używaj dotychczasowych klawiszy ruchu. Postać powinna patrzeć na stanowisko.
3. Żółta ramka wskazuje najbliższe osiągalne stanowisko. Tekst u góry podaje możliwą akcję. Naciśnij **E** na klawiaturze albo dolny przycisk **A / Cross** na padzie.
4. Pojawi się czerwony model surowego mięsa niesiony przed postacią. Ręce mieszczą jeden przedmiot. Ponowne naciśnięcie przy tej samej lodówce odkłada surowe mięso z powrotem do jej zapasu i zwalnia ręce. Kolejne naciśnięcie pobiera nową porcję.
5. Podejdź do blatu na wyspie albo pozostałych interaktywnych blatów w tylnym rzędzie. Naciśnij **E / A**, aby odłożyć mięso. Puste ręce i zajęty blat oznaczają, że następne naciśnięcie podniesie ten sam przedmiot.
6. Zajęty blat przyjmuje tylko pasujący kolejny składnik przepisu; inne przedmioty są odrzucane. Dwie osoby nie mogą zabrać tego samego mięsa. Nie ma zamiany dwóch pełnych miejsc ani odkładania na podłogę. Lodówka jest niewyczerpanym źródłem i przyjmuje tylko taki sam składnik, jaki wydaje. Zwrot włącza porcję z powrotem do zapasu; następne pobranie otrzymuje nową tożsamość.
7. Sterowanie: WASD, E podnoszenie, F praca, Spacja dash; pad: A/Cross podnoszenie, X/Square praca, B/Circle dash. [Pełne mapowanie](Controls.md).

Jedna lokalna postać Player przyjmuje klawiaturę, pad i sterowanie dotykowe. Kolejni gracze dołączają online. Nie ma lokalnego podziału klawiatury ani wyboru drugiej postaci.

Obrót i animacja zachowują żądany kierunek i tempo również przy blokadzie oraz ślizganiu wzdłuż przeszkody. W+A zawsze oznacza obrót po skosie, nawet gdy collider pozwala przesuwać się tylko w lewo. W przykładzie Rotation Speed = 1080 stopni/s daje szybki, stopniowy obrót (90° w około 0,083 s). Dash wyraźnie przepycha drugiego gracza raz na zryw; domyślna droga swobodnego popchnięcia to około 1,6 m, a ściany nadal blokują ruch. Zwykłe chodzenie w drugiego gracza również go przesuwa, z osobną prędkością Contact Push Speed na PlayerMotor (domyślnie 2 m/s). Zderzenie z blatem, ścianą lub graczem zatrzymuje przesunięcie, ale nie spowalnia animacji. Puszczenie klawiszy zachowuje ostatnio wybrany kierunek. Nie zmienia to fizycznego ruchu, zasięgu interakcji ani zdarzeń kroków.

Kuchenka w tylnym rzędzie pośrodku jest interaktywna: 2 sekundy grzania dają gotowe mięso, następne 3 sekundy je przypalają. Zlew myje brudne naczynia zgodnie z [Dining.md](Dining.md).

## Smażenie — instrukcja

1. W Burger pobierz mięso z lodówki i podejdź do kuchenki w tylnym rzędzie pośrodku. Naciśnij **E / A**  aby je położyć.
2. Pomarańczowy pasek **COOKING** pokazuje smażenie. Po 2 sekundach mięso staje się brązowe, a zielony pasek **READY** pokazuje czas pozostały do przypalenia.
3. Naciśnij ponownie, aby zdjąć mięso. Można je podnieść na każdym etapie i odłożyć na blat. Zdjęcie zeruje licznik grzania, zachowując stan mięsa: surowe pozostaje surowe, gotowe pozostaje gotowe, a spalone pozostaje spalone. Po ponownym położeniu surowe potrzebuje pełnych 2 s, a gotowe ma kolejne pełne 3 s do spalenia.
4. Po łącznie 5 sekundach grzania mięso czernieje, a wskaźnik pokazuje **BURNT**. Nadal można je przenosić i odkładać na blat. Jedzenie można wyrzucić do śmietnika; talerz pozostaje w obiegu jako brudne naczynie.
5. Zajęta kuchenka nie przyjmuje drugiej porcji. Gotowego i spalonego mięsa nie można zwrócić do lodówki z surowym zapasem.

Aby zmienić czas: w Project otwórz **Assets > Project > Gameplay > Restaurant > Definitions > MeatCooking**. **Cook Seconds** to czas do gotowości (2 s), **Burn Seconds** to dodatkowy czas do spalenia (3 s). Definicja **CookingStove** działa z istniejącym systemem kafelków. Szczegóły konfiguracji są w [Cooking.md](Cooking.md).

## Osobny przykład online

Przygotowano **Assets/Project/Placeholders/Scenes/Networking/RestaurantInteractionOnline.unity** i osobny prefab **Gameplay/Prefabs/Networking/Development/InteractionPlayer.prefab**. Przykład wykorzystuje istniejące adaptery ruchu/predykcji i RelayConnection. Nie zmienia scen Main Menu/Lobby/Kuba, ich wyboru poziomów ani zwykłej listy buildów.

1. Zapisz scenę i wyjdź z Play Mode. Wybierz **Tools > Kucharze > Restaurant > Build Interaction Test (Windows)**.
2. Poczekaj na zakończenie budowania. W **Window > General > Console** pojawi się ścieżka `%TEMP%/KucharzeRestaurantInteraction/RestaurantInteraction.exe`. `%TEMP%` to tymczasowy folder użytkownika Windows; wklej tę ścieżkę w pasku Eksploratora plików, aby odnaleźć plik.
3. Uruchom zbudowany program i wybierz **Host** na technicznym panelu. Gdy pojawi się kod Relay, udostępnij go drugiej osobie używającej tego samego aktualnego buildu. Druga osoba wpisuje kod i wybiera **Join**. Wymagane jest działające istniejące powiązanie Unity Services oraz dostęp do Internetu.
4. Testuj przenoszenie mięsa przez obie osoby, w tym próbę zabrania tego samego mięsa z blatu. Reguły i przedmioty należą do serwera; klient nie przewiduje zmian przedmiotu i czeka na potwierdzenie.

To prototyp połączenia, a nie nowa pozycja menu gry. Do normalnej gry nadal obowiązuje multiplayer dla 2–4 osób. Samotny host może użyć prototypu do przygotowania testu. Oryginalny prefab Player, LobbyPlayer i lista prefabów lobby pozostają bez zmian.

Przycisk dotykowy pobrania/odłożenia wykorzystuje istniejący `pickup-button.png`. Jest widoczny tylko na urządzeniu mobilnym lub w Device Simulator dzięki PlatformUI; respektuje HudSafeArea. Ten osobny przykład autorski nie dodaje nowego joysticka ani całego HUD-u gry. Pełną integrację mobilnego sterowania i lobby z poziomem rozgrywki wykonamy przy podłączaniu kolejnego etapu do normalnego przepływu gry. Na PC działa klawiatura/pad. Lokalne menu, jeśli blokuje PlayerInputActions, blokuje także nową interakcję i nie zatrzymuje symulacji sieciowej.

## Budowanie własnych stanowisk

- Nowe zasoby są w **Assets/Project/Gameplay/Restaurant/**: modele zastępcze, materiały, katalog składników i definicje kafelkowego wyposażenia.
- Na kafelku wybierz **Equipment > MeatFridge**, **InteractionCounter**, **CookingStove**, **TrashBin**, **BunSupply** albo **PlateStack**. Zachowujesz dotychczasowe kopiowanie, obracanie i podgląd kafelków. Własny blat może mieć komponent RestaurantStation z **Kind: Counter**, katalog IngredientCatalog, collider i RestaurantItemView.
- Lodówka ma **Kind: Ingredient Supply** i **Supplied Ingredient: RawMeat**. Model ma punkt zaczepienia u podstawy, na Y = 0. **Item Offset** określa położenie mięsa na blacie w metrach.
- Na lokalnym graczu znajdują się RestaurantCarrier, RestaurantInteractionController, RestaurantInteractionInput, RestaurantItemView i RestaurantTargetHighlight. Carrier ma **Interaction Range: 2.4 m**, katalog IngredientCatalog i **Carry Point: CarryPoint** pod własnym modelem. Punkt ustawia jedzenie nisko przed postacią; zastępczy **Carry Offset: (0, 0.12, 0.85) m** działa, gdy punkt nie jest przypisany. [Konfiguracja punktu](Carrying.md). Nie dodaje zależności do modułów chodzenia.
- W scenie online gracz dodatkowo ma RestaurantPlayerInteractionNetwork na swoim NetworkObject, a każde stanowisko RestaurantStationNetwork i NetworkObject. Dane katalogu muszą być takie same we wszystkich buildach. Przy dodaniu stanowisk do prototypu online wybierz ponownie **Tools > Kucharze > Restaurant > Prepare Ingredient Interaction**, poza Play Mode i po zapisaniu scen. Otwarty prototyp również zapisz i zamknij przed przygotowaniem.
- Prefab samego składnika zawiera wyłącznie wygląd, bez colliderów, skryptów interakcji ani dodatkowego NetworkObject. Widoki odtwarzają go z potwierdzonego stanu miejsca. Zmiana obrotu/pozycji wyglądu nie przenosi gracza ani nie zmienia właściciela przedmiotu.

## Podział kodu i reguły sieciowe

- `Restaurant/Items/`: definicja składnika, jawny katalog identyfikatorów i tożsamość konkretnego przedmiotu.
- `Restaurant/Carrying/RestaurantCarrier`: jeden slot jednej postaci i parametry zasięgu/noszenia.
- `Restaurant/Stations/RestaurantStation`: jeden slot blatu/kuchenki lub definicja źródła składnika.
- `Restaurant/Interaction/`: niezależne reguły transferu, wybór najbliższego osiągalnego stanowiska i osobny adapter przycisku E / Gamepad buttonSouth. Adapter respektuje przypisane urządzenia oraz blokadę istniejącego PlayerInputActions; nie dopisuje akcji do assetu sterowania ruchem.
- `Restaurant/Assembly/`: konfigurowalny przepis, czyste reguły i lista przepisów blatu.
- `Restaurant/Cooking/`: definicja etapów, czyste reguły czasu i autorytatywna symulacja kuchenki.
- `Restaurant/Presentation/`: model przedmiotu, wskaźnik smażenia, lokalna ramka stanowiska i tekst/przycisk HUD.
- `Restaurant/Networking/`: adaptery NGO i dane replikacji, wszystkie pod `KUCHARZE_ONLINE`.
- `Restaurant/Editor/` i `Restaurant/Tests/`: konfiguracja przykładów oraz jawnie uruchamiane sprawdzenia.

Serwer sprawdza właściciela wywołującego gracza, aktywność stanowiska, zgodność scen, zasięg XZ i różnicę wysokości, kierunek patrzenia oraz brak przeszkód. Pozostałe postacie nie zasłaniają stanowiska. Żądania są ograniczone czasowo i oznaczone rosnącym numerem. Dla blatów i kuchenek klient podaje znaną rewizję miejsca, a każda akcja podaje oczekiwaną tożsamość przedmiotu w rękach. Nieaktualne żądanie jest odrzucane, więc ponowienie zwrotu nie pobiera przypadkowo nowej porcji. Klient nigdy nie podaje nowej pozycji przedmiotu ani nowego stanu rąk. Format punktów kontrolnych ruchu i żądania interakcji uległ zmianie; wszystkie procesy online muszą używać nowego buildu. Pakiet NGO automatycznie dopisuje nowy prefab InteractionPlayer również do istniejącej wspólnej listy DefaultNetworkPrefabs; prototyp używa dodatkowo własnej jawnej listy. Nie zmieniamy zachowania pakietu ani listy prefabów lobby.

Oba sloty są aktualizowane przed powiadomieniem widoków. Identyfikator mięsa pozostaje ten sam po odłożeniu i podniesieniu. Każde pobranie z lodówki otrzymuje nową tożsamość. Klienci i dołączające osoby dostają bieżący stan przez NetworkVariables. Przy despawnie gracza jedzenie bez talerza jest usuwane z jego slotem. Niesiony talerz z puli wraca na stojak jako brudny zwrot do umycia, zachowując tożsamość; nie jest tworzony nowy czysty talerz. Rozłączenie klienta nie usuwa przedmiotów już odłożonych na blatach.

## Przepisy — bieżące i planowane

Na podstawie przekazanego opisu:

- **Nothing burger (przygotowanie i podanie klientowi wdrożone):** surowe mięso → kuchenka → po 2 s gotowe, kolejne 3 s do spalenia → bułka i talerz. Pobranie i składanie natychmiastowe.
- **Heisenburger (przygotowanie i podanie klientowi wdrożone):** zwykły burger z talerzem lub bez → stanowisko z zapasem matchy → przytrzymanie interakcji i polewanie przez 2 s. Wynik zostaje na stanowisku. Instrukcja i architektura: [Preparation.md](Preparation.md).
- **Regular dude pizza (przygotowanie i podanie wdrożone):** ciasto → wałkowanie 1 s; pomidor → ugniatanie 1 s i nałożenie 0,5 s; ser → krojenie 1,5 s i nałożenie; pieczenie 4 s, kolejne 1,5 s do spalenia.
- **Shitty special (przygotowanie i podanie wdrożone):** jak margherita, następnie odłożenie upieczonej pizzy na stanowisko ze stałym zapasem czekolady. Przygotowanie 0,5 s i polewanie 0,5 s są jedną pracą przez 1 s, analogicznie do matchy; bez noszenia butelki.
- **Its toilet time (przygotowanie i podanie wdrożone):** tortilla → zebranie mięsa z rusztu 1 s → mięso i sałatka → sos ostry, potrząśnięcie 0,5 s i nałożenie 0,5 s → zwinięcie 1 s → ogrzewacz 3 s, kolejne 2 s do spalenia.
- **Sultan Princess (przygotowanie i podanie wdrożone):** analogiczne przygotowanie, sos czekoladowy zamiast ostrego, następnie kocioł 4 s i kolejna 1 s do przekombinowania.

Zaimplementowano oba burgery, obie pizze i oba kebaby, wraz z etapami przygotowania składników, gotowością/przypaleniem i talerzami. Pizze mają własne stanowiska i zamówienia w osobnej scenie. Instrukcja: [Pizza.md](Pizza.md). Oba kebaby mają własną scenę Kebab, ruszt, sosy, zwijanie, ogrzewacz i magiczny kocioł. Instrukcja: [Kebab.md](Kebab.md).

## Plan poziomów — przyszły zakres

Ustalona kolejność: najpierw kończymy mechaniki wszystkich dań Burger/Pizza/Kebab, po jednym zatwierdzonym kroku. Dopiero potem podłączamy obieg restauracji do lobby, przygotowujemy warianty 3/5/7 minut, punktację/nagrody i końcową walidację pełnych meczów przez Relay oraz na Androidzie. Bieżące testy lokalne i sieciowe nowych mechanik nadal wykonujemy na każdym etapie. To kolejność pracy, nie zgoda na jednoczesne wdrożenie wszystkich pozostałych przepisów.

| Rodzaj | 3 min | 5 min | 7 min |
|---|---:|---:|---:|
| Burger | do 6 klientów | 12 | 16 |
| Pizza | 5 | 9 | 13 |
| Kebab | 4 | 7 | 10 |

Liczby oznaczają łączną liczbę klientów podczas zmiany, nie równoczesną liczbę osób. Pierwszym docelowym wariantem jest Burger — 3 minuty. Przykład ma teraz wspólny limit 6 gości zamawiających burgery, wydawanie przy stoliku i mycie naczyń. Nie jest jeszcze podłączony do normalnego lobby i 3-minutowego zegara; pozostałe warianty i nagrody wymagają osobnego etapu.

## Walidacja

Wskazywanie stanowiska pomija dalszych kandydatów przed sprawdzaniem przeszkód. Zasięg interakcji używa współdzielonego bufora 32 trafień `RaycastNonAlloc`; przy pełnym buforze wykonuje pełne zapytanie, aby duża liczba colliderów nie ukryła ściany. Te same reguły nadal obowiązują lokalnie i na serwerze.

**Tools > Kucharze > Restaurant > Validate Ingredient Rules** sprawdza lokalne reguły bez uruchamiania meczu. `RestaurantInteractionValidation.RunBatch` przygotowuje przykłady, sprawdza reguły i tworzy tymczasowy build. `RestaurantInteractionSmokeProbe` działa tylko z jawnym argumentem testowym `-kucharze-restaurant-host` albo `-kucharze-restaurant-client`; używa lokalnego transportu do sprawdzenia tych samych adapterów NGO. Faktycznie wykonane wyniki i ograniczenia są w [historii walidacji](../Movement/Validation.md).

## Śmietnik i trzymanie jedzenia

Śmietnik stoi w prawym tylnym rogu Burger. Podejdź z jedzeniem, spójrz na niego i naciśnij **E / A** . Jedzenie bez talerza znika z rąk; po wyrzuceniu dania na prawdziwym talerzu zostaje w rękach brudny talerz do umycia. Pustych czystych i brudnych naczyń nie można zniszczyć. Śmietnik niczego nie przechowuje. Dwie osoby mogą niezależnie wyrzucać jedzenie. Online decyduje serwer, a ponowione żądanie z nieaktualną tożsamością nie usuwa nowej porcji.

Na własnym kafelku wybierz **Equipment > TrashBin** z Restaurant/Definitions. Prefab zawiera RestaurantStation z **Kind: Trash** i collider. Nie wymaga listy dozwolonych składników. RestaurantCarryAnimation na graczu płynnie włącza warstwę rąk, gdy potwierdzone ręce są zajęte, oraz wyłącza po odłożeniu lub wyrzuceniu. Korzysta ze stałej, symetrycznej początkowej pozy rąk rig_throw, maskując nogi i korzeń. Animacja rig_interact pozostaje animacją polewania matchą. **Blend Seconds** ustawia czas przejścia (0,12 s).

## Dowolna kolejność składania burgera

Bułka, gotowe mięso i talerz łączą się w każdej kolejności i w obie strony ręce/blat. Obsługiwane są także talerz z mięsem i burger bez talerza; dodaj brakujący element, aby otrzymać całe danie. Surowe/spalone mięso łączy się tylko z pustym talerzem, bez możliwości dalszego dodawania składników, a powtórzone składniki są odrzucane bez ich zużycia. Szczegóły konfiguracji i tożsamości talerza: [Assembly.md](Assembly.md).

Źródła dodają pasujący składnik do rąk (np. bułka do trzymanego talerza). Blaty i kuchenka zatrzymują połączony wynik na obiekcie i zwalniają ręce. Talerz dołożony do mięsa na kuchence zatrzymuje grzanie; potem podnosi się całość osobną akcją. Surowe i spalone mięso na talerzu mają osobne definicje 10/11 i nie łączą się dalej.
