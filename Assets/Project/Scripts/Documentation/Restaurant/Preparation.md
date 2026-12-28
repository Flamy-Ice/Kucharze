# Matcha i magiczny burger

Wspólny system Preparation obsługuje również wałkowanie, pomidor, ser i czekoladę w osobnej scenie Pizza oraz mycie talerzy. Przepisy wariantowe zachowują talerz przy polewaniu. Ser do pizzy dodajemy dopiero po zakończeniu rozsmarowywania pomidora. Szczegóły: [Pizza.md](Pizza.md).

Stanowisko **MatchaStation** ma niewyczerpany zapas matchy w pompie na blacie. Zgodnie z wybranym przez użytkownika wariantem nie nosimy osobnej porcji matchy: odkładamy burgera na stanowisko i pracujemy przy nim. Obsługę gości i mycie naczyń opisuje [Dining.md](Dining.md).

## Obsługa

1. W Burger przygotuj zwykłego burgera z bułki i gotowego mięsa, z talerzem lub bez.
2. Podejdź do stanowiska z zieloną matchą w tylnym rzędzie. Naciśnij E / A / Cross albo PICK UP, aby odłożyć burgera.
3. Z pustymi rękami przytrzymaj **F** (pad: **X / Square**, Android: **WORK**). Polewanie zaczyna się od razu i trwa 2 sekundy. Odkładanie i praca mają oddzielne przyciski.
4. Podczas pracy postać powtarza pełny `rig_interact` z prędkością 1. Stanowisko pokazuje zielony strumień i postęp.
5. Gotowy **Heisenburger** pozostaje na stanowisku. Puść pracę i naciśnij E / A / Cross albo PICK UP, aby go podnieść. Wynik ma zieloną polewę i ozdobne kryształki.

E / A / Cross podnosi zwykłego burgera bez polewania. Przytrzymanie F / X / Square rozpoczyna pracę; puszczenie resetuje postęp i zostawia danie na miejscu. Utrata zaznaczenia celu, puszczenie przycisku, utrata fokusu, otwarcie menu blokującego wejście lub wyłączenie postaci/stanowiska przerywa pracę. Ruch i przepychanie nie zerują postępu przy zachowanym zaznaczeniu. Każda nowa próba potrzebuje pełnych 2 sekund. Przy utracie połączenia brak kolejnych żądań kończy pracę po maksymalnie 0,4 s.

Na pustym stanowisku można przechowywać i odbierać każdy przedmiot, także surowe/spalone mięso, częściowe zestawy i gotowego Heisenburgera. Polewanie uruchamia się wyłącznie dla kompletnego zwykłego burgera (z talerzem lub bez). Pozostałe przedmioty pozostają bez zmian, bez postępu i animacji pracy. Burger bez talerza staje się magicznym burgerem bez talerza; później można połączyć go z czystym talerzem na blacie lub pobrać talerz ze źródła. Jedna osoba pracuje naraz; w trakcie pracy nikt nie zabiera dania. Po przerwaniu inny gracz może przejąć pracę od początku. Zwykłe blaty, kuchenka i śmietnik nadal obsługują gotowe danie według swoich dotychczasowych reguł.

## Podział odpowiedzialności

- `Preparation/RestaurantPreparationDefinition`: wejście, wynik i czas w ScriptableObject. `MatchaPreparation.asset` ma główną parę Burger (ID 7) → MagicBurger (ID 12) oraz dodatkowy wariant BurgerWithoutPlate (ID 9) → MagicBurgerWithoutPlate (ID 13). Obie zmiany trwają 2 s, zachowują tożsamość wejścia i zerują licznik grzania. Dotychczasowe pola Input/Result pozostają zgodne; opcjonalne Variants rozszerza profil o kolejne pary. CanAccept pozwala przechowywać dowolny niepusty przedmiot, a CanPrepare oddzielnie sprawdza zgodność przepisu.
- `RestaurantPreparationStation`: jeden pracownik, postęp i zatwierdzenie wyniku. Opcjonalne Additional Preparations pozwala przypisać dodatkowe profile z własnymi czasami. GetPreparation(item) rozwiązuje pasujący profil, a właściwość Preparation zwraca profil aktualnego przedmiotu lub główny profil, gdy slot jest pusty/nieobsługiwany. Postęp, HUD i serwer używają tego samego wyboru. Pojedyncze istniejące profile matchy i zlewu zachowują działanie. Komponent nie czyta urządzeń ani nie steruje animacją.
- `RestaurantPreparationAction`: świeżość żądań i potwierdzony stan pracy jednej postaci. Nie przesuwa gracza.
- Kontroler rozdziela pojedyncze przeniesienie od przytrzymania pracy. RestaurantInteractionInput odczytuje E/A/Cross i F/X/Square z urządzeń przypisanych do tej postaci; oddzielne adaptery dotykowe przekazują podnoszenie lub pracę. Nie ma opóźnienia rozpoznawania przytrzymania. [Sterowanie](Controls.md).
- `Presentation/RestaurantPreparationAnimation`: płynnie włącza dodatkową warstwę pełnego klipu (80 ms), zerowaną po pracy. Warstwa rąk trzymania jedzenia pozostaje osobna. `PrepareInteract.anim` jest zapętloną kopią oryginalnego `rig_interact`; oryginał zachowujemy.
- `RestaurantPreparationView`: potwierdzony wskaźnik i strumień. Nie odlicza czasu.
- Istniejące adaptery w `Networking/` przenoszą żądania, stan pracy postaci oraz postęp stanowiska. Wyłącznie serwer liczy czas i zmienia danie. Weryfikuje właściciela, kolejność żądań, tożsamość i rewizję dania, puste ręce, aktywność, zasięg, kierunek i przeszkody. Klient wysyła żądanie podtrzymania co 0,1 s; nie podaje gotowego postępu ani wyniku.

## Własny poziom i sprawdzanie

W Equipment kafelka wybierz `Assets/Project/Gameplay/Restaurant/Definitions/MatchaStation.asset`. Przepis i czas ustawiasz w `MatchaPreparation.asset`. Model pompy F_MatchaPump_03 jest w prefabie `Project/Gameplay/Restaurant/Shared/Prefabs/MatchaJug.prefab`. Pompa ma jednakową skalę na osiach X, Y i Z, dzięki czemu zachowuje proporcje modelu. Wylot pompy kończy się nad punktem odkładania, a Matcha Stream pokazuje polewanie podczas pracy. Prefaby `MagicBurger.prefab` i `MagicBurgerWithoutPlate.prefab` zawierają modele jedzenia bez colliderów.

**Tools > Kucharze > Restaurant > Prepare Ingredient Interaction** aktualizuje Burger oraz osobny prototyp online, przypina komponenty pracy do obu lokalnych graczy i prefabu sieciowego. Dodaje jedno stanowisko zamiast skrajnego dostępnego interaktywnego blatu w tylnym rzędzie; kolejny przebieg nie duplikuje stanowiska. Usuwa wcześniejszą postać demonstracyjną i jej osobne assety podglądu. Normalny wybór poziomów lobby nie jest zmieniany. Host i klienci muszą używać aktualnego wspólnego buildu — doszły nowe wiadomości i stany sieciowe.

**Validate Matcha Preparation** sprawdza reguły w izolacji. Wyniki faktycznie przeprowadzonych testów zapisujemy w [Validation.md](../Movement/Validation.md).

Jawne testy: RestaurantMatchaValidation.PrepareBatch sprawdza reguły i przygotowuje sceny. PlayBatch z argumentem -kucharze-matcha-local sprawdza rzeczywiste odtwarzanie w Burger. BuildBatch tworzy tymczasowy build prototypu; dwa procesy z -kucharze-matcha-host i -kucharze-matcha-client testują żądania właściciela przez lokalny Unity Transport (port 7798). Próby instalują się wyłącznie po podaniu odpowiedniego argumentu.

Dodatkowy argument -kucharze-matcha-unplated przy obu procesach sieciowych wybiera przygotowanie burgera bez talerza i sprawdza niski punkt noszenia na właścicielu klienta. Nowy wariant wykorzystuje istniejący format replikacji przedmiotu; wszyscy gracze potrzebują aktualnego katalogu z ID 13 i prefabu z CarryPoint.


## Składanie na blacie matchy

MatchaStation ma również RestaurantAssemblyCounter z BurgerAssembly. Można mieszać na nim wszystkie dozwolone pary przepisu w dowolnej kolejności, tak jak na zwykłym blacie. Wynik zostaje na stanowisku, ręce stają się puste, a tożsamość talerza jest zachowana. Dotyczy to także dodania talerza do magicznego burgera bez talerza oraz surowego/spalonego mięsa łączonego wyłącznie z pustym talerzem. Niedozwolone dodatki nie zmieniają ani nie zużywają przedmiotów. Sama możliwość składania nie powoduje doprawiania niekompletnych zestawów.

Naciśnij przycisk podnoszenia, aby dodać pasujący składnik. Gdy po połączeniu powstanie kompletny zwykły burger, przytrzymaj osobny przycisk pracy, aby rozpocząć 2-sekundowe polewanie. Podczas aktywnego polewania nadal obowiązuje blokada składania i zabierania dania przez innych graczy. Po przerwaniu można ponownie używać blatu.

Test -kucharze-matcha-local przechodzi wszystkie 24 kolejności i ustawienia stron na tym stanowisku. Dodatkowy argument -kucharze-matcha-assembly przy obu procesach sieciowych przygotowuje bułkę na stacji oraz gotowe mięso w rękach klienta; test wymaga rzeczywistego RPC łączenia przed rozpoczęciem polewania burgera bez talerza.


W Pizza profil rozsmarowania jest dostępny na każdej powierzchni odkładania. CanPrepare nie wymaga Kind Preparation: dopuszcza blaty, piec i stół, ale odrzuca źródła i śmietnik. Przygotowanie jest nadal osobnym komponentem; Kind zachowuje reguły przechowywania, pieczenia i gości. HUD pokazuje pracę przed zwykłą podpowiedzią blatu tylko wtedy, gdy zawartość pasuje do profilu lub praca już trwa. Inne jedzenie zachowuje zwykłe podpowiedzi i reguły miejsca.

Kebab wykorzystuje te same profile do sosów i zwijania. RestaurantPreparationSupply odnawia porcję do zebrania z rusztu wyłącznie na autorytecie; zakończona praca automatycznie wydaje wynik do rąk lub pasującej tortilli. Pomiar czasu, blokada jednego pracownika, przerwanie i replikacja pozostają w istniejących komponentach Preparation. Szczegóły: [Kebab.md](Kebab.md).

**Restaurant Work Audio** na obiekcie siatki poziomu odtwarza dźwięk przy stanowisku od rozpoczęcia potwierdzonej pracy do jej przerwania lub zakończenia. We wszystkich trzech restauracjach używa pętli `dishwashing_loop.wav` dla PlateWashing. W Pizza dodaje `dough_rolling.wav` dla DoughRolling i `tomato_crush.wav` dla TomatoCrushing. Ten sam `sauce_pour_1.wav` jest przypisany do polewania matchą w Burgerze, czekoladą w Pizzy oraz ostrym i czekoladowym sosem w Kebabie. W Inspectorze **Sounds** wskazuje profil, listę klipów, głośność i opcję **Loop**. Klipy są w `Project/Gameplay/Restaurant/Audio` i używają SFX.

Profil CheeseCutting w Pizzy losuje jeden z pięciu klipów `chop_1–5.wav` co 0,27 s potwierdzonego krojenia. Pole **Repeat Seconds** ustala odstęp między krótkimi efektami.

Ruszt wydaje wynik bezpośrednio do pracownika: puste ręce dostają porcję, a pasujący niesiony przedmiot łączy się z nią według przepisu stanowiska. CanWorkWith pozwala pracować z zajętymi rękami tylko takiemu przygotowującemu źródłu. Pozostałe stanowiska nadal wymagają pustych rąk. PreparationStation zapamiętuje stan rąk przy rozpoczęciu; zmiana tożsamości/definicji resetuje pracę. Wydanie aktualizuje oba sloty przed powiadomieniami. Serwerowy adapter korzysta z tych samych reguł; klient nadal przesyła tylko żądanie przytrzymania, bez nowego stanu jedzenia.
