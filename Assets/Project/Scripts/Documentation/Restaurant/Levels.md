# Poziomy restauracji i warianty lobby

Gra używa trzech scen w `Assets/Project/Scenes/Levels`: **burgerlevels**, **pizzalevels**, **kebablevels**. Pierwsza zachowuje GUID dawnego burger1. Pizza i kebab mają osobne kuchnie z istniejącymi przepisami i wyposażeniem, salę z trzema stolikami, wydawkę, jedno przejście, kolejkę, zlew, wspólne 10 talerzy i cztery spawny. Sceny nie zawierają lokalnych postaci ani dodatkowych NetworkManagerów. Przykłady Burger/Pizza/Kebab w Placeholders pozostają osobne.

## Wybór w lobby

| Pole | Scena | Czas | Klient co | Cierpliwość na jedzenie |
|---|---|---|---|---|
| 1 — Burger 3 min | burgerlevels | 180 s | 10 s | 50 s |
| 2 — Burger 5 min | burgerlevels | 300 s | 10 s | 50 s |
| 3 — Burger 7 min | burgerlevels | 420 s | 10 s | 50 s |
| 4 — Pizza 3 min | pizzalevels | 180 s | 24 s | 90 s |
| 5 — Pizza 5 min | pizzalevels | 300 s | 22 s | 85 s |
| 6 — Pizza 7 min | pizzalevels | 420 s | 20 s | 80 s |
| 7 — Kebab 3 min | kebablevels | 180 s | 22 s | 80 s |
| 8 — Kebab 5 min | kebablevels | 300 s | 20 s | 75 s |
| 9 — Kebab 7 min | kebablevels | 420 s | 18 s | 70 s |

Pierwszy klient przychodzi po 2 s, namysł trwa 3 s, zebranie zamówienia ma 35 s cierpliwości, jedzenie 8 s. Kolejka ma 45 s dla burgerów i 60 s dla pizzy/kebabów. To początkowy balans do własnej edycji, zgodnie ze zgodą użytkownika na dobranie tempa; dawne limity 6/12/16, 5/9/13 i 4/7/10 nie ograniczają tych zmian. Liczba przyjść wynika z czasu otwarcia i odstępu. Po zamknięciu obsługujemy obecnych gości; utrata cierpliwości kończy grę porażką.

Host wybiera pole. Po pięciu sekundach wspólnej gotowości 2–4 graczy serwer ładuje odpowiednią scenę. Wariant wynika z wybranego indeksu lobby, więc wybory 3/5/7 minut mogą wskazywać tę samą scenę. Zmiana zaczyna się po zakończeniu ładowania; nowa instancja sceny zeruje poprzednie zamówienia i przywraca 10 talerzy.

## Zmiana parametrów w Unity

1. W **Project > Assets > Project > Gameplay > Restaurant > Levels** zaznacz np. **Pizza5Minutes**. W Inspectorze ustaw **Duration Seconds**, np. `300`. **Service** wskazuje osobny profil obsługi.
2. Otwórz **Pizza5MinutesTiming**. Zmieniaj **Arrival Seconds**, **First Arrival Seconds**, **Thinking Seconds**, **Order Patience Seconds**, **Food Patience Seconds**, **Eating Seconds**, **Queue Patience Seconds** i **Queue Recovery Seconds**. Wartości są w sekundach. Krótszy Arrival Seconds oznacza więcej klientów. Nie zmieniaj czasów przepisów, jeśli chcesz tylko zmienić tempo poziomu.
3. Prefab **Project/Lobby/Prefabs/Networking/LobbySession** ma **Lobby Level Selection**. Każde pole zawiera **Gameplay Scene**, **Shift Variant**, **Title** i opcjonalną ikonę. Dla trzech wariantów rodziny przypisz tę samą scenę i trzy różne profile.
4. Buduj aktualną wersję dla wszystkich uczestników. W **File > Build Profiles > Open Scene List** włącz Main Menu, Lobby i trzy sceny Levels. Windows/Android korzystają ze wspólnej listy. Uruchom przez Main Menu i lobby; bezpośredni Play sceny Levels nie tworzy lokalnego gracza.

Generator `RestaurantLevelsSetup.ApplyBatch` zachowuje istniejące profile i istniejące układy scen. Przełącznik `-restaurant-rebuild-kitchens` służy wyłącznie do jawnego odtworzenia początkowego układu nowych kuchni i nadpisuje ich konfigurację kafelków — nie używaj go po własnej edycji poziomu. Kod i ustawienia nie dodają nowych dań, punktacji ani przycisków wyniku.

## Ekran wyniku

Trzy gotowe sceny używają teraz wspólnych ekranów Game Over/Victory. Na porażce wszyscy aktualni gracze muszą wybrać Try Again; powrót do lobby wystarczy wybrać jednej osobie. Ponowienie zachowuje wybrany profil 3/5/7 minut, a nowa instancja sceny resetuje obsługę i talerze. Leave Party korzysta z istniejącego rozłączenia. Victory pokazuje tylko przyrost portfela monet z rundy i ikonę, bez gości/czasu. Nie dodano reguł zarabiania ani nowych nagród: bez przychodu będzie 0. Konfiguracja: ServiceResultActionsSetup.ConfigureBatch; wcześniejszy RestaurantLevelsSetup nie przebudowuje sam wyglądu ekranów.

## Architektura i sprawdzenia

RestaurantLevelVariant przechowuje czas i profil RestaurantServiceDefinition. LobbyLevelSelection przypisuje profil do pola i replikuje wybrany indeks. RestaurantDiningServiceNetwork stosuje wariant na serwerze i klientach przed startem obsługi; RestaurantServiceShift ustawia profil stolików i uruchamia CountdownTimer z wybranym czasem. Core nie zależy od Netcode, a zegar pozostaje samym zegarem. Trzy sceny współdzielą istniejące przepisy i grafikę, ale mają osobne konfiguracje wyposażenia i zamówień.

`RestaurantLevelsSetup.ValidateBatch` sprawdza zapisane sceny i dziewięć przypisań. Jawny `-restaurant-variants-probe` sprawdza rzeczywiste procesy host/klient, przejścia i profile; jego gotowe posiłki są celowo podstawiane przez serwer po prawdziwym pobraniu talerza, aby odizolować test obsługi od oddzielnych testów przepisów. Faktycznie wykonane testy i ograniczenia są w [Validation.md](../Movement/Validation.md).
