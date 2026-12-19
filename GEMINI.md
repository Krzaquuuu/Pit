# Zasady projektu Pit (Unity 6.7 — 6000.7.1f1, 3D URP)

Projekt tworzony w zespole **2-osobowym**. Poniższe zasady obowiązują przy każdym zadaniu wykonywanym w repozytorium.

## 1. Technologia i styl kodu
- Język: **C#** (zgodny z Unity 6.7 / `6000.7.1f1`, 3D URP).
- Sterowanie: wyłącznie **nowy Input System** (`UnityEngine.InputSystem`, pakiet `com.unity.inputsystem`). Nie używamy starego `UnityEngine.Input`.
  - Główny asset akcji w projekcie: `Assets/InputSystem_Actions.inputactions` (mapa `Player`, m.in. akcje `Move`, `Jump`, `Look`, `Sprint`, `Interact`).
  - W skryptach preferujemy `InputActionReference` przypisywane w Inspectorze zamiast twardych bindingów w kodzie.
- Architektura: **modularne, małe skrypty** o jednej odpowiedzialności (Single Responsibility).
- Nazwy klas odpowiadają nazwom plików, publiczne pola/metody mają czytelne nazwy w `PascalCase`, a pola prywatne widoczne w Inspectorze oznaczamy `[SerializeField] private`.
- Używamy przestrzeni nazw (`namespace`) zgodnych ze strukturą folderów: `Pit.Player`, `Pit.World`, `Pit.Core`.

## 2. Struktura skryptów
Wszystkie własne skrypty umieszczamy w `Assets/Scripts/` z podziałem na domeny:
- `Assets/Scripts/Player/` — sterowanie postacią, kamera gracza, akcje gracza (`namespace Pit.Player`).
- `Assets/Scripts/World/` — środowisko, interaktywne obiekty, generowanie/logika poziomu (`namespace Pit.World`).
- `Assets/Scripts/Core/` — rdzeń gry, menedżery, wspólne interfejsy, zdarzenia, narzędzia pomocnicze (`namespace Pit.Core`).

## 3. Praca w 2 osoby i ograniczenia edycji
- **Nie modyfikujemy cudzych folderów** ani plików przypisanych drugiej osobie bez wcześniejszego uzgodnienia (podział pracy odbywa się na poziomie folderów/sceny/prefabów).
- **Nie modyfikujemy ani nie tworzymy ręcznie plików `.meta`** — generuje je i aktualizuje wyłącznie edytor Unity (ale pamiętamy o ich commitowaniu razem z nowymi assetami/skryptami).
- **Nie modyfikujemy zawartości folderu `ProjectSettings/`** (chyba że zadanie wyraźnie tego dotyczy i zostało uzgodnione z drugą osobą).
- Unikamy jednoczesnej edycji tej samej sceny lub tego samego prefaba przez obie osoby.

## 4. Checklista po każdym zadaniu
Po zakończeniu **każdego** zadania należy wypisać krótką, konkretną checklistę po polsku: **co użytkownik musi wyklikać w edytorze Unity** (np. dodanie komponentu, przeciągnięcie referencji w Inspectorze, ustawienie warstwy/taga, sprawdzenie konsoli, zapis sceny).
