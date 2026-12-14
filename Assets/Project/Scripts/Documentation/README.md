# Dokumentacja projektu

Aktualny projekt ma pięć scen produkcyjnych; dawne przykłady, podglądy i testy usunięto. Bieżące ścieżki opisuje [mapa projektu](ProjectStructure.md), a zakres porządków [audyt assetów](AssetAudit.md). Historyczne wyniki testów pozostają w Validation.md.

## Zasady pracy

Krótkie zasady wspólne i wybór obowiązkowej lektury są w [AGENTS.md](../../../AGENTS.md). Szczegóły czytamy zależnie od zadania:

- [Kontrakty systemów i zatwierdzony zakres](Contributing/SystemContracts.md)
- [Architektura i modułowość ruchu](Contributing/MovementRules.md)
- [Wygląd i zachowanie Inspectorów ruchu](Contributing/MovementInspectors.md)
- [Zasady folderów i zachowania GUID](Contributing/ProjectLayout.md)

## Specyfikacje

- [Restauracja: interakcje, smażenie i plan przepisów](Restaurant/README.md)
- [Trzy sceny restauracji i dziewięć wariantów lobby](Restaurant/Levels.md)
- [Sterowanie PC, gamepad i mobile: podnoszenie, praca i dash](Restaurant/Controls.md)
- [Kuchenka: reguły, konfiguracja i synchronizacja](Restaurant/Cooking.md)
- [Składanie burgera: talerze, bułki i przepis](Restaurant/Assembly.md)
- [BurgerRestaurant: trzyminutowa obsługa, kolejka i cierpliwość](Restaurant/ServiceLoop.md)
- [Dostarczone modele restauracji: przypisania i materiały](Restaurant/DeliveredModels.md)
- [Pizza: przygotowanie, pieczenie, zamówienia i naczynia](Restaurant/Pizza.md)
- [Kebab: ruszt, sosy, zwijanie, ogrzewacz i magiczny kocioł](Restaurant/Kebab.md)

- [Budowanie restauracji: kafelki, ściany i kamera](LevelBuilding/README.md)

- [Układ folderów i lokalizacja grywalnych scen](ProjectStructure.md)
- [Audyt wykorzystania assetów i kandydaci do przeglądu](AssetAudit.md)

- [Pierwsze uruchomienie online: host i kod Relay](Networking/README.md)
- [Menu główne, muzyka, autorzy i Host/Join](UI/MainMenu.md)
- [HUD na PC i Androidzie](UI/GameplayHud.md)
- [Wejście sterowania](Movement/PlayerInputActions.md)
- [Koordynacja ruchu](Movement/PlayerMovementResolver.md)
- [Stan gracza i repliki](Movement/PlayerStates.md)
- [Obrót modelu, także przy zablokowanym ruchu](Movement/PlayerRotation.md)
- [Dash i przepychanie graczy](Movement/PlayerDash.md)
- [Motor i przepychanie podczas chodzenia](Movement/PlayerMotor.md)
- [Animacja replik](Animation/PlayerAnimation.md)
- [Wykonane sprawdzenia i ograniczenia](Movement/Validation.md)

Ten indeks prowadzi do dokumentacji i zasad pracy. Lista kontraktów poszczególnych komponentów jest w Contributing/SystemContracts.md; przed zmianą sprawdź, które specyfikacje są dostępne, oraz rzeczywistą implementację.
