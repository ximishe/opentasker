# OpenTasker 🚀

**OpenTasker** to lekki (~40 KB), prosty i bezpłatny program open-source do automatyzacji myszy i klawiatury – stworzony jako bezpośredni odpowiednik popularnego **TinyTask** / **AutoTasker**.

Nie wymaga instalacji żadnych dodatkowych środowisk (ani Pythona, ani dodatkowych bibliotek). Działa od razu po uruchomieniu pliku `OpenTasker.exe` na każdym systemie Windows.

---

## ✨ Pasek narzędzi (styl TinyTask)

- **Duże, wygodne ikony w kompaktowym oknie (~286x72 px):**
  - `[ 📂 Otwórz ]` – wczytuje plik nagrania (`.task` / `.json`)
  - `[ 💾 Zapisz ]` – zapisuje nagranie do pliku
  - `[ ⏺ Rec ]` – start/stop nagrywania (zmienia się w `⏹ Stop` na czerwonym tle)
  - `[ ▶ Play ]` – start/stop odtwarzania (zmienia się w `⏹ Stop` na zielonym tle)
  - `[ ⚙ Prefs ]` – rozwija natychmiast uporządkowany pasek opcji (dropbar)!

---

## ⚙ Płaski, przejrzysty dropbar (menu rozwijane pod `Prefs`)

Kliknięcie w `⚙ Prefs` (lub prawy przycisk myszy) rozwija bezpośrednie menu **bez zbędnego zagnieżdżania w podkatalogach**:

- ⚡ **Prędkość odtwarzania ▶**
  - Gotowe prędkości: `0.5x`, `1.0x (Normalna)`, `2.0x`, `5.0x`, `10.0x`, `20.0x`, `Maksymalna`
  - **Własna prędkość (Custom speed)...** – możesz wpisać dowolną liczbę (np. 3.5x, 15x)
- 🔁 **Odtwarzanie ciągłe (W kółko)** – bezpośredni checkbox
- 🔢 **Liczba powtórzeń (Pętle) ▶** – `1x`, `2x`, `3x`, `5x`, `10x`, `50x`, `100x`, `Własna...`
- ⏺ **Klawisz nagrywania (Record) ▶** – od razu rozwija listę klawiszy (`F8`, `F7`, `F9`, `F11`, `Insert`, `Home`...)
- ▶ **Klawisz odtwarzania (Play) ▶** – od razu rozwija listę klawiszy (`F12`, `F10`, `F9`, `Pause`, `End`...)
- 🖱 **Nagrywaj ruchy myszy** – bezpośredni checkbox (odznaczony = tylko kliknięcia w miejscu kursora)
- 📌 **Zawsze na wierzchu (Always On Top)** – bezpośredni checkbox

---

## 🎯 Inteligentne nagrywanie (brak ściągania myszki!)

- **Gdy nie ruszasz myszką** – program rejestruje same kliknięcia i klawiaturę **bez sztywnych współrzędnych**. Podczas odtwarzania możesz **swobodnie ruszać myszką**, a program klika tam, gdzie aktualnie trzymasz kursor.
- **Dopiero gdy świadomie ruszysz myszką** – program rejestruje tor ruchu i pozycje.

---

## ⌨ Skróty klawiszowe (działają w tle)

- **F8**: Start / Stop nagrywania (klawisz F8 nie trafia do nagrania)
- **F12**: Start / Stop odtwarzania
- **Escape**: Awaryjne natychmiastowe zatrzymanie

---

## 🚀 Jak uruchomić?

Uruchom bezpośrednio:
```
OpenTasker.exe
```

## 🛠 Jak skompilować ze źródeł?

Uruchom `build.bat` lub w PowerShell `.\build.ps1`.
