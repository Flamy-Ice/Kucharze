# Poziomy restauracji i warianty lobby

Gra używa trzech scen w `Assets/Project/Scenes/Levels`: **burgerlevels**, **pizzalevels**, **kebablevels**. Każda ma osobną kuchnię, wydawkę, trzy stoliki, poczekalnię, jeden zlew i cztery spawny dla graczy online. Kamera pokazuje planszę z góry. Kolorowe postacie i lista graczy pomagają rozpoznać członków drużyny, a HUD pokazuje czas otwarcia. Pasek nad obsługiwanym gościem pokazuje jego cierpliwość. Oczekujący klienci ustawiają się przed drzwiami.

## Test kuchni w edytorze

1. W oknie **Project** otwórz dwuklikiem `Assets/Project/Scenes/Levels/burgerlevels`, `pizzalevels` albo `kebablevels`.
2. Naciśnij **Play**. W hierarchii pojawi się **Test Chef** na **Chef Spawn 1**. Test używa domyślnego profilu sceny, uruchamia zegar i gości oraz udostępnia sześć czystych talerzy.
3. Poruszaj się **WASD**, podnoś i odkładaj **E**, przytrzymaj **F**, aby pracować przy stanowisku, i naciśnij **Q**, aby użyć dasha. Po wyjściu z Play Mode kucharz znika.

Kod testu działa po bezpośrednim uruchomieniu kuchni w Unity. Sesje z lobby nadal tworzą postacie przez Netcode i wymagają 2–4 graczy.

## Wybór w lobby

| Pole i nazwa w lobby | Otwarcie | Klient przychodzi co | Czas na zebranie zamówienia | Czas na podanie | Cierpliwość kolejki |
|---|---:|---:|---:|---:|---:|
| 1 — Burger Easy | 3 min | 22 s | 44 s | 72 s | 72 s |
| 2 — Burger Normal | 4 min | 19 s | 36 s | 60 s | 59 s |
| 3 — Burger Hard | 5 min | 16 s | 28 s | 49 s | 47 s |
| 4 — Pizza Easy | 3 min | 26 s | 44 s | 105 s | 90 s |
| 5 — Pizza Normal | 4 min | 23 s | 36 s | 90 s | 77 s |
| 6 — Pizza Hard | 5 min | 20 s | 28 s | 76 s | 64 s |
| 7 — Kebab Easy | 3 min | 28 s | 44 s | 108 s | 94 s |
| 8 — Kebab Normal | 4 min | 24 s | 36 s | 94 s | 80 s |
| 9 — Kebab Hard | 5 min | 21 s | 28 s | 80 s | 68 s |

Pierwszy klient przychodzi po 5 s na każdym poziomie. Kolejni przychodzą w odstępie z tabeli, dopóki kuchnia jest otwarta. Łączna liczba przyjść wynika z odstępu i czasu otwarcia. Namysł trwa 3 s, jedzenie 8 s, a wpuszczenie gościa odzyskuje 8/6/5 s cierpliwości kolejki na Easy/Normal/Hard. Dla każdego gościa serwer losuje jeden z dwóch przepisów danej kuchni. Każda dodatkowa osoba w kolejce przyspiesza ubytek jej cierpliwości.

Host wybiera pole. Po pięciu sekundach wspólnej gotowości 2–4 graczy serwer ładuje odpowiednią scenę. Wariant wynika z wybranego indeksu lobby. Gdy wszyscy wczytają poziom, pojawia się wspólne **3, 2, 1, GO!**. Przy GO serwer odblokowuje ruch i uruchamia zmianę. Przy stoliku trzeba zebrać zamówienie, podać pasujące danie na talerzu, a po jedzeniu zabrać naczynie, żeby zwolnić miejsce. Po zamknięciu kuchnia obsługuje gości przy stolikach i w kolejce. Wyczerpanie któregokolwiek limitu cierpliwości daje porażkę.

## Balans dań i naczyń

- **Burger** ma najkrótszy proces. Mięso smaży się 2 s, po kolejnych 3 s się przypala. Bułkę, mięso i talerz można łączyć w różnej kolejności. Heisenburger wymaga dodatkowego polewania matchą przez 2 s. Więcej przyjść sprawdza tempo zbierania i wydawania.
- **Pizza** wymaga kolejno pracy z ciastem, pomidorem, sosem i serem przed pieczeniem. Pomidor i ser korzystają ze wspólnej deski, a odpowiedni moment wyjęcia pizzy ma okno 1,5 s. Drugi przepis dodaje drogę po czekoladę i dwie czynności po pieczeniu, dlatego poziomy mają dłuższy odstęp między gośćmi i więcej czasu na podanie.
- **Kebab** wymaga rusztu, sałatki, właściwego sosu, zwijania i jednego z dwóch urządzeń. Magiczny wariant dodaje pobranie i przygotowanie czekolady, a okno wyjęcia z kotła to 1 s. Najrzadsze przyjścia i dłuższy czas na podanie zostawiają miejsce na organizację przepływu.
- **6 wspólnych talerzy na poziom** to trzy miejsca przy stolikach, dwa talerze na kolejne dania w przygotowaniu i jeden w obiegu zlewu. Domyślna pula jest identyczna dla 2–4 graczy oraz każdego wariantu. Mycie trwa 3 s. Drużyna musi myć podczas dłuższych zmian, a każdy ponowny start przywraca sześć czystych naczyń.

Parametry są punktem wyjścia opartym na kolejności operacji, wspólnych stanowiskach i liczbie miejsc. Tempo dla dwóch początkujących graczy oraz czterech doświadczonych wymaga porównania w pełnych rundach.

## Zmiana parametrów w Unity

1. W **Project > Assets > Project > Gameplay > Restaurant > Levels** zaznacz **Pizza4Minutes**, żeby wyświetlić wariant Normal. W Inspectorze **Duration Seconds** ma wartość `240`, a **Service** wskazuje profil obsługi.
2. Otwórz **Pizza4MinutesTiming**. **Arrival Seconds** ma wartość `23` i ustala odstęp kolejnych przyjść. **First Arrival Seconds** ma wartość `5` i ustala pierwsze przyjście. Pozostałe wartości w sekundach dotyczą namysłu, jedzenia i cierpliwości.
3. Prefab **Project/Lobby/Prefabs/Networking/LobbySession** ma **Lobby Level Selection**. Każde pole zawiera **Gameplay Scene**, **Shift Variant**, **Title** i opcjonalną ikonę. Dla trzech wariantów rodziny przypisz tę samą scenę i trzy różne profile.
4. Buduj aktualną wersję dla wszystkich uczestników. W **File > Build Profiles > Open Scene List** włącz Main Menu, Lobby i trzy sceny Levels. Windows i Android korzystają ze wspólnej listy. Mecze online uruchamiaj przez Main Menu i lobby.

## Ekran wyniku

Trzy sceny używają wspólnych ekranów Game Over i Victory. Na porażce wszyscy aktualni gracze muszą wybrać Try Again. Powrót do lobby wystarczy wybrać jednej osobie. Ponowienie zachowuje wybrany profil i resetuje obsługę oraz talerze.

W prawym górnym rogu poziomu jest lokalne saldo i lista graczy w stylu lobby. W meczu online nicki nad głowami mają rozjaśnione kolory strojów kucharzy i ciemną obwódkę. Zegar przy dolnej krawędzi ma większe cyfry i mniejszą ramkę w stylu kodu pokoju. Stojak wyświetla modele dostępnych czystych talerzy.

## Nagrody i zapis monet

| Kuchnia | Easy | Normal | Hard |
|---|---:|---:|---:|
| Burger | 4 | 7 | 10 |
| Pizza | 5 | 8 | 12 |
| Kebab | 6 | 9 | 14 |

Po zwycięstwie host przyznaje pełną kwotę każdemu podłączonemu graczowi. Porażka daje 0 monet. Victory pokazuje kwotę z tabeli.

Saldo zapisuje się w pliku `coins.json` w katalogu `Application.persistentDataPath`. Na Windows projektu Kucharze jest to `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Kucharze\coins.json`. Na Androidzie plik jest w katalogu danych aplikacji. Każda instalacja w danym profilu systemowym ma własne saldo. Zmiana nicku zachowuje saldo, a zapis jest lokalny dla urządzenia.

Kwotę za zwycięstwo można zmienić w polu **Victory Coins** odpowiedniego profilu w **Assets > Project > Gameplay > Restaurant > Levels**.

## Architektura i sprawdzenia

RestaurantLevelVariant przechowuje czas i profil RestaurantServiceDefinition. LobbyLevelSelection przypisuje profil do pola i replikuje wybrany indeks. RestaurantDiningServiceNetwork stosuje wariant na serwerze i klientach przed startem obsługi; RestaurantServiceShift ustawia profil stolików i uruchamia CountdownTimer z wybranym czasem. Core nie zależy od Netcode, a zegar pozostaje samym zegarem. Trzy sceny współdzielą istniejące przepisy i grafikę, ale mają osobne konfiguracje wyposażenia i zamówień.

Graczy do poziomów tworzy sesja online po wejściu przez lobby. Aktualna lista zasobów jest w [AssetAudit.md](../AssetAudit.md), a wyniki sprawdzeń w [Validation.md](../Movement/Validation.md).
